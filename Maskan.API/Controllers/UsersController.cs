using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Maskan.API.DTOs.Auth;
using Maskan.API.DTOs.Users;
using Maskan.API.Entities;
using Maskan.API.Services;

namespace Maskan.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class UsersController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IFileService _fileService;

        public UsersController(UserManager<ApplicationUser> userManager, IFileService fileService)
        {
            _userManager = userManager;
            _fileService = fileService;
        }

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        [HttpPut("me")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserDto>> UpdateProfile([FromForm] UpdateProfileDto dto)
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });

            var user = await _userManager.FindByIdAsync(CurrentUserId);
            if (user == null) return NotFound(new { message = "User not found." });

            var trimmedName = dto.Name.Trim();
            if (trimmedName.Length < 3) return BadRequest(new { message = "Name must be at least 3 characters." });

            user.FullName = trimmedName;
            if (dto.Phone != null) user.PhoneNumber = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();

            var oldAvatar = user.AvatarFileName;
            string? newAvatar = null;
            if (dto.Avatar != null)
            {
                try
                {
                    newAvatar = await _fileService.SaveImageAsync(dto.Avatar, "avatars");
                    user.AvatarFileName = newAvatar;
                }
                catch (ArgumentException ex)
                {
                    return BadRequest(new { message = ex.Message });
                }
            }

            IdentityResult result;
            try
            {
                result = await _userManager.UpdateAsync(user);
            }
            catch
            {
                if (newAvatar != null) _fileService.DeleteFile(newAvatar);
                throw;
            }

            if (!result.Succeeded)
            {
                if (newAvatar != null) _fileService.DeleteFile(newAvatar);
                return BadRequest(new { message = result.Errors.FirstOrDefault()?.Description ?? "Could not update profile." });
            }

            if (newAvatar != null && oldAvatar != null)
            {
                _fileService.DeleteFile(oldAvatar);
            }

            var roles = await _userManager.GetRolesAsync(user);
            return Ok(new UserDto
            {
                Id = user.Id,
                Name = user.FullName,
                Email = user.Email ?? string.Empty,
                Phone = user.PhoneNumber,
                Avatar = user.AvatarFileName,
                Role = roles.FirstOrDefault() ?? user.Role
            });
        }
    }
}
