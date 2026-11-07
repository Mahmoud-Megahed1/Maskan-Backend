

using Microsoft.Identity.Client;

namespace Maskan.API.Entities
{
    public class Amenity
    {
        public int AmenityId { get; set; } 

        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string IconKey { get; set; } = string.Empty; 
        public ICollection<PropertyAmenity> PropertyAmenities { get; set; } = new List<PropertyAmenity>();

    }
}