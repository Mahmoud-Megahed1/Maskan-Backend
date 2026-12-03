namespace Maskan.API.DTOs.Properties
{
    public class PropertyPageDto
    {
        public List<PropertyDto> Items { get; set; } = new List<PropertyDto>();
        public int Total { get; set; }
    }
}
