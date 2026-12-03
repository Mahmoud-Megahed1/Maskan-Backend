using System.Security.Claims;
using Microsoft.AspNetCore.Authorization; 
using Microsoft.AspNetCore.Mvc;
using Maskan.API.DTOs.Properties;
using Maskan.API.Services; 
namespace Maskan.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class PropertiesController : ControllerBase
    {
        private readonly IPropertyService _propertyService;
        public PropertiesController(IPropertyService propertyService) => _propertyService = propertyService;
        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        [HttpGet("featured")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<PropertyDto>>> GetFeatured() => Ok(await _propertyService.GetFeaturedAsync(CurrentUserId));

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<PropertyPageDto>> GetProperties([FromQuery] PropertyFilterDto filter) => Ok(await _propertyService.GetFilteredAsync(filter, CurrentUserId));

        [HttpGet("{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PropertyDto>>  GetProperty(int id)
        {
            var property = await _propertyService.GetByIdAsync(id, CurrentUserId);
            return property == null ? NotFound(new { message = "Property not found."}) : Ok(property);
            }
        [Authorize]
        [HttpGet("mine")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IReadOnlyList<PropertyDto>>> GetMyProperties()
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });
            return Ok(await _propertyService.GetMyPropertiesAsync(CurrentUserId));
        }
        [Authorize]
        [HttpPost]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<PropertyDto>> CreateProperty([FromForm] CreatePropertyDto dto)
        {
           if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });
           try
            {
                var created = await _propertyService.CreateAsync(dto, CurrentUserId);
                return CreatedAtAction(nameof(GetProperty), new { id = int.Parse(created.Id) }, created);

            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpPut("{id:int}")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<PropertyDto>> UpdateProperty(int id, [FromForm] UpdatePropertyDto dto)
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });
            try
            {
                var updated = await _propertyService.UpdateAsync(id, dto, CurrentUserId);
                return updated == null ? NotFound(new { message = "Property not found." }) : Ok(updated);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [Authorize]
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> DeleteProperty(int id)
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });
            try
            {
                var deleted = await _propertyService.DeleteAsync(id, CurrentUserId);
                return deleted ? NoContent() : NotFound(new { message = "Property not found." });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }


    }
}
