namespace Maskan.API.DTOs.Properties
{
    public class PropertyDto
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string ListingType { get; set; } = string.Empty;
        public string? Category { get; set; }
        public string Location { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Beds { get; set; }
        public int Baths { get; set; }
        public decimal Area { get; set; }
        public string Description { get; set; } = string.Empty;
        public List<string> Amenities { get; set; } = new List<string>();
        public List<string> Images { get; set; } = new List<string>();
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public AgentDto Agent { get; set; } = null!;
        public bool IsSaved { get; set; }
        public decimal? EstimatedFairPrice { get; set; }
        public string? DealRating { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
