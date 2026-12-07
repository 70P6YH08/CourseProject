using ReplicaLibrary.DTOs.Read;

namespace ReplicaLibrary.Services.Interfaces.DbInterfaces
{
    public interface IChatService
    {
        Task<PrivateChatDetailsDto> GetPrivateChatDetailsAsync(Guid chatId, Guid userId);
        Task<GroupChatDetailsDto> GetGroupChatDetailsAsync(Guid chatId, Guid userId);
        Task ClearChatAsync(Guid chatId, Guid userId);
        Task DeleteChatForMyselfByIdAsync(Guid chatId, Guid userId);
    }
}
