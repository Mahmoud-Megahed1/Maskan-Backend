using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Maskan.API.Data;
using Maskan.API.DTOs.SavedSearches;
using Maskan.API.Entities;

namespace Maskan.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/saved-searches")]
    [Produces("application/json")]
    public class SavedSearchesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public SavedSearchesController(ApplicationDbContext context) => _context = context;

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IReadOnlyList<SavedSearchDto>>> GetSavedSearches()
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });

            var rows = await _context.SavedSearches
                .AsNoTracking()
                .Where(s => s.UserId == CurrentUserId)
                .OrderByDescending(s => s.CreatedAt)
                .Take(100)
                .ToListAsync();

            var result = rows.Select(s => new SavedSearchDto
            {
                Id = s.SavedSearchId.ToString(),
                Label = s.Label,
                Filters = DeserializeFilters(s.FiltersJson)
            }).ToList();

            return Ok(result);
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<SavedSearchDto>> CreateSavedSearch([FromBody] CreateSavedSearchDto dto)
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });

            var filtersJson = JsonSerializer.Serialize(dto.Filters);
            if (filtersJson.Length > 2000)
            {
                return BadRequest(new { message = "Saved search filters are too large." });
            }

            var entity = new SavedSearch
            {
                UserId = CurrentUserId,
                Label = dto.Label.Trim(),
                FiltersJson = filtersJson,
                CreatedAt = DateTime.UtcNow
            };

            _context.SavedSearches.Add(entity);
            await _context.SaveChangesAsync();

            var created = new SavedSearchDto
            {
                Id = entity.SavedSearchId.ToString(),
                Label = entity.Label,
                Filters = dto.Filters
            };

            return CreatedAtAction(nameof(GetSavedSearches), created);
        }

        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> DeleteSavedSearch(int id)
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });

            var deleted = await _context.SavedSearches
                .Where(s => s.SavedSearchId == id && s.UserId == CurrentUserId)
                .ExecuteDeleteAsync();

            return deleted > 0 ? NoContent() : NotFound(new { message = "Saved search not found." });
        }

        private static SearchFiltersDto DeserializeFilters(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<SearchFiltersDto>(json) ?? new SearchFiltersDto();
            }
            catch (JsonException)
            {
                return new SearchFiltersDto();
            }
        }
    }
}
