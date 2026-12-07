using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.DTOs.Update;

namespace ReplicaLibrary.Services.Interfaces.DbInterfaces
{
    public interface IGroupService
    {
        Task AddUserToGroupByIdAsync(Guid userId, Guid chatId, Guid ownerId);
        Task<GroupDto> GetGroupAsync(Guid userId, Guid chatId);
        Task<GroupDetailsDto> GetGroupDetailsAsync(Guid userId, Guid chatId);
        Task UpdateGroupChatAsync(UpdateGroupDto updateGroupChat);
        Task DeleteGroupForEveryoneByIdAsync(Guid ownerId, Guid chatId);
        Task DeleteUserByIdAsync(Guid ownerId, Guid chatId, Guid memberId);
        Task LeaveGroupAsync(Guid memberId, Guid chatId);
        Task<Guid> CreateGroupAsync(Guid ownerId, string groupName, string? description);
    }
}
