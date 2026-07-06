#if EFCORE
using BeeProcure.Domain.Auditing;
using BeeProcure.Domain.Configuration;
using BeeProcure.Domain.Notifications;
using BeeProcure.Domain.Requisitions;
using BeeProcure.Domain.Suppliers;
using BeeProcure.Domain.Tenders;
using BeeProcure.Domain.Workflow;
using Microsoft.EntityFrameworkCore;

namespace BeeProcure.Infrastructure.Persistence.EfCore;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<FormDefinition> FormDefinitions => Set<FormDefinition>();
    public DbSet<ApprovalRule> ApprovalRules => Set<ApprovalRule>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Requisition> Requisitions => Set<Requisition>();
    public DbSet<Tender> Tenders => Set<Tender>();
    public DbSet<Bid> Bids => Set<Bid>();
    public DbSet<WorkflowInstance> WorkflowInstances => Set<WorkflowInstance>();
    public DbSet<WorkflowTask> WorkflowTasks => Set<WorkflowTask>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Supplier>().HasIndex(s => s.TaxNumber).IsUnique();
        b.Entity<Supplier>().HasIndex(s => s.RegistrationNumber).IsUnique();
        b.Entity<Requisition>().Property(r => r.TotalAmount).HasPrecision(18, 2);
        b.Entity<Bid>().Property(x => x.DisclosedAmount).HasPrecision(18, 2);
        b.Entity<ApprovalRule>().Property(r => r.Value).HasPrecision(18, 2);
        b.Entity<FormDefinition>().HasIndex(f => new { f.Name, f.Version }).IsUnique();
        b.Entity<AuditLog>().HasIndex(a => a.Timestamp);
        base.OnModelCreating(b);
    }
}
#endif
