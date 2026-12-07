using ReplicaLibrary.DTOs.Read;

namespace ReplicaLibrary.Services.Interfaces.DbInterfaces
{
    public interface IConversationService
    {
        Task<List<ConversationDto>?> GetConversationListAsync(Guid userId);
    }
}
