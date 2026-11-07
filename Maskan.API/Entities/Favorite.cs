namespace Maskan.API.Entities
{
    public class Favorite
{
        public int FavoriteId { get; set; }
        public string UserId { get; set; } = string.Empty; 
        public ApplicationUser User { get; set; } = null!; 
        public int PropertyId { get; set; } 
        public Property Property { get; set; } = null!; 
        public DateTime SaveAt { get; set; } = DateTime.UtcNow;
    }
}
