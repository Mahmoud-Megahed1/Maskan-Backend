namespace Maskan.API.DTOs.Properties
{
    public class PropertyFilterDto
    {
        private const int MaxPageSize = 50;
        private int _pagesize = 10;
        public string? Query { get; set; }
        public string? ListingType { get; set; }
        public string? PropertyType { get; set; }
        public string? Category { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public int? Bedrooms { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize {
            get => _pagesize; 
            set => _pagesize = value > MaxPageSize ? MaxPageSize : (value < 1 ? 1 : value); }

    }
}
