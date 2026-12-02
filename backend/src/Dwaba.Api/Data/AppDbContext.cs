using Dwaba.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Dwaba.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Region> Regions => Set<Region>();
    public DbSet<Crop> Crops => Set<Crop>();
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<ListingPhoto> ListingPhotos => Set<ListingPhoto>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderEvent> OrderEvents => Set<OrderEvent>();
    public DbSet<Delivery> Deliveries => Set<Delivery>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.HasIndex(x => x.Phone).IsUnique();
            e.Property(x => x.Phone).HasMaxLength(20).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(120);
            e.Property(x => x.BusinessName).HasMaxLength(120);
            e.Property(x => x.RejectionReason).HasMaxLength(500);
            e.HasOne(x => x.Region).WithMany().HasForeignKey(x => x.RegionId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<Region>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(80).IsRequired();
            e.Property(x => x.District).HasMaxLength(80);
            e.HasIndex(x => new { x.Name, x.District }).IsUnique();
        });

        b.Entity<Crop>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Name).HasMaxLength(60).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(60).IsRequired();
        });

        b.Entity<Listing>(e =>
        {
            e.Property(x => x.Description).HasMaxLength(1000);
            e.HasIndex(x => new { x.Status, x.CropId, x.RegionId });
            e.HasOne(x => x.Farmer).WithMany().HasForeignKey(x => x.FarmerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Crop).WithMany(c => c.Listings).HasForeignKey(x => x.CropId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Region).WithMany().HasForeignKey(x => x.RegionId).OnDelete(DeleteBehavior.Restrict);
            e.Ignore(x => x.BestBefore);
        });

        b.Entity<ListingPhoto>(e =>
        {
            e.Property(x => x.FileKey).HasMaxLength(300).IsRequired();
            e.Property(x => x.PreviewKey).HasMaxLength(300).IsRequired();
            e.HasOne(x => x.Listing).WithMany(l => l.Photos).HasForeignKey(x => x.ListingId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Order>(e =>
        {
            e.Property(x => x.DropoffAddress).HasMaxLength(300);
            e.Property(x => x.BuyerNote).HasMaxLength(500);
            e.HasIndex(x => new { x.FarmerId, x.Status });
            e.HasIndex(x => new { x.BuyerId, x.Status });
            e.HasOne(x => x.Buyer).WithMany().HasForeignKey(x => x.BuyerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Listing).WithMany().HasForeignKey(x => x.ListingId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Delivery).WithOne(d => d.Order).HasForeignKey<Delivery>(d => d.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<OrderEvent>(e =>
        {
            e.Property(x => x.Type).HasMaxLength(40).IsRequired();
            e.Property(x => x.Note).HasMaxLength(500);
            e.HasOne(x => x.Order).WithMany(o => o.Events).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Delivery>(e =>
        {
            e.Property(x => x.DropoffAddress).HasMaxLength(300);
            e.Property(x => x.ProofNote).HasMaxLength(500);
            e.HasIndex(x => new { x.DriverId, x.Status });
            e.HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<Review>(e =>
        {
            e.Property(x => x.Comment).HasMaxLength(600);
            e.HasIndex(x => new { x.OrderId, x.RaterId, x.RateeId }).IsUnique();
            e.HasIndex(x => x.RateeId);
        });

        b.Entity<OtpChallenge>(e =>
        {
            e.Property(x => x.Phone).HasMaxLength(20).IsRequired();
            e.Property(x => x.CodeHash).IsRequired();
            e.HasIndex(x => new { x.Phone, x.ConsumedAt });
        });

        b.Entity<AuditLog>(e =>
        {
            e.Property(x => x.Action).HasMaxLength(80).IsRequired();
            e.Property(x => x.TargetType).HasMaxLength(40).IsRequired();
            e.Property(x => x.Details).HasMaxLength(1000);
            e.HasIndex(x => x.CreatedAt);
        });

        // SQLite (dev/test) cannot ORDER BY a DateTimeOffset; store it as a sortable binary value
        // there. PostgreSQL (production) keeps native timestamptz.
        if (Database.IsSqlite())
        {
            var converter = new DateTimeOffsetToBinaryConverter();
            foreach (var entity in b.Model.GetEntityTypes())
                foreach (var property in entity.GetProperties())
                    if (property.ClrType == typeof(DateTimeOffset) || property.ClrType == typeof(DateTimeOffset?))
                        property.SetValueConverter(converter);
        }
    }
}
