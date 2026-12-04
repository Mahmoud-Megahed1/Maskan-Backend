using System.ComponentModel.DataAnnotations;

namespace Maskan.API.DTOs.Valuation
{
    public class ValuationRequestDto
    {
        [Required]
        [MaxLength(100)]
        public string City { get; set; } = "Cairo";

        [Required]
        [MaxLength(100)]
        public string District { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string PropertyType { get; set; } = "Apartment";

        [Required]
        [AllowedValues("sale", "rent", ErrorMessage = "Listing type must be sale or rent.")]
        public string ListingType { get; set; } = "sale";

        [Range(11, 5000, ErrorMessage = "Area must be between 11 and 5000 sqm.")]
        public double Area { get; set; }

        [Range(0, 30)]
        public int Bedrooms { get; set; }

        [Range(0, 30)]
        public int Bathrooms { get; set; }

        [MaxLength(50)]
        public string Finishing { get; set; } = "Lux";

        [Range(1, 1000000000)]
        public double AskingPrice { get; set; }

        [MaxLength(25, ErrorMessage = "Too many amenities provided.")]
        public List<string> Amenities { get; set; } = new List<string>();
    }

    public class ValuationResultDto
    {
        public decimal EstimatedFairPrice { get; set; }
        public string DealRating { get; set; } = "fair";
        public decimal PricePerSqm { get; set; }
        public double ConfidenceScore { get; set; }
    }
}
