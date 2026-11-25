using Microsoft.EntityFrameworkCore;
using SmartFault.Web.Helpers;
using SmartFault.Web.Models;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Data;

public class SmartFaultDbContext : DbContext
{
    public SmartFaultDbContext(DbContextOptions<SmartFaultDbContext> options)
        : base(options)
    {
    }

    public DbSet<Fault> Faults { get; set; }
    public DbSet<FaultPhoto> FaultPhotos { get; set; }
    public DbSet<WorkOrder> WorkOrders { get; set; }
    public DbSet<Employee> Employees { get; set; }
    public DbSet<AppUser> Users { get; set; }
    public DbSet<LogEntry> Logs { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<PlannedOutage> PlannedOutages { get; set; }
    public DbSet<OutageAssignment> OutageAssignments { get; set; }
    public DbSet<WorkOrderAssignment> WorkOrderAssignments { get; set; }
    public DbSet<WorkOrderNote> WorkOrderNotes { get; set; }
    public DbSet<AccountToken> AccountTokens { get; set; }

    // Sabit listeler yerine veriler artık DB tablolarından geliyor.
    public DbSet<FaultCategory> Categories { get; set; }
    public DbSet<Team> Teams { get; set; }

    // Enum değerlerini DB'de sayı yerine okunabilir metin olarak saklar.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Role>().HaveConversion<string>();
        configurationBuilder.Properties<Priority>().HaveConversion<string>();
        configurationBuilder.Properties<FaultStatus>().HaveConversion<string>();
        configurationBuilder.Properties<WorkOrderStatus>().HaveConversion<string>();
        configurationBuilder.Properties<EmployeeStatus>().HaveConversion<string>();
        configurationBuilder.Properties<OutageStatus>().HaveConversion<string>();
        configurationBuilder.Properties<WorkOrderHoldReason>().HaveConversion<string>();
        configurationBuilder.Properties<WorkOrderRejectionReason>().HaveConversion<string>();
        configurationBuilder.Properties<AssignmentRole>().HaveConversion<string>();
        configurationBuilder.Properties<AssignmentEndReason>().HaveConversion<string>();
        configurationBuilder.Properties<AccountTokenPurpose>().HaveConversion<string>();
        configurationBuilder.Properties<PhotoSource>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Fault>()
            .OwnsOne(f => f.Ai, ai =>
            {
                ai.OwnsMany(a => a.Alternatives);
            });

        // E-posta adresi tekil olmalı.
        modelBuilder.Entity<AppUser>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Employee silinirse bağlı hesabın EmployeeId'si null olur.
        modelBuilder.Entity<AppUser>()
            .HasOne<Employee>()
            .WithOne()
            .HasForeignKey<AppUser>(u => u.EmployeeId)
            .OnDelete(DeleteBehavior.SetNull);

        // Kullanıcı silinirse Fault üzerindeki UserId null olur.
        modelBuilder.Entity<Fault>()
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Fault silinirse bağlı WorkOrder kayıtları da silinir.
        modelBuilder.Entity<WorkOrder>()
            .HasOne<Fault>()
            .WithMany()
            .HasForeignKey(w => w.FaultId)
            .OnDelete(DeleteBehavior.Cascade);

        // Fault silinirse bağlı fotoğraflar da silinir.
        modelBuilder.Entity<Fault>()
            .HasMany(f => f.Photos)
            .WithOne()
            .HasForeignKey(p => p.FaultId)
            .OnDelete(DeleteBehavior.Cascade);

        // Mevcut fotoğraflar migration'da 'Reporter' alır. UploadedByUserId'ye bilerek FK yok:
        // kullanıcı silinse de fotoğrafı kimin yüklediği kaydı kalır.
        modelBuilder.Entity<FaultPhoto>()
            .Property(p => p.Source)
            .HasDefaultValue(PhotoSource.Reporter);

        // Employee silinirse iş emrindeki EmployeeId null olur.
        modelBuilder.Entity<WorkOrder>()
            .HasOne(w => w.Employee)
            .WithMany()
            .HasForeignKey(w => w.EmployeeId)
            .OnDelete(DeleteBehavior.SetNull);

        // Materials listesini tek bir metin sütununda saklar.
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

        // Kategori adları tekil olmalı.
        modelBuilder.Entity<FaultCategory>()
            .HasIndex(c => c.Name)
            .IsUnique();

        // Ekip adı tekil olmalı.
        modelBuilder.Entity<Team>()
            .HasIndex(t => t.Name)
            .IsUnique();

        // Kategori silinirse Fault'un CategoryId'si null olur.
        modelBuilder.Entity<Fault>()
            .HasOne(f => f.Category)
            .WithMany()
            .HasForeignKey(f => f.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        // Employee her zaman bir Team'e bağlıdır; kullanılan Team silinemez.
        modelBuilder.Entity<Employee>()
            .HasOne(e => e.Team)
            .WithMany()
            .HasForeignKey(e => e.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        // Kullanıcı silinirse log kaybolmaz, UserId null olur.
        modelBuilder.Entity<LogEntry>()
            .HasOne(l => l.User)
            .WithMany()
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Kullanıcı silinirse bildirim kaybolmaz, UserId null olur.
        modelBuilder.Entity<Notification>()
            .HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // SQL ile elle kayıt eklenirse CreatedAt boş kalmaz.
        modelBuilder.Entity<Notification>()
            .Property(n => n.CreatedAt)
            .HasDefaultValueSql("GETDATE()");

        // Koordinatlar verilmişse geçerli WGS 84 aralığında olmalı; null serbest.
        modelBuilder.Entity<Fault>()
            .ToTable(t =>
            {
                t.HasCheckConstraint("CK_Fault_Latitude",
                    "[Latitude] IS NULL OR ([Latitude] >= -90 AND [Latitude] <= 90)");
                t.HasCheckConstraint("CK_Fault_Longitude",
                    "[Longitude] IS NULL OR ([Longitude] >= -180 AND [Longitude] <= 180)");
            });

        // Kesintiyi oluşturan kullanıcı silinirse kesinti korunur, alan null olur.
        modelBuilder.Entity<PlannedOutage>()
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(o => o.CreatedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Kesinti silinirse ona ait atamalar da silinir (atamanın tek başına anlamı yok).
        modelBuilder.Entity<OutageAssignment>()
            .HasOne(a => a.Outage)
            .WithMany(o => o.Assignments)
            .HasForeignKey(a => a.OutageId)
            .OnDelete(DeleteBehavior.Cascade);

        // Personel silinirse atama geçmişi korunur, EmployeeId null olur.
        modelBuilder.Entity<OutageAssignment>()
            .HasOne(a => a.Employee)
            .WithMany()
            .HasForeignKey(a => a.EmployeeId)
            .OnDelete(DeleteBehavior.SetNull);

        // Aynı ekibi aynı kesintiye ikinci kez AKTİF olarak atamayı engeller.
        // Filtreli index: kapanmış (EndedOn dolu) atamalar tekrar edebilir.
        modelBuilder.Entity<OutageAssignment>()
            .HasIndex(a => new { a.OutageId, a.Team })
            .HasFilter("[EndedOn] IS NULL")
            .IsUnique();

        // Kesinti bitişi başlangıcından önce olamaz.
        modelBuilder.Entity<PlannedOutage>()
            .ToTable(t => t.HasCheckConstraint("CK_PlannedOutage_Window", "[EndsOn] >= [StartsOn]"));

        // İş emri silinirse ona ait atamalar da silinir.
        modelBuilder.Entity<WorkOrderAssignment>()
            .HasOne(a => a.WorkOrder)
            .WithMany(w => w.Assignments)
            .HasForeignKey(a => a.WorkOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Personel silinirse atama geçmişi korunur, EmployeeId null olur.
        modelBuilder.Entity<WorkOrderAssignment>()
            .HasOne(a => a.Employee)
            .WithMany()
            .HasForeignKey(a => a.EmployeeId)
            .OnDelete(DeleteBehavior.SetNull);

        // Aynı ekip aynı iş emrine ikinci kez aktif atanamaz; kapanmış atamalar tekrar edebilir.
        modelBuilder.Entity<WorkOrderAssignment>()
            .HasIndex(a => new { a.WorkOrderId, a.Team })
            .HasFilter("[EndedOn] IS NULL")
            .IsUnique();

        // Bir iş emrinde aynı anda yalnızca BİR aktif Primary ekip olabilir.
        // "Devir" ile "destek ekleme" ayrımının veritabanı düzeyindeki güvencesi.
        modelBuilder.Entity<WorkOrderAssignment>()
            .HasIndex(a => a.WorkOrderId)
            .HasFilter("[EndedOn] IS NULL AND [Role] = 'Primary'")
            .IsUnique()
            .HasDatabaseName("IX_WorkOrderAssignments_SinglePrimary");

        // İş emri silinirse ona ait günlük notları da silinir.
        modelBuilder.Entity<WorkOrderNote>()
            .HasOne(n => n.WorkOrder)
            .WithMany()
            .HasForeignKey(n => n.WorkOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Not yazan kullanıcı silinirse not korunur, AuthorUserId null olur
        // (yazarın adı zaten AuthorName'de anlık kayıtlı).
        modelBuilder.Entity<WorkOrderNote>()
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(n => n.AuthorUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<WorkOrderNote>().HasIndex(n => new { n.WorkOrderId, n.CreatedOn });

        // Kullanıcı silinirse ona ait aktivasyon/sıfırlama token'ları da silinir.
        modelBuilder.Entity<AccountToken>()
            .HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Ham token'ın özeti tekil; doğrulama bu sütun üzerinden yapılır.
        modelBuilder.Entity<AccountToken>()
            .HasIndex(t => t.TokenHash)
            .IsUnique();

        // "Bu kullanıcının bu amaçtaki açık token'ları" sorgusu için.
        modelBuilder.Entity<AccountToken>()
            .HasIndex(t => new { t.UserId, t.Purpose });

        // SQL Server string PK/FK alanları için uzunluk sınırı.
        modelBuilder.Entity<Fault>().Property(f => f.Id).HasMaxLength(20);
        modelBuilder.Entity<WorkOrder>().Property(w => w.Id).HasMaxLength(20);
        modelBuilder.Entity<WorkOrder>().Property(w => w.FaultId).HasMaxLength(20);
        modelBuilder.Entity<PlannedOutage>().Property(o => o.Id).HasMaxLength(20);
        modelBuilder.Entity<OutageAssignment>().Property(a => a.OutageId).HasMaxLength(20);
        modelBuilder.Entity<OutageAssignment>().Property(a => a.Team).HasMaxLength(InputLimits.TeamName);
        modelBuilder.Entity<WorkOrderAssignment>().Property(a => a.WorkOrderId).HasMaxLength(20);
        modelBuilder.Entity<WorkOrderAssignment>().Property(a => a.Team).HasMaxLength(InputLimits.TeamName);
        modelBuilder.Entity<WorkOrderNote>().Property(n => n.WorkOrderId).HasMaxLength(20);
        modelBuilder.Entity<WorkOrderNote>().Property(n => n.AuthorName).HasMaxLength(InputLimits.Name);
        modelBuilder.Entity<WorkOrderNote>().Property(n => n.Team).HasMaxLength(InputLimits.TeamName);
        modelBuilder.Entity<WorkOrderNote>().Property(n => n.Body).HasMaxLength(InputLimits.Description);
        modelBuilder.Entity<PlannedOutage>().Property(o => o.Area).HasMaxLength(InputLimits.Address);
        modelBuilder.Entity<PlannedOutage>().Property(o => o.PublicDescription).HasMaxLength(InputLimits.Description);
        modelBuilder.Entity<AccountToken>().Property(t => t.TokenHash).HasMaxLength(64);
        modelBuilder.Entity<AppUser>().Property(u => u.SecurityStamp).HasMaxLength(32);
    }
}