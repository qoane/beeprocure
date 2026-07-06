using BeeProcure.Application.Abstractions;
using BeeProcure.Application.Engines;
using BeeProcure.Application.Exceptions;
using BeeProcure.Application.Services;
using BeeProcure.Infrastructure.Identity;
using BeeProcure.Infrastructure.Notifications;
using BeeProcure.Infrastructure.Persistence.InMemory;
using BeeProcure.Infrastructure.Seeding;
#if EFCORE
using BeeProcure.Infrastructure.Persistence.EfCore;
#endif

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
#if SWAGGER
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "BeeProcure E-Procurement API",
        Version = "v1",
        Description = "Configuration-first e-procurement platform. " +
            "Role-gated endpoints read the X-Demo-User / X-Demo-Role headers " +
            "(set them via the padlock button)."
    });
    // Let the demo identity headers be set once for all requests.
    o.AddSecurityDefinition("DemoUser", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "X-Demo-User",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Acting user name, e.g. palesa.k"
    });
    o.AddSecurityDefinition("DemoRole", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "X-Demo-Role",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Acting role: LineManager | ProcurementManager | CFO | Administrator | Requester"
    });
    o.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        { new Microsoft.OpenApi.Models.OpenApiSecurityScheme { Reference = new Microsoft.OpenApi.Models.OpenApiReference
            { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "DemoUser" } }, Array.Empty<string>() },
        { new Microsoft.OpenApi.Models.OpenApiSecurityScheme { Reference = new Microsoft.OpenApi.Models.OpenApiReference
            { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "DemoRole" } }, Array.Empty<string>() }
    });
});
#endif
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

// ---- Persistence: "InMemory" (demo) or "SqlServer" (production) ----
var provider = builder.Configuration["Persistence:Provider"] ?? "InMemory";
if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
{
#if EFCORE
    builder.Services.AddEfCorePersistence(builder.Configuration.GetConnectionString("Default")!);
#else
    throw new InvalidOperationException("Rebuild with -p:UseEfCore=true to use SQL Server.");
#endif
}
else
{
    builder.Services.AddSingleton<InMemoryStore>();
    builder.Services.AddScoped(typeof(IRepository<>), typeof(InMemoryRepository<>));
}

// ---- Identity shim, audit, sealing ----
builder.Services.AddScoped<ICurrentUser, HeaderCurrentUser>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddSingleton<IBidSealingKeyProvider, BidSealingKeyProvider>();

// ---- Notification channel providers ----
if ((builder.Configuration["Notifications:Email:Provider"] ?? "Console") == "Smtp")
    builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
else builder.Services.AddScoped<IEmailSender, ConsoleEmailSender>();

if ((builder.Configuration["Notifications:Sms:Provider"] ?? "Console") == "Http")
    builder.Services.AddScoped<ISmsSender, HttpSmsSender>();
else builder.Services.AddScoped<ISmsSender, ConsoleSmsSender>();

// ---- Engines & services ----
builder.Services.AddScoped<RuleEngine>();
builder.Services.AddScoped<WorkflowEngine>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<RequisitionService>();
builder.Services.AddScoped<SupplierService>();
builder.Services.AddScoped<TenderService>();

var app = builder.Build();

// Domain rule violations -> clean HTTP errors
app.Use(async (ctx, next) =>
{
    try { await next(); }
    catch (SealedBidException ex)
    { ctx.Response.StatusCode = 403; await ctx.Response.WriteAsJsonAsync(new { error = ex.Message }); }
    catch (DomainRuleException ex)
    { ctx.Response.StatusCode = 409; await ctx.Response.WriteAsJsonAsync(new { error = ex.Message }); }
});

app.UseCors();
#if SWAGGER
app.UseSwagger();
app.UseSwaggerUI(o => o.DocumentTitle = "BeeProcure API");
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
#endif
app.MapControllers();

using (var scope = app.Services.CreateScope())
    await DemoSeeder.SeedAsync(scope.ServiceProvider);

app.Run();
