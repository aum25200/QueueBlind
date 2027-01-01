using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using QueueBlind.Domain;

namespace QueueBlind.Infrastructure;

public class ApplicationUser : IdentityUser
{
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid? OrganizationId { get; set; }
    public Organization? Organization { get; set; }
    public string DisplayName { get; set; } = "";
}
public class UserLocation : Entity
{
    public string UserId { get; set; } = "";
    public Guid LocationId { get; set; }
    public bool Saved { get; set; }
    public bool Assigned { get; set; }
}
public class QueueDb(DbContextOptions<QueueDb> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<ServiceArea> ServiceAreas => Set<ServiceArea>();
    public DbSet<ServiceCounter> ServiceCounters => Set<ServiceCounter>();
    public DbSet<QueueObservation> QueueObservations => Set<QueueObservation>();
    public DbSet<QueueSnapshot> QueueSnapshots => Set<QueueSnapshot>();
    public DbSet<WaitPrediction> WaitPredictions => Set<WaitPrediction>();
    public DbSet<VisitorReport> VisitorReports => Set<VisitorReport>();
    public DbSet<StaffUpdate> StaffUpdates => Set<StaffUpdate>();
    public DbSet<CameraDevice> CameraDevices => Set<CameraDevice>();
    public DbSet<DetectionEvent> DetectionEvents => Set<DetectionEvent>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<UserLocation> UserLocations => Set<UserLocation>();
    public DbSet<QueueSubscription> QueueSubscriptions => Set<QueueSubscription>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<ApplicationUser>().HasOne(x => x.Organization).WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<AuditLog>().HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Location>().HasIndex(x => new { x.OrganizationId, x.Name }).IsUnique();
        b.Entity<ServiceArea>().HasIndex(x => new { x.LocationId, x.Name }).IsUnique();
        b.Entity<ServiceCounter>().HasIndex(x => new { x.ServiceAreaId, x.Name }).IsUnique();
        b.Entity<QueueObservation>().HasIndex(x => new { x.ServiceAreaId, x.Source, x.ObservedAt });
        b.Entity<QueueSnapshot>().HasIndex(x => new { x.ServiceAreaId, x.CreatedAt });
        b.Entity<UserLocation>().HasIndex(x => new { x.UserId, x.LocationId }).IsUnique();
        b.Entity<UserLocation>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId);
        b.Entity<UserLocation>().HasOne<Location>().WithMany().HasForeignKey(x => x.LocationId);
        b.Entity<Notification>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId);
        b.Entity<QueueSubscription>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId);
        b.Entity<QueueSubscription>().HasIndex(x => new { x.UserId, x.ServiceAreaId }).IsUnique();
        b.Entity<AuditLog>().HasIndex(x => new { x.OrganizationId, x.CreatedAt });
        b.Entity<CameraDevice>().Property(x => x.KeyHash).HasMaxLength(64);
        foreach (var type in b.Model.GetEntityTypes().Where(t => typeof(Entity).IsAssignableFrom(t.ClrType)))
        {
            b.Entity(type.ClrType).HasQueryFilter(BuildFilter(type.ClrType));
        }
    }
    private static System.Linq.Expressions.LambdaExpression BuildFilter(Type type)
    {
        var p = System.Linq.Expressions.Expression.Parameter(type, "e");
        return System.Linq.Expressions.Expression.Lambda(
            System.Linq.Expressions.Expression.Equal(System.Linq.Expressions.Expression.Property(p, nameof(Entity.DeletedAt)),
                System.Linq.Expressions.Expression.Constant(null, typeof(DateTimeOffset?))), p);
    }
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var e in ChangeTracker.Entries<Entity>().Where(e => e.State == EntityState.Modified))
            e.Entity.UpdatedAt = DateTimeOffset.UtcNow;
        foreach (var e in ChangeTracker.Entries<ApplicationUser>().Where(e => e.State == EntityState.Modified))
            e.Entity.UpdatedAt = DateTimeOffset.UtcNow;
        return base.SaveChangesAsync(cancellationToken);
    }
}
public class DesignFactory : IDesignTimeDbContextFactory<QueueDb>
{
    public QueueDb CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<QueueDb>()
        .UseNpgsql(Environment.GetEnvironmentVariable("ConnectionStrings__QueueDb") ??
        "Host=localhost;Database=queueblind;Username=queueblind;Password=localdev").Options);
}
