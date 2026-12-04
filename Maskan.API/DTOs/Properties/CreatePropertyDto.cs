using System.ComponentModel.DataAnnotations;
using Maskan.API.Common.Attributes;

namespace Maskan.API.DTOs.Properties
{
    public class CreatePropertyDto
    {
        [Required(ErrorMessage = "Title is required.")]
        [StringLength(150, MinimumLength = 5, ErrorMessage = "Title must be between 5 and 150 characters.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Property type is required.")]
        [MaxLength(50, ErrorMessage = "Property type cannot exceed 50 characters.")]
        public string Type { get; set; } = string.Empty;

        [Required(ErrorMessage = "Listing type is required.")]
        [AllowedValues("sale", "rent", ErrorMessage = "Listing type must be sale or rent.")]
        public string ListingType { get; set; } = string.Empty;

        [AllowedValues("residential", "new_projects", "commercial", ErrorMessage = "Invalid category.")]
        public string Category { get; set; } = "residential";

        [Required(ErrorMessage = "Price is required.")]
        [Range(1000, 1000000000, ErrorMessage = "Price must be between 1,000 and 1,000,000,000.")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Area is required.")]
        [Range(1, 10000, ErrorMessage = "Area must be between 1 and 10,000 sqm.")]
        public decimal Area { get; set; }

        [Range(0, 50, ErrorMessage = "Invalid bedrooms count.")]
        public int Beds { get; set; }

        [Range(0, 20, ErrorMessage = "Invalid bathrooms count.")]
        public int Baths { get; set; }

        [Required(ErrorMessage = "Description is required.")]
        [StringLength(3000, MinimumLength = 10, ErrorMessage = "Description must be between 10 and 3,000 characters.")]
        public string Description { get; set; } = string.Empty;

        [MaxLength(250, ErrorMessage = "Location cannot exceed 250 characters.")]
        public string Location { get; set; } = string.Empty;

        [Range(-90, 90, ErrorMessage = "Invalid latitude.")]
        public double Latitude { get; set; }

        [Range(-180, 180, ErrorMessage = "Invalid longitude.")]
        public double Longitude { get; set; }

        public int? DistrictId { get; set; }

        [MaxLength(2000, ErrorMessage = "Amenities exceeds maximum length.")]
        public string? Amenities { get; set; }

        [MaxLength(10, ErrorMessage = "You can upload at most 10 images per request.")]
        [AllowedExtensions([".jpg", ".jpeg", ".png", ".webp"], maxFileSizeInMb: 10)]
        public List<IFormFile> Images { get; set; } = new List<IFormFile>();
    }
}
