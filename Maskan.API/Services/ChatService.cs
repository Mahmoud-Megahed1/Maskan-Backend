using Microsoft.EntityFrameworkCore;
using Maskan.API.Data;
using Maskan.API.DTOs.Chats;
using Maskan.API.Entities;

namespace Maskan.API.Services
{
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext _context;

        public ChatService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<ChatSummaryDto>> GetChatsAsync(string userId)
        {
            return await _context.Conversations
                .AsNoTracking()
                .Where(c => c.BuyerId == userId || c.OwnerId == userId)
                .OrderByDescending(c => c.UpdatedAt)
                .Take(200)
                .Select(c => new ChatSummaryDto
                {
                    Id = c.ConversationId.ToString(),
                    Peer = new ChatPeerDto
                    {
                        Id = c.BuyerId == userId ? c.OwnerId : c.BuyerId,
                        Name = c.BuyerId == userId ? c.Owner.FullName : c.Buyer.FullName,
                        Avatar = c.BuyerId == userId ? c.Owner.AvatarFileName : c.Buyer.AvatarFileName,
                        Subtitle = c.Property != null ? c.Property.Title : (c.BuyerId == userId ? "Agent" : "Buyer")
                    },
                    LastMessage = c.Messages
                        .OrderByDescending(m => m.SentAt)
                        .Select(m => m.Content)
                        .FirstOrDefault() ?? string.Empty,
                    UpdatedAt = c.UpdatedAt,
                    Unread = c.Messages.Count(m => m.ReceiverId == userId && !m.IsRead),
                    PropertyId = c.PropertyId.HasValue ? c.PropertyId.Value.ToString() : null
                })
                .ToListAsync();
        }

        public async Task<ChatSummaryDto?> StartChatAsync(int propertyId, string userId)
        {
            var property = await _context.Properties
                .AsNoTracking()
                .Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.PropertyId == propertyId && p.IsActive);

            if (property == null) return null;

            if (property.OwnerId == userId)
                throw new ArgumentException("You cannot start a chat on your own listing.");

            var existingSummary = await ProjectChatSummaryAsync(propertyId, userId, property.OwnerId);
            if (existingSummary != null) return existingSummary;

            var created = new Conversation
            {
                BuyerId = userId,
                OwnerId = property.OwnerId,
                PropertyId = propertyId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _context.Conversations.Add(created);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                _context.Entry(created).State = EntityState.Detached;
                var concurrent = await ProjectChatSummaryAsync(propertyId, userId, property.OwnerId);
                if (concurrent != null) return concurrent;
                throw;
            }

            return new ChatSummaryDto
            {
                Id = created.ConversationId.ToString(),
                Peer = new ChatPeerDto
                {
                    Id = property.OwnerId,
                    Name = property.Owner.FullName,
                    Avatar = property.Owner.AvatarFileName,
                    Subtitle = property.Title
                },
                LastMessage = string.Empty,
                UpdatedAt = created.UpdatedAt,
                Unread = 0,
                PropertyId = propertyId.ToString()
            };
        }

        private async Task<ChatSummaryDto?> ProjectChatSummaryAsync(int propertyId, string buyerId, string ownerId)
        {
            return await _context.Conversations
                .AsNoTracking()
                .Where(c => c.BuyerId == buyerId && c.OwnerId == ownerId && c.PropertyId == propertyId)
                .Select(c => new ChatSummaryDto
                {
                    Id = c.ConversationId.ToString(),
                    Peer = new ChatPeerDto
                    {
                        Id = c.OwnerId,
                        Name = c.Owner.FullName,
                        Avatar = c.Owner.AvatarFileName,
                        Subtitle = c.Property != null ? c.Property.Title : "Agent"
                    },
                    LastMessage = c.Messages
                        .OrderByDescending(m => m.SentAt)
                        .Select(m => m.Content)
                        .FirstOrDefault() ?? string.Empty,
                    UpdatedAt = c.UpdatedAt,
                    Unread = c.Messages.Count(m => m.ReceiverId == buyerId && !m.IsRead),
                    PropertyId = c.PropertyId.HasValue ? c.PropertyId.Value.ToString() : null
                })
                .FirstOrDefaultAsync();
        }

        public async Task<IReadOnlyList<MessageDto>> GetMessagesAsync(int chatId, string userId)
        {
            var conversation = await _context.Conversations
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.ConversationId == chatId);

            if (conversation == null)
                throw new KeyNotFoundException("Chat not found.");

            if (conversation.BuyerId != userId && conversation.OwnerId != userId)
                throw new UnauthorizedAccessException("You do not have access to this conversation.");

            await _context.Messages
                .Where(m => m.ConversationId == chatId && m.ReceiverId == userId && !m.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true));

            var latest = await _context.Messages
                .AsNoTracking()
                .Where(m => m.ConversationId == chatId)
                .OrderByDescending(m => m.SentAt)
                .ThenByDescending(m => m.MessageId)
                .Take(200)
                .Select(m => new MessageDto
                {
                    Id = m.MessageId.ToString(),
                    ChatId = chatId.ToString(),
                    SenderId = m.SenderId,
                    Text = m.Content,
                    CreatedAt = m.SentAt
                })
                .ToListAsync();

            latest.Reverse();
            return latest;
        }

        public async Task<MessageDto> SendMessageAsync(int chatId, string userId, string text)
        {
            var trimmed = text.Trim();
            if (string.IsNullOrEmpty(trimmed))
                throw new ArgumentException("Message text cannot be empty.");

            var conversation = await _context.Conversations
                .Include(c => c.Buyer)
                .Include(c => c.Owner)
                .FirstOrDefaultAsync(c => c.ConversationId == chatId);

            if (conversation == null)
                throw new KeyNotFoundException("Chat not found.");

            if (conversation.BuyerId != userId && conversation.OwnerId != userId)
                throw new UnauthorizedAccessException("You do not have access to this conversation.");

            var receiverId = conversation.BuyerId == userId ? conversation.OwnerId : conversation.BuyerId;
            var senderName = conversation.BuyerId == userId ? conversation.Buyer.FullName : conversation.Owner.FullName;
            var now = DateTime.UtcNow;

            var message = new Message
            {
                ConversationId = chatId,
                SenderId = userId,
                ReceiverId = receiverId,
                PropertyId = conversation.PropertyId,
                Content = trimmed,
                IsRead = false,
                SentAt = now
            };

            conversation.UpdatedAt = now;
            _context.Messages.Add(message);

            var preview = trimmed.Length > 100 ? trimmed[..100] + "..." : trimmed;
            _context.Notifications.Add(new AppNotification
            {
                UserId = receiverId,
                Title = $"New message from {senderName}",
                Body = preview,
                IsRead = false,
                CreatedAt = now
            });

            await _context.SaveChangesAsync();

            return new MessageDto
            {
                Id = message.MessageId.ToString(),
                ChatId = chatId.ToString(),
                SenderId = message.SenderId,
                Text = message.Content,
                CreatedAt = message.SentAt
            };
        }
    }
}
