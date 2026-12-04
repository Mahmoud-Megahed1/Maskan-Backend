using System.ComponentModel.DataAnnotations;

namespace Maskan.API.DTOs.SavedSearches
{
    public class SearchFiltersDto
    {
        [MaxLength(200)]
        public string? Query { get; set; }

        [MaxLength(20)]
        public string? ListingType { get; set; }

        [MaxLength(50)]
        public string? PropertyType { get; set; }

        [MaxLength(50)]
        public string? Category { get; set; }

        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public int? Bedrooms { get; set; }
    }

    public class CreateSavedSearchDto
    {
        [Required(ErrorMessage = "Label is required.")]
        [StringLength(200, MinimumLength = 1)]
        public string Label { get; set; } = string.Empty;

        [Required]
        public SearchFiltersDto Filters { get; set; } = new SearchFiltersDto();
    }

    public class SavedSearchDto
    {
        public string Id { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public SearchFiltersDto Filters { get; set; } = new SearchFiltersDto();
    }
}
