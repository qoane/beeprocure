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
app.MapControllers();

using (var scope = app.Services.CreateScope())
    await DemoSeeder.SeedAsync(scope.ServiceProvider);

app.Run();
