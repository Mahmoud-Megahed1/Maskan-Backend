using System.ComponentModel.DataAnnotations;

namespace Maskan.API.Entities;

public class AppNotification
{
    public int NotificationId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;
    [MaxLength(500)]
    public string Body { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
