using System.ComponentModel.DataAnnotations;

namespace Maskan.API.DTOs.Properties
{
    public class PropertyFilterDto
    {
        private const int MaxPageSize = 50;
        private const int MaxPage = 10000;
        private int _page = 1;
        private int _pageSize = 10;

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

        [Range(1, MaxPage)]
        public int Page
        {
            get => _page;
            set => _page = Math.Clamp(value, 1, MaxPage);
        }

        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = Math.Clamp(value, 1, MaxPageSize);
        }
    }
}
