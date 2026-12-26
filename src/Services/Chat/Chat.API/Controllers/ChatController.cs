using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Chat.API.Services;
using Chat.API.Models;

namespace Chat.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatService;

        public ChatController(IChatService chatService)
        {
            _chatService = chatService;
        }

        // Unificirana metoda za preuzimanje ID-ja korisnika iz JWT tokena
        private string? GetCurrentUserId()
        {
            return User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value
                ?? User.FindFirst("id")?.Value
                ?? User.FindFirst("userId")?.Value
                ?? User.FindFirst(ClaimTypes.Name)?.Value;
        }

        // Pomoćna metoda za čitanje uloge iz JWT tokena
        private string GetCurrentUserRole()
        {
            return User.FindFirst(ClaimTypes.Role)?.Value
                ?? User.FindFirst("role")?.Value
                ?? "Candidate";
        }

        // Pomoćna metoda za čitanje imena trenutnog korisnika iz JWT tokena
        private string GetCurrentUserName()
        {
            return User.FindFirst("name")?.Value
                ?? User.FindFirst("unique_name")?.Value
                ?? User.FindFirst(ClaimTypes.Name)?.Value
                ?? GetCurrentUserId()
                ?? "Nepoznat";
        }

        // 1. Sidebar - lista svih konverzacija
        [HttpGet("conversations")]
        public async Task<IActionResult> GetConversations()
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized("Nije moguće pročitati korisnički ID iz tokena.");

            var conversations = await _chatService.GetUserConversationsAsync(userId);
            return Ok(conversations);
        }

        // 2. Poruke - podržava i novu rutu (/api/chat/messages) i staru (/api/messages)
        [HttpGet("messages")]
        [HttpGet("/api/messages")]
        public async Task<IActionResult> GetMessages([FromQuery] string? otherUserId, [FromQuery] string? user1, [FromQuery] string? user2)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            // Ako Angular šalje ?user1=lazar&user2=predrag
            var targetUserId = otherUserId;
            if (string.IsNullOrEmpty(targetUserId))
            {
                targetUserId = (user1 == userId) ? user2 : user1;
            }

            if (string.IsNullOrEmpty(targetUserId))
                return BadRequest("ID sagovornika je obavezan.");

            var messages = await _chatService.GetMessagesAsync(userId, targetUserId);
            return Ok(messages);
        }

        [HttpGet("messages/chat/{chatId}")]
        public async Task<ActionResult<List<Message>>> GetMessagesByChatId(string chatId)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var userRole = GetCurrentUserRole();

            try
            {
                var messages = await _chatService.GetMessagesByChatIdAsync(chatId, userId, userRole);
                return Ok(messages);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        [HttpPost("messages")]
        [HttpPost("/api/messages")]
        public async Task<IActionResult> SendMessage([FromBody] SendMessageRequest request)
        {
            var senderId = GetCurrentUserId();
            if (string.IsNullOrEmpty(senderId))
                return Unauthorized();

            if (string.IsNullOrWhiteSpace(request.Text))
                return BadRequest("Poruka ne može biti prazna.");

            var senderRole = GetCurrentUserRole();
            var senderName = GetCurrentUserName();

            try
            {
                var message = await _chatService.SendMessageAsync(
                    senderId,
                    senderName,
                    senderRole,
                    request.ReciverId,
                    request.ReceiverName,
                    request.Text
                );

                return Ok(message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        [HttpPost("mark-as-read/{otherUserId}")]
        public async Task<IActionResult> MarkAsRead(string otherUserId)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var userRole = GetCurrentUserRole();

            try
            {
                await _chatService.MarkAsReadAsync(userId, userRole, otherUserId);
                return Ok();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        // 6. Provera trenutno ulogovanog korisnika
        [HttpGet("me")]
        public IActionResult Me()
        {
            return Ok(new
            {
                UserId = GetCurrentUserId(),
                Email = User.FindFirstValue(ClaimTypes.Email),
                Name = User.FindFirstValue(ClaimTypes.Name),
                Roles = User.FindAll(ClaimTypes.Role).Select(x => x.Value)
            });
        }
    }
}