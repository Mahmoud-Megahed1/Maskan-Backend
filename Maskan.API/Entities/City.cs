namespace Maskan.API.Entities
{ 
    public class City
{	
		public int CityId { get; set; }
		public string CityNameAr { get; set; } = string.Empty; 
		public string CityNameEn { get; set; } = string.Empty; 
        public ICollection<District> Districts { get; set; } = new List<District>(); 
    }
}
