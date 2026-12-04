using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskan.API.Data;
using Maskan.API.DTOs.Auth;
using Maskan.API.Entities;
using Maskan.API.Services;

namespace Maskan.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ITokenService _tokenService;
        private readonly ApplicationDbContext _context;

        public AuthController(UserManager<ApplicationUser> userManager, ITokenService tokenService, ApplicationDbContext context)
        {
            _userManager = userManager;
            _tokenService = tokenService;
            _context = context;
        }

        [EnableRateLimiting("auth")]
        [HttpPost("register")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
        {
            var existingUser = await _userManager.FindByEmailAsync(request.Email);
            if (existingUser != null)
            {
                return BadRequest(new { message = "Email is already registered." });
            }

            var user = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                FullName = request.Name.Trim(),
                PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
                Role = "Buyer",
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, request.Password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                return BadRequest(new { message = errors });
            }

            var roleResult = await _userManager.AddToRoleAsync(user, "Buyer");
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                var roleErrors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                return BadRequest(new { message = roleErrors });
            }

            _context.Notifications.Add(new AppNotification
            {
                UserId = user.Id,
                Title = "Welcome to Maskan",
                Body = "Start exploring verified properties, saving favorites, and checking AI fair prices.",
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            return Ok(await BuildAuthResponseAsync(user));
        }

        [EnableRateLimiting("auth")]
        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status423Locked)]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user != null && await _userManager.IsLockedOutAsync(user))
            {
                return StatusCode(StatusCodes.Status423Locked, new { message = "Account is temporarily locked due to multiple failed login attempts. Try again later." });
            }

            if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
            {
                if (user != null)
                {
                    await _userManager.AccessFailedAsync(user);
                }
                return Unauthorized(new { message = "Invalid email or password." });
            }

            await _userManager.ResetAccessFailedCountAsync(user);
            return Ok(await BuildAuthResponseAsync(user));
        }

        [Authorize]
        [HttpGet("me")]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetCurrentUser()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { message = "Invalid or expired token." });
            }
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }
            return Ok(await MapToUserDtoAsync(user));
        }

        private async Task<AuthResponseDto> BuildAuthResponseAsync(ApplicationUser user) => new()
        {
            Token = await _tokenService.CreateTokenAsync(user),
            User = await MapToUserDtoAsync(user)
        };

        private async Task<UserDto> MapToUserDtoAsync(ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            return new UserDto
            {
                Id = user.Id,
                Name = user.FullName,
                Email = user.Email ?? string.Empty,
                Phone = user.PhoneNumber,
                Role = roles.FirstOrDefault() ?? user.Role,
                Avatar = user.AvatarFileName
            };
        }
    }
}
