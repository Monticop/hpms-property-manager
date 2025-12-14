using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using HPMS.Areas.Identity.Data;
using HPMS;

namespace HPMS.Areas.Identity.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Property> Properties { get; set; }
        public DbSet<Unit> Units { get; set; }
        public DbSet<WorkOrder> WorkOrders { get; set; }
        public DbSet<Expense> Expenses { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<RentAgreement> RentAgreements { get; set; }
        public DbSet<Commission> Commissions { get; set; }
        public DbSet<Report> Reports { get; set; }
        public DbSet<CondominiumServiceCharge> CondominiumServiceCharges { get; set; }

   protected override void OnModelCreating(ModelBuilder builder)
{
    base.OnModelCreating(builder);

    // Configure decimal precision for all decimal properties
    foreach (var property in builder.Model.GetEntityTypes()
        .SelectMany(t => t.GetProperties())
        .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
    {
        property.SetColumnType("decimal(18,2)");
    }

    // Configure User
    builder.Entity<ApplicationUser>()
        .Property(u => u.Role)
        .HasConversion<string>();

    // Configure Property
    builder.Entity<Property>()
        .HasOne(p => p.Owner)
        .WithMany()
        .HasForeignKey(p => p.OwnerId)
        .OnDelete(DeleteBehavior.Restrict);

    builder.Entity<Property>()
        .Property(p => p.PropertyType)
        .HasConversion<string>();

    builder.Entity<Property>()
        .Property(p => p.PaymentMode)
        .HasConversion<string>();

    // Configure Unit
    builder.Entity<Unit>()
        .HasOne(u => u.Property)
        .WithMany(p => p.Units)
        .HasForeignKey(u => u.PropertyId)
        .OnDelete(DeleteBehavior.Cascade);

    builder.Entity<Unit>()
        .Property(u => u.Status)
        .HasConversion<string>();

    builder.Entity<Unit>()
        .HasOne(u => u.Tenant)
        .WithMany()
        .HasForeignKey(u => u.TenantId)
        .OnDelete(DeleteBehavior.NoAction);

    // Configure WorkOrder
    builder.Entity<WorkOrder>()
        .Property(w => w.Status)
        .HasConversion<string>();

    builder.Entity<WorkOrder>()
        .Property(w => w.Type)
        .HasConversion<string>();

    builder.Entity<WorkOrder>()
        .HasOne(w => w.Technician)
        .WithMany()
        .HasForeignKey(w => w.TechnicianId)
        .OnDelete(DeleteBehavior.NoAction);

    builder.Entity<WorkOrder>()
        .HasOne(w => w.Tenant)
        .WithMany()
        .HasForeignKey(w => w.TenantId)
        .OnDelete(DeleteBehavior.NoAction);

    builder.Entity<WorkOrder>()
        .HasOne(w => w.Property)
        .WithMany()
        .HasForeignKey(w => w.PropertyId)
        .OnDelete(DeleteBehavior.Cascade);

    // Configure Expense
    builder.Entity<Expense>()
        .Property(e => e.ExpenseType)
        .HasConversion<string>();

    builder.Entity<Expense>()
        .Property(e => e.Category)
        .HasConversion<string>();

    builder.Entity<Expense>()
        .Property(e => e.Status)
        .HasConversion<string>();

    builder.Entity<Expense>()
        .HasOne(e => e.RecordedBy)
        .WithMany()
        .HasForeignKey(e => e.RecordedById)
        .OnDelete(DeleteBehavior.NoAction);

    // Configure Payment
    builder.Entity<Payment>()
        .HasOne(p => p.RecordedBy)
        .WithMany()
        .HasForeignKey(p => p.RecordedById)
        .OnDelete(DeleteBehavior.NoAction);

    // Configure RentAgreement
    builder.Entity<RentAgreement>()
        .HasOne(r => r.Tenant)
        .WithMany()
        .HasForeignKey(r => r.TenantId)
        .OnDelete(DeleteBehavior.NoAction);

    builder.Entity<RentAgreement>()
        .HasOne(r => r.Unit)
        .WithMany()
        .HasForeignKey(r => r.UnitId)
        .OnDelete(DeleteBehavior.NoAction);

    // Configure Commission
    builder.Entity<Commission>()
        .HasOne(c => c.Referrer)
        .WithMany()
        .HasForeignKey(c => c.ReferrerId)
        .OnDelete(DeleteBehavior.NoAction);

    builder.Entity<Commission>()
        .HasOne(c => c.Officer)
        .WithMany()
        .HasForeignKey(c => c.OfficerId)
        .OnDelete(DeleteBehavior.NoAction);

    builder.Entity<Commission>()
        .HasOne(c => c.Supervisor)
        .WithMany()
        .HasForeignKey(c => c.SupervisorId)
        .OnDelete(DeleteBehavior.NoAction);

    builder.Entity<Commission>()
        .HasOne(c => c.Payment)
        .WithMany()
        .HasForeignKey(c => c.PaymentId)
        .OnDelete(DeleteBehavior.Cascade);

    // Configure Report
    builder.Entity<Report>()
        .HasOne(r => r.Owner)
        .WithMany()
        .HasForeignKey(r => r.OwnerId)
        .OnDelete(DeleteBehavior.NoAction);

    // Configure User relationships
    builder.Entity<ApplicationUser>()
        .HasOne(u => u.Referrer)
        .WithMany()
        .HasForeignKey(u => u.ReferrerId)
        .OnDelete(DeleteBehavior.Restrict);

    builder.Entity<ApplicationUser>()
        .HasOne(u => u.Supervisor)
        .WithMany()
        .HasForeignKey(u => u.SupervisorId)
        .OnDelete(DeleteBehavior.Restrict);
}
}
}
