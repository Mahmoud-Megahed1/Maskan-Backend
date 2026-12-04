using System.ComponentModel.DataAnnotations;
using Maskan.API.Common.Attributes;

namespace Maskan.API.DTOs.Users
{
    public class UpdateProfileDto
    {
        [Required(ErrorMessage = "Name is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Name must be between 3 and 100 characters.")]
        public string Name { get; set; } = string.Empty;

        [DisplayFormat(ConvertEmptyStringToNull = false)]
        [MaxLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
        public string? Phone { get; set; }

        [AllowedExtensions([".jpg", ".jpeg", ".png", ".webp"], maxFileSizeInMb: 5)]
        public IFormFile? Avatar { get; set; }
    }
}
