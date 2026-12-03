using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Maskan.API.DTOs.Properties;
using Maskan.API.Services;

namespace Maskan.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class FavoritesController : ControllerBase
    {
        private readonly IPropertyService _propertyService;

        public FavoritesController(IPropertyService propertyService) => _propertyService = propertyService;

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IReadOnlyList<PropertyDto>>> GetFavorites()
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });
            return Ok(await _propertyService.GetFavoritesAsync(CurrentUserId));
        }

        [HttpPut("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> AddFavorite(int id)
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });
            var added = await _propertyService.AddFavoriteAsync(id, CurrentUserId);
            return added ? NoContent() : NotFound(new { message = "Property not found." });
        }

        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult> RemoveFavorite(int id)
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });
            await _propertyService.RemoveFavoriteAsync(id, CurrentUserId);
            return NoContent();
        }
    }
}
