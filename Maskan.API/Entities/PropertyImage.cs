namespace Maskan.API.Entities
{
    public class PropertyImage
    {
        public int PropertyImageId { get; set; }
        public string FileName { get; set; } = string.Empty;    
        public bool  IsPrimary { get; set; } = false; 
        public int propertyId { get; set; }  
        public Property Property { get; set; } = null!;

    }
}