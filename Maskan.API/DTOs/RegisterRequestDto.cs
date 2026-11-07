using System.ComponentModel.DataAnnotations; 
namespace Maskan.API.DTOs.Auth
{
    public class RegisterRequestDto
    {
        [Required(ErrorMessage = "الاسم بالكامل مطلوب")]
        [StringLength (100 , MinimumLength = 3 , ErrorMessage = "الاسم بالكامل يجب ان يكون بين 3 و 100 حرف")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
        [EmailAddress(ErrorMessage = "صيغه البريد الاكتروني غير صحيحه")]
        public string Email { get; set; } = string.Empty;
        [Required(ErrorMessage = "كلمه المرور مطلوبه")]
        [MinLength(6, ErrorMessage = "كلمه المرور يجب ان الا تقل عن 6 احرف")]
        public string Password { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
    }
}
