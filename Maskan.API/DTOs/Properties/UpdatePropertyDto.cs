using System.ComponentModel.DataAnnotations;

namespace Maskan.API.DTOs.Properties
{
    public class UpdatePropertyDto : CreatePropertyDto
    {
        [MaxLength(4000, ErrorMessage = "KeepImages exceeds maximum length.")]
        public string? KeepImages { get; set; }
    }
}
