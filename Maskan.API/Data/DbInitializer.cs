using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Maskan.API.Entities;
using System.Text.Json;

namespace Maskan.API.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider, bool isDevelopment)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            await context.Database.MigrateAsync();

            string[] roleNames = { "Admin", "Buyer", "Seller", "Broker" };
            foreach (var roleName in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            if (isDevelopment)
            {
                await EnsureSeedUserAsync(userManager, "admin@maskan.com", "Admin@123456", "مدير منصه مسكن", "Admin", null);
                var agentAhmed = await EnsureSeedUserAsync(userManager, "ahmed@maskan.com", "Demo@123456", "Ahmed Mohamed", "Broker", "+201001112223");
                var agentSara = await EnsureSeedUserAsync(userManager, "sara@maskan.com", "Demo@123456", "Sara El-Sayed", "Broker", "+201002223334");

                await SeedCatalogAsync(context);
                await SeedDemoPropertiesAsync(context, agentAhmed, agentSara);
            }
            else
            {
                await SeedCatalogAsync(context);
            }
        }

        private static async Task<ApplicationUser?> EnsureSeedUserAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string password,
            string fullName,
            string role,
            string? phone)
        {
            var existing = await userManager.FindByEmailAsync(email);
            if (existing != null) return existing;

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                PhoneNumber = phone,
                Role = role,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded) return null;
            await userManager.AddToRoleAsync(user, role);
            return user;
        }

        private static async Task SeedCatalogAsync(ApplicationDbContext context)
        {
            if (!await context.Amenities.AnyAsync())
            {
                var amenities = new List<Amenity>
                {
                    new() { NameAr = "مصعد", NameEn = "Elevator" },
                    new() { NameAr = "حمام سباحه", NameEn = "Swimming Pool" },
                    new() { NameAr = "أمن وحراسة", NameEn = "Security" },
                    new() { NameAr = "موقف سيارات", NameEn = "Parking" },
                    new() { NameAr = "حديقة خاصة", NameEn = "Garden" },
                    new() { NameAr = "صالة رياضية (جيم)", NameEn = "Gym" }
                };
                await context.Amenities.AddRangeAsync(amenities);
                await context.SaveChangesAsync();
            }

            if (!await context.Cities.AnyAsync())
            {
                var jsonPath = Path.Combine(AppContext.BaseDirectory, "Data", "Seeds", "egypt_cities_districts.json");
                if (File.Exists(jsonPath))
                {
                    var jsonData = await File.ReadAllTextAsync(jsonPath);
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var cities = JsonSerializer.Deserialize<List<City>>(jsonData, options);
                    if (cities != null && cities.Any())
                    {
                        await context.Cities.AddRangeAsync(cities);
                        await context.SaveChangesAsync();
                    }
                }
            }
        }

        private static async Task SeedDemoPropertiesAsync(ApplicationDbContext context, ApplicationUser? ahmed, ApplicationUser? sara)
        {
            if (await context.Properties.AnyAsync() || ahmed == null || sara == null) return;

            var districts = await context.Districts.Include(d => d.City).ToListAsync();
            if (districts.Count == 0) return;

            var amenities = await context.Amenities.ToListAsync();
            int PickDistrict(params string[] keywords)
            {
                foreach (var kw in keywords)
                {
                    var match = districts.FirstOrDefault(d =>
                        d.DistrictNameEn.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        d.City.CityNameEn.Contains(kw, StringComparison.OrdinalIgnoreCase));
                    if (match != null) return match.DistrictId;
                }
                return districts[0].DistrictId;
            }

            var demos = new List<Property>
            {
                new()
                {
                    Title = "Luxury Apartment in El Lotus",
                    Description = "Spacious 3-bedroom apartment in New Cairo featuring modern finishing, natural lighting, and 24/7 security.",
                    PropertyType = "Apartment",
                    ListingType = "sale",
                    Category = "residential",
                    Price = 7500000,
                    Area = 180,
                    Bedrooms = 3,
                    Bathrooms = 2,
                    Finishing = "Lux",
                    EstimatedFairPrice = 7950000,
                    DealRating = "good",
                    Latitude = 30.0300,
                    Longitude = 31.4700,
                    DistrictId = PickDistrict("Lotus", "New Cairo", "Cairo"),
                    OwnerId = ahmed.Id,
                    CreatedAt = DateTime.UtcNow.AddDays(-1)
                },
                new()
                {
                    Title = "Modern Compound Villa",
                    Description = "Standalone family villa for rent in 6th of October with private garden, swimming pool access, and covered parking.",
                    PropertyType = "Villa",
                    ListingType = "rent",
                    Category = "residential",
                    Price = 35000,
                    Area = 350,
                    Bedrooms = 4,
                    Bathrooms = 3,
                    Finishing = "Ultra Lux",
                    EstimatedFairPrice = 34000,
                    DealRating = "fair",
                    Latitude = 29.9285,
                    Longitude = 30.9188,
                    DistrictId = PickDistrict("October", "Giza"),
                    OwnerId = sara.Id,
                    CreatedAt = DateTime.UtcNow.AddDays(-2)
                },
                new()
                {
                    Title = "Corner Townhouse Zayed",
                    Description = "Corner townhouse in Sheikh Zayed with private roof terrace, landscaped garden, and modern kitchen.",
                    PropertyType = "Townhouse",
                    ListingType = "sale",
                    Category = "new_projects",
                    Price = 5200000,
                    Area = 220,
                    Bedrooms = 3,
                    Bathrooms = 3,
                    Finishing = "Lux",
                    EstimatedFairPrice = 6200000,
                    DealRating = "good",
                    Latitude = 30.0131,
                    Longitude = 30.9740,
                    DistrictId = PickDistrict("Zayed", "Sheikh Zayed", "Giza"),
                    OwnerId = ahmed.Id,
                    CreatedAt = DateTime.UtcNow.AddDays(-3)
                },
                new()
                {
                    Title = "Cozy Studio Maadi",
                    Description = "Bright furnished studio close to Degla Maadi with elevator, security, and fast access to metro.",
                    PropertyType = "Studio",
                    ListingType = "rent",
                    Category = "residential",
                    Price = 15000,
                    Area = 65,
                    Bedrooms = 1,
                    Bathrooms = 1,
                    Finishing = "Lux",
                    EstimatedFairPrice = 14500,
                    DealRating = "fair",
                    Latitude = 29.9602,
                    Longitude = 31.2569,
                    DistrictId = PickDistrict("Maadi", "Cairo"),
                    OwnerId = sara.Id,
                    CreatedAt = DateTime.UtcNow.AddDays(-4)
                },
                new()
                {
                    Title = "Nile View Penthouse",
                    Description = "Panoramic Zamalek penthouse featuring 4 bedrooms, wide reception terrace, and private garage spaces.",
                    PropertyType = "Penthouse",
                    ListingType = "sale",
                    Category = "residential",
                    Price = 12500000,
                    Area = 300,
                    Bedrooms = 4,
                    Bathrooms = 4,
                    Finishing = "Ultra Lux",
                    EstimatedFairPrice = 12100000,
                    DealRating = "fair",
                    Latitude = 30.0626,
                    Longitude = 31.2197,
                    DistrictId = PickDistrict("Zamalek", "Cairo"),
                    OwnerId = ahmed.Id,
                    CreatedAt = DateTime.UtcNow.AddDays(-5)
                },
                new()
                {
                    Title = "Prime Administrative Office",
                    Description = "Ready commercial office floor in Heliopolis suitable for startups and clinics with elevator and 24/7 security.",
                    PropertyType = "Apartment",
                    ListingType = "rent",
                    Category = "commercial",
                    Price = 45000,
                    Area = 200,
                    Bedrooms = 0,
                    Bathrooms = 2,
                    Finishing = "Lux",
                    EstimatedFairPrice = 43000,
                    DealRating = "fair",
                    Latitude = 30.0911,
                    Longitude = 31.3225,
                    DistrictId = PickDistrict("Heliopolis", "Nasr", "Cairo"),
                    OwnerId = sara.Id,
                    CreatedAt = DateTime.UtcNow.AddDays(-6)
                }
            };

            for (var i = 0; i < demos.Count; i++)
            {
                var p = demos[i];
                p.PropertyImages.Add(new PropertyImage { FileName = $"https://picsum.photos/seed/maskan-{i + 1}-1/900/650", IsPrimary = true });
                p.PropertyImages.Add(new PropertyImage { FileName = $"https://picsum.photos/seed/maskan-{i + 1}-2/900/650", IsPrimary = false });
                foreach (var a in amenities.Take(4))
                {
                    p.PropertyAmenities.Add(new PropertyAmenity { AmenityId = a.AmenityId });
                }
            }

            await context.Properties.AddRangeAsync(demos);
            await context.SaveChangesAsync();
        }
    }
}
