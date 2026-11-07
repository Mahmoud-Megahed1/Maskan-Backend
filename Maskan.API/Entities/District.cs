namespace Maskan.API.Entities
{
	public class District
	{
		public int DistrictId { get; set; }
		public string DistrictNameAr { get; set; } = string.Empty;
		public string DistrictNameEn { get; set; } = string.Empty;
		public City City { get; set; } = null!;
		public ICollection<Property> Properties { get; set; } = new List<Property>();
	}
}
