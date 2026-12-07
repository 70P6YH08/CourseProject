using ReplicaLibrary.DTOs.Read;

namespace ReplicaLibrary.Services.Interfaces.DbInterfaces
{
    public interface IInterlocutorService
    {
        Task<InterlocutorDto> GetInterlocutorAsync(Guid userId, Guid chatId);
        Task<InterlocutorDetailsDto> GetInterlocutorDetailsAsync(Guid interlocutorId);
        Task<Guid> CreatePrivateChatAsync(Guid userId, Guid interlocutorId, string messageContent);
    }
}
