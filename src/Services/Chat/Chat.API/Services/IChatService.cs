using Chat.API.Models;

namespace Chat.API.Services
{
    public interface IChatService
    {
        Task<List<ConversationDto>> GetUserConversationsAsync(string userId);
        Task<List<Message>> GetMessagesAsync(string userId, string targetUserId);
        Task<List<Message>> GetMessagesByChatIdAsync(string chatId, string currentUserId, string? currentUserRole = null);
        Task<Message> SendMessageAsync(string senderId, string senderName, string senderRole, string receiverId, string receiverName, string text);
        Task MarkAsReadAsync(string userId, string userRole, string otherUserId);
        Task<Models.Chat> GetOrCreateChatAsync(string currentUserId, string currentUserName, string currentUserRole, string targetUserId, string targetUserName);
    }
}