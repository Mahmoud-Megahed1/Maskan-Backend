using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Maskan.API.Entities;
using System.Text.Json;

namespace Maskan.API.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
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
            var defaultAdminEmail = "admin@maskan.com";
            var existingAdmin = await userManager.FindByEmailAsync(defaultAdminEmail);
            if (existingAdmin == null)
            {
                var adminUser = new ApplicationUser
                {
                    UserName = defaultAdminEmail,
                    Email = defaultAdminEmail,
                    FullName = "مدير منصه مسكن",
                    Role = "Admin",
                    EmailConfirmed = true
                };
                var createAdminResult = await userManager.CreateAsync(adminUser, "Admin@123456");
                if (createAdminResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }
        if (!await context.Amenities.AnyAsync())
            {
                var amenities = new List<Amenity>
                {
                    new() {NameAr = "مصعد", NameEn = "Elevator"} ,
                    new() {NameAr = "حمام سباحه", NameEn = "Swimming Pool"} ,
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
                var jsonPath = Path.Combine (AppContext.BaseDirectory, "Data" , "Seeds" , "egypt_cities_districts.json");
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
        }
    }
