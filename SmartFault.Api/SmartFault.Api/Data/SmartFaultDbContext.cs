using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Entities;
using SmartFault.Api.Enums;

namespace SmartFault.Api.Data;

// API'nin veritabanı kapısı. Migration yok: şemayı SmartFault.Web'in migration'ları yönetir.
public class SmartFaultDbContext : DbContext
{
    public SmartFaultDbContext(DbContextOptions<SmartFaultDbContext> options)
        : base(options)
    {
    }

    public DbSet<FaultCategory> Categories { get; set; }
    public DbSet<AppUser> Users { get; set; }
    public DbSet<LogEntry> Logs { get; set; }
    public DbSet<PlannedOutage> PlannedOutages { get; set; }
    public DbSet<OutageAssignment> OutageAssignments { get; set; }
    public DbSet<Team> Teams { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<Employee> Employees { get; set; }
    public DbSet<Fault> Faults { get; set; }
    public DbSet<FaultPhoto> FaultPhotos { get; set; }
    public DbSet<WorkOrder> WorkOrders { get; set; }
    public DbSet<WorkOrderAssignment> WorkOrderAssignments { get; set; }
    public DbSet<WorkOrderNote> WorkOrderNotes { get; set; }

    // Hesap aktivasyonu/parola sıfırlama token'ları.
    public DbSet<AccountToken> AccountTokens { get; set; }

    // PK string olduğu ve bu contextte migration olmadığı için FK konvansiyona bırakılmadı.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlannedOutage>()
            .HasMany(o => o.Assignments)
            .WithOne()
            .HasForeignKey(a => a.OutageId);

        // Bu sütunlar Faults tablosunda gömülü; Web ile aynı fiziksel sütunlar okunuyor.
        modelBuilder.Entity<Fault>()
            .OwnsOne(f => f.Ai, ai =>
            {
                ai.OwnsMany(a => a.Alternatives);
            });

        // OnDelete yazılmadı: bu context migration üretmiyor ve satır silmiyor.
        modelBuilder.Entity<WorkOrder>()
            .HasOne(w => w.Employee)
            .WithMany()
            .HasForeignKey(w => w.EmployeeId);

        modelBuilder.Entity<WorkOrderAssignment>()
            .HasOne(a => a.WorkOrder)
            .WithMany(w => w.Assignments)
            .HasForeignKey(a => a.WorkOrderId);

        modelBuilder.Entity<WorkOrderAssignment>()
            .HasOne(a => a.Employee)
            .WithMany()
            .HasForeignKey(a => a.EmployeeId);

        modelBuilder.Entity<WorkOrderNote>()
            .HasOne(n => n.WorkOrder)
            .WithMany()
            .HasForeignKey(n => n.WorkOrderId);

        // Kullanıcı silinirse log kaybolmaz, UserId null olur.
        modelBuilder.Entity<LogEntry>()
            .HasOne(l => l.User)
            .WithMany()
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // AccountToken → User ilişkisi Include için gerekli; kısıtlar Web'in migration'larında.
        modelBuilder.Entity<AccountToken>()
            .HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId);

        // Materials tek metin sütununda; dönüşüm Web'dekiyle aynı olmak zorunda.
        modelBuilder.Entity<WorkOrder>()
            .Property(w => w.Materials)
            .HasConversion(
                v => string.Join(';', v),
                v => v.Length == 0
                    ? new List<string>()
                    : v.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList())
            .Metadata.SetValueComparer(new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<List<string>>(
                (a, b) => (a ?? new()).SequenceEqual(b ?? new()),
                v => v.Aggregate(0, (h, s) => HashCode.Combine(h, s.GetHashCode())),
                v => v.ToList()));
    }

    // Kritik: enum'lar DB'ye metin olarak yazılır. Bu dönüşüm olmazsa EF sütunu int sanıp hata verir.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Role>().HaveConversion<string>();

        // PlannedOutage.Status için aynı gerekçe.
        configurationBuilder.Properties<OutageStatus>().HaveConversion<string>();

        // Fault.Priority / Fault.Status için aynı gerekçe.
        configurationBuilder.Properties<Priority>().HaveConversion<string>();
        configurationBuilder.Properties<FaultStatus>().HaveConversion<string>();

        // WorkOrder ve Employee için aynı gerekçe.
        configurationBuilder.Properties<WorkOrderStatus>().HaveConversion<string>();
        configurationBuilder.Properties<WorkOrderHoldReason>().HaveConversion<string>();
        configurationBuilder.Properties<WorkOrderRejectionReason>().HaveConversion<string>();
        configurationBuilder.Properties<AssignmentRole>().HaveConversion<string>();
        configurationBuilder.Properties<AssignmentEndReason>().HaveConversion<string>();
        configurationBuilder.Properties<EmployeeStatus>().HaveConversion<string>();

        // AccountToken.Purpose için aynı gerekçe.
        configurationBuilder.Properties<AccountTokenPurpose>().HaveConversion<string>();

        // FaultPhoto.Source için aynı gerekçe. Varsayılan değer şemada (Web migration'ı) tanımlı;
        // bu context her eklemede değeri açıkça yazar.
        configurationBuilder.Properties<PhotoSource>().HaveConversion<string>();
    }
}
