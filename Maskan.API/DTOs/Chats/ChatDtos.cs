using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Maskan.API.DTOs.Chats
{
    public class StartChatDto
    {
        public JsonElement PropertyId { get; set; }
    }

    public class SendMessageDto
    {
        [Required(ErrorMessage = "Message text is required.")]
        [StringLength(2000, MinimumLength = 1, ErrorMessage = "Message must be between 1 and 2000 characters.")]
        public string Text { get; set; } = string.Empty;
    }

    public class ChatPeerDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Avatar { get; set; }
        public string? Subtitle { get; set; }
    }

    public class ChatSummaryDto
    {
        public string Id { get; set; } = string.Empty;
        public ChatPeerDto Peer { get; set; } = new ChatPeerDto();
        public string LastMessage { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
        public int Unread { get; set; }
        public string? PropertyId { get; set; }
    }

    public class MessageDto
    {
        public string Id { get; set; } = string.Empty;
        public string ChatId { get; set; } = string.Empty;
        public string SenderId { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
