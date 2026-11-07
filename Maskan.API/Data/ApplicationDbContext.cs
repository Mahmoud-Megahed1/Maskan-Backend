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
        public DbSet<District> Districts { get; set;  } 
        public DbSet<Property> Properties { get; set; }
        public DbSet<PropertyImage> PropertyImages { get; set; } 
        public DbSet<Amenity> Amenities { get; set; } 
        public DbSet<PropertyAmenity> PropertyAmenities { get; set; } 
        public DbSet<Favorite> Favorites { get; set; } 
        public DbSet<Inquery> Inqueries { get; set; } 
        public DbSet <Message> Messages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder) 
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<PropertyAmenity>()
                .HasKey(pa => new { pa.PropertyId, pa.AmenityId });

            modelBuilder.Entity<Favorite>()
                .HasIndex(f => new { f.PropertyId, f.UserId })
                .IsUnique();

            modelBuilder.Entity<Property>(entity => { 
                entity.Property(p => p.Price).HasPrecision(18, 2);
                entity.Property(p => p.Area).HasPrecision(18, 2);
                entity.Property(p => p.EstimatedFairPrice).HasPrecision(18, 2);

                entity.HasOne(p => p.Owner)
                      .WithMany(u => u.Properties ) 
                      .HasForeignKey(p => p.OwnerId)
                      .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<Message>(entity =>
            {
                entity.HasOne(m => m.Sender)
                      .WithMany()
                      .HasForeignKey(m => m.SenderId)
                      .OnDelete(DeleteBehavior.Restrict);
                
                entity.HasOne(m => m.Receiver)
                      .WithMany()
                      .HasForeignKey(m => m.ReceiverId)
                      .OnDelete(DeleteBehavior.Restrict);
            }
            ); 
            modelBuilder.Entity<Inquery>(entity =>
            {
                entity.HasOne(i => i.Buyer)
                      .WithMany()
                      .HasForeignKey(i => i.BuyerId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

        }
 
    }
}
