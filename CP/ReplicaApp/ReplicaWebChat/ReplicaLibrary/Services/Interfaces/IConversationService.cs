using ReplicaLibrary.DTOs.Read;

namespace ReplicaLibrary.Services.Interfaces
{
    public interface IConversationService
    {
        Task<List<ConversationDto>?> GetConversationListAsync(Guid userId);
    }
}
