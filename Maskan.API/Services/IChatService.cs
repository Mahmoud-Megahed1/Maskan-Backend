using Maskan.API.DTOs.Chats;

namespace Maskan.API.Services
{
    public interface IChatService
    {
        Task<IReadOnlyList<ChatSummaryDto>> GetChatsAsync(string userId);
        Task<ChatSummaryDto?> StartChatAsync(int propertyId, string userId);
        Task<IReadOnlyList<MessageDto>> GetMessagesAsync(int chatId, string userId);
        Task<MessageDto> SendMessageAsync(int chatId, string userId, string text);
    }
}
