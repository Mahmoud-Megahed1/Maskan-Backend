using Microsoft.AspNetCore.Identity;
namespace Maskan.API.Entities
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;     
        public string? AvatarFileName { get; set; }
        public string Role { get; set; } = "Buyer"; // Buyer , Seller, Broker , Admin 
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow; 
        public ICollection<Property> Properties { get; set; } = new List<Property>();   
        public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();     

    }
}