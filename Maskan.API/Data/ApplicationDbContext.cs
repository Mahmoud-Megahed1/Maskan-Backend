using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Maskan.API.Entities;

namespace Maskan.API.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<City> Cities { get; set; }
        public DbSet<District> Districts { get; set; }
        public DbSet<Property> Properties { get; set; }
        public DbSet<PropertyImage> PropertyImages { get; set; }
        public DbSet<Amenity> Amenities { get; set; }
        public DbSet<PropertyAmenity> PropertyAmenities { get; set; }
        public DbSet<Favorite> Favorites { get; set; }
        public DbSet<Inquery> Inqueries { get; set; }
        public DbSet<Conversation> Conversations { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<SavedSearch> SavedSearches { get; set; }
        public DbSet<AppNotification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<PropertyAmenity>()
                .HasKey(pa => new { pa.PropertyId, pa.AmenityId });

            modelBuilder.Entity<Favorite>()
                .HasIndex(f => new { f.PropertyId, f.UserId })
                .IsUnique();

            modelBuilder.Entity<Property>(entity =>
            {
                entity.Property(p => p.Price).HasPrecision(18, 2);
                entity.Property(p => p.Area).HasPrecision(18, 2);
                entity.Property(p => p.EstimatedFairPrice).HasPrecision(18, 2);

                entity.HasOne(p => p.Owner)
                      .WithMany(u => u.Properties)
                      .HasForeignKey(p => p.OwnerId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Conversation>(entity =>
            {
                entity.HasIndex(c => new { c.BuyerId, c.OwnerId, c.PropertyId })
                      .IsUnique();

                entity.HasOne(c => c.Buyer)
                      .WithMany()
                      .HasForeignKey(c => c.BuyerId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(c => c.Owner)
                      .WithMany()
                      .HasForeignKey(c => c.OwnerId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(c => c.Property)
                      .WithMany()
                      .HasForeignKey(c => c.PropertyId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Message>(entity =>
            {
                entity.HasOne(m => m.Conversation)
                      .WithMany(c => c.Messages)
                      .HasForeignKey(m => m.ConversationId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(m => m.Sender)
                      .WithMany()
                      .HasForeignKey(m => m.SenderId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(m => m.Receiver)
                      .WithMany()
                      .HasForeignKey(m => m.ReceiverId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Inquery>(entity =>
            {
                entity.HasOne(i => i.Buyer)
                      .WithMany()
                      .HasForeignKey(i => i.BuyerId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SavedSearch>(entity =>
            {
                entity.HasOne(s => s.User)
                      .WithMany()
                      .HasForeignKey(s => s.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AppNotification>(entity =>
            {
                entity.HasKey(n => n.NotificationId);
                entity.HasOne(n => n.User)
                      .WithMany()
                      .HasForeignKey(n => n.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
