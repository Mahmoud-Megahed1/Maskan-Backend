using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Maskan.API.DTOs.Chats;
using Maskan.API.Services;

namespace Maskan.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class ChatsController : ControllerBase
    {
        private readonly IChatService _chatService;

        public ChatsController(IChatService chatService) => _chatService = chatService;

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IReadOnlyList<ChatSummaryDto>>> GetChats()
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });
            return Ok(await _chatService.GetChatsAsync(CurrentUserId));
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ChatSummaryDto>> StartChat([FromBody] StartChatDto dto)
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });

            if (!TryParsePropertyId(dto.PropertyId, out var propertyId))
                return BadRequest(new { message = "Invalid propertyId." });

            try
            {
                var chat = await _chatService.StartChatAsync(propertyId, CurrentUserId);
                return chat == null ? NotFound(new { message = "Property not found." }) : Ok(chat);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("{chatId:int}/messages")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IReadOnlyList<MessageDto>>> GetMessages(int chatId)
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });

            try
            {
                return Ok(await _chatService.GetMessagesAsync(chatId, CurrentUserId));
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { message = "Chat not found." });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        [HttpPost("{chatId:int}/messages")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<MessageDto>> SendMessage(int chatId, [FromBody] SendMessageDto dto)
        {
            if (string.IsNullOrEmpty(CurrentUserId)) return Unauthorized(new { message = "Invalid or expired token." });

            try
            {
                var msg = await _chatService.SendMessageAsync(chatId, CurrentUserId, dto.Text);
                return CreatedAtAction(nameof(GetMessages), new { chatId }, msg);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { message = "Chat not found." });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        private static bool TryParsePropertyId(JsonElement element, out int id)
        {
            id = 0;
            if (element.ValueKind == JsonValueKind.Number) return element.TryGetInt32(out id) && id > 0;
            if (element.ValueKind == JsonValueKind.String) return int.TryParse(element.GetString(), out id) && id > 0;
            return false;
        }
    }
}
