using ReplicaLibrary.DTOs.Create;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.DTOs.Update;

namespace ReplicaLibrary.Services.Interfaces.DbInterfaces
{
    public interface IMessageService
    {
        Task<List<PrivateMessageDto>> GetPrivateMessagesByChatIdAsync(Guid userId, Guid chatId, int limit = 100, string filter = "");
        Task<List<GroupMessageDto>> GetGroupMessagesByChatIdAsync(Guid userId, Guid chatId, int limit = 100, string filter = "");
        Task MarkReadAsync(Guid userId, Guid chatId);
        Task DeleteMessageForEveryoneByIdAsync(Guid userId, Guid chatId, Guid messageId);
        Task DeleteMessageForMyselfByIdAsync(Guid userId, Guid chatId, Guid messageId);
        Task UpdateMessageAsync(Guid senderId, UpdateMessageDto updateMessageDto);
        Task CreateMessageAsync(Guid senderId, CreateMessageDto createMessageDto);
        Task<List<Guid>> SearchMessagesAsync(Guid userId, Guid chatId, string searchText);
    }
}
