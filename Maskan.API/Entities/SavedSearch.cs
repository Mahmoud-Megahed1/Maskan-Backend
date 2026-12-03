using System.ComponentModel.DataAnnotations;

namespace Maskan.API.Entities;

public class SavedSearch
{
    public int SavedSearchId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    [MaxLength(200)]
    public string Label { get; set; } = string.Empty;
    [MaxLength(2000)]
    public string FiltersJson { get; set; } = "{}";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
