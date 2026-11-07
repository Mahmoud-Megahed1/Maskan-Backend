using System.ComponentModel.DataAnnotations; 
namespace Maskan.API.DTOs.Auth
{
    public class LoginRequestDto
    {
        [Required(ErrorMessage = "البريد الاكتروني مطلوب")]
        [EmailAddress(ErrorMessage = "صيغه البريد الاكتروني غير صحيحه")]
        public string Email { get; set; } = string.Empty;
        [Required (ErrorMessage ="كلمه المرور مطلوبه ")]
        public string Password { get; set; } = string.Empty;
    }
}
