namespace Maskan.API.Entities
{
    public class Property
    {
        public int PropertyId { get; set; }
        // general details about advertisement 
        public string Title { get; set; } = string.Empty;    
        public string Description { get; set; } = string.Empty;
        // advertisement details 
        public string PropertyType { get; set; } = string.Empty;  //Apartment, Villa, Duplex, chalet , Studio 
        public string ListingType { get; set; } = "sale"; // sale , rent 
        public string Category { get; set; } = "residential"; // residential , commercial 
        // details about the property 
        public decimal Price { get; set; } 
        public decimal Area { get; set; } 
        public int Bedrooms { get; set; } 
        public int Bathrooms { get; set; }
        public string Finishing { get; set; } = "Lux";  // core , semi , Lux , Ultra Lux 

        // advertisement details 
        public bool IsActive { get; set; } = true; 
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow; 

        // AI Properties 
        public decimal EstimatedFairPrice { get; set; } 
        public string? DealRating { get; set; }  // good , fair , bad 

        // geographical details 
        public double Latitude { get; set; } 
        public double Longitude { get; set; } 

        public int DistrictId { get; set; } 
        public District District { get; set; } = null!; 
        
        // broker or owner 
        public string OwnerId { get; set; } = string.Empty;
        public ApplicationUser Owner { get; set; } = null!;

        public ICollection<PropertyImage> PropertyImages { get; set; } = new List<PropertyImage>();
        public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
        public ICollection<PropertyAmenity> PropertyAmenities { get; set; } = new List<PropertyAmenity>();
        public ICollection<Inquery> Inqueries { get; set; } = new List<Inquery>(); 



    }
}