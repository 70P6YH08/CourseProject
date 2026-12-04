using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs.Read;

namespace ReplicaLibrary.Services.Implementations
{
    public class GroupService(ReplicaDbContext replicaDbContext)
    {
        public async Task<GroupDto> GetGroupAsync(Guid userId, Guid chatId)
        {
            var onlineSince = DateTime.Now.AddMinutes(-1); //мб Utc

            var group = await replicaDbContext.Chats
                .AsNoTracking()
                .Where(c =>c.ChatId == chatId
                    && c.ChatType.Name == "group"   
                    && c.UserChats
                        .Any(uc => uc.UserId == userId
                            && uc.LeftDateTime == null
                            && uc.DeletedDateTime == null
                            && uc.ClearedDateTime == null))
                .Select(c => new GroupDto
                {
                    GroupId = c.GroupChats
                        .Select(g => g.GroupId)
                        .First(),
                    GroupName = c.GroupChats
                        .Select(f => f.Name)
                        .First(),
                    MembersCount = c.UserChats
                        .Count(uc => uc.LeftDateTime == null
                            && uc.DeletedDateTime == null
                            && uc.ClearedDateTime == null),
                    OnlineMembersCount = c.UserChats
                        .Count(uc => uc.LeftDateTime == null
                            && uc.DeletedDateTime == null
                            && uc.ClearedDateTime == null
                            && uc.User.LastActionDateTime != null
                            && uc.User.LastActionDateTime >= onlineSince)
                }).FirstOrDefaultAsync();

            if (group is null)
                throw new InvalidOperationException(nameof(group));

            return group;
        }

        public async Task<GroupDetailsDto?> GetGroupDetailsAsync(Guid userId, Guid chatId)
        {
            var groupDetails = await replicaDbContext.Chats
                .AsNoTracking()
                .Where(c => c.ChatId == chatId
                    && c.ChatType.Name == "group"
                    && c.UserChats
                        .Any(uc => uc.UserId == userId
                            && uc.LeftDateTime == null
                            && uc.DeletedDateTime == null
                            && uc.ClearedDateTime == null))
                .Select(c => new GroupDetailsDto
                {
                    GroupId = c.GroupChats
                        .Select(g => g.GroupId)
                        .First(),
                    Name = c.GroupChats
                        .Select(g => g.Name)
                        .First(),
                    GroupDescription = c.GroupChats
                        .Select(g => g.Description)
                        .FirstOrDefault(),
                    MembersCount = c.UserChats
                        .Count(uc => uc.LeftDateTime == null
                            && uc.DeletedDateTime == null
                            && uc.ClearedDateTime == null),
                }).FirstOrDefaultAsync();

            if (groupDetails is null)
                throw new InvalidOperationException(nameof(groupDetails));

            groupDetails.GroupMembers = await GetListGroupMembersByChatId(userId, chatId);

            return groupDetails;
        }

        private async Task<List<GroupMemberDto>> GetListGroupMembersByChatId(Guid userId, Guid chatId)
        {
            var groupMembers = await replicaDbContext.UserChats
                .AsNoTracking()
                .Where(uc => uc.ChatId == chatId
                    && uc.Chat.ChatType.Name == "group"
                    && uc.LeftDateTime == null
                    && uc.ClearedDateTime == null
                    && uc.DeletedDateTime == null) //НЕ ОЧЕНЬ ПОНЯТНО НАПИСАЛ ПРО ЭТИ ДАТЫ. Left - выход, остальное пока странное какое-то
                .Select(uc => new GroupMemberDto
                {
                    UserId = uc.UserId,
                    RoleId = uc.Role.RoleId,
                    RoleName = uc.Role.Name,
                    Name = uc.User.Name,
                    LastActionDateTime = uc.User.LastActionDateTime,
                }).ToListAsync();

            if (groupMembers is null)
                throw new InvalidOperationException(nameof(groupMembers));

            return groupMembers;
        }
    }
}
