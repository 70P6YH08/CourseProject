using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.DTOs.Update;
using ReplicaLibrary.Models;
using ReplicaLibrary.Services.Interfaces.DbInterfaces;
using ReplicaLibrary.Services.Interfaces.HelperInterfaces;

namespace ReplicaLibrary.Services.Implementations.DbServices
{
    public class GroupService(
        ReplicaDbContext replicaDbContext,
        ILogService logService
        ) : IGroupService
    {
        public async Task AddUserToGroupByIdAsync(Guid userId, Guid chatId, Guid ownerId)
        {
            if (userId == ownerId)
                throw new InvalidOperationException("Нельзя добавлять самого себя");

            var isExistsUser = await replicaDbContext.Users
                .AsNoTracking()
                .AnyAsync(u => u.UserId == userId
                    && u.DeletedDateTime == null);

            if (!isExistsUser)
                throw new InvalidOperationException("Пользователь не найден");

            var isExistsGroup = await replicaDbContext.Chats
                .AsNoTracking()
                .AnyAsync(c => c.ChatId == chatId
                    && c.GroupChats.Any());

            if (!isExistsGroup)
                throw new InvalidOperationException("Группа не найдена");

            var isOwner = await replicaDbContext.UserChats
                .AsNoTracking()
                .AnyAsync(uc => uc.UserId == ownerId
                    && uc.ChatId == chatId
                    && uc.LeftDateTime == null
                    && uc.DeletedDateTime == null
                    && uc.Role.Name == "owner");

            if (!isOwner)
                throw new UnauthorizedAccessException("Недостаточно прав");

            var existingMember = await replicaDbContext.UserChats
                .FirstOrDefaultAsync(uc => uc.ChatId == chatId
                    && uc.UserId == userId);

            var now = DateTime.UtcNow;

            if (existingMember is not null)
            {
                if (existingMember.LeftDateTime is null
                    && existingMember.DeletedDateTime is null)
                    throw new InvalidOperationException("Пользователь уже состоит в группе");

                existingMember.JoinedDateTime = now;
                existingMember.LeftDateTime = null;
                existingMember.DeletedDateTime = null;
            }
            else
            {
                var userRoleId = await replicaDbContext.Roles
                    .Where(r => r.Name == "member")
                    .Select(r => r.RoleId)
                    .FirstOrDefaultAsync();

                if (userRoleId <= 0)
                    throw new InvalidOperationException("Роль участника не найдена");

                var userChat = new UserChat
                {
                    UserId = userId,
                    ChatId = chatId,
                    RoleId = userRoleId,
                    JoinedDateTime = now,
                };
                await replicaDbContext.UserChats.AddAsync(userChat);
            }
            await replicaDbContext.SaveChangesAsync();
        }

        public async Task<GroupDto> GetGroupAsync(Guid userId, Guid chatId)
        {
            var onlineSince = DateTime.UtcNow.AddMinutes(-1);

            var group = await replicaDbContext.Chats
                .AsNoTracking()
                .Where(c => c.ChatId == chatId
                    && c.ChatType.Name == "group"
                    && c.UserChats
                        .Any(uc => uc.UserId == userId
                            && uc.LeftDateTime == null
                            && uc.DeletedDateTime == null))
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
                            && uc.DeletedDateTime == null),
                    OnlineMembersCount = c.UserChats
                        .Count(uc => uc.LeftDateTime == null
                            && uc.DeletedDateTime == null
                            && uc.User.LastActionDateTime != null
                            && uc.User.LastActionDateTime >= onlineSince)
                }).FirstOrDefaultAsync();

            if (group is null)
                throw new InvalidOperationException("Группа не существует");

            return group;
        }

        public async Task<GroupDetailsDto> GetGroupDetailsAsync(Guid userId, Guid chatId)
        {
            var groupDetails = await replicaDbContext.Chats
                .AsNoTracking()
                .Where(c => c.ChatId == chatId
                    && c.ChatType.Name == "group"
                    && c.UserChats
                        .Any(uc => uc.UserId == userId
                            && uc.LeftDateTime == null
                            && uc.DeletedDateTime == null))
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
                            && uc.DeletedDateTime == null),
                }).FirstOrDefaultAsync();

            if (groupDetails is null)
                throw new InvalidOperationException("Группа не существует");

            groupDetails.GroupMembers = await GetListGroupMembersByChatId(chatId);

            return groupDetails;
        }

        public async Task UpdateGroupChatAsync(UpdateGroupDto updateGroupDto)
        {
            if (String.IsNullOrWhiteSpace(updateGroupDto.Name))
                throw new InvalidOperationException("Имя группы пусто");

            var isOwner = await replicaDbContext.UserChats
                .AsNoTracking()
                .AnyAsync(uc => uc.UserId == updateGroupDto.OwnerId
                    && uc.ChatId == updateGroupDto.ChatId
                    && uc.LeftDateTime == null
                    && uc.DeletedDateTime == null
                    && uc.Role.Name == "owner");

            if (!isOwner)
                throw new UnauthorizedAccessException("Недостаточно прав");

            var group = await replicaDbContext.GroupChats
                .FirstOrDefaultAsync(g => g.GroupId == updateGroupDto.GruopId
                    && g.ChatId == updateGroupDto.ChatId);

            if (group is null)
                throw new InvalidOperationException("Группа не существует");

            var normalizedName = updateGroupDto.Name.Trim();
            var normalizedDescription= updateGroupDto.Description.Trim();

            group.Name = normalizedName;
            group.Description = normalizedDescription;

            await replicaDbContext.SaveChangesAsync();
        }

        private async Task<List<GroupMemberDto>> GetListGroupMembersByChatId(Guid chatId)
        {
            var groupMembers = await replicaDbContext.UserChats
                .AsNoTracking()
                .Where(uc => uc.ChatId == chatId
                    && uc.Chat.ChatType.Name == "group"
                    && uc.LeftDateTime == null
                    && uc.DeletedDateTime == null)
                .Select(uc => new GroupMemberDto
                {
                    UserId = uc.UserId,
                    RoleId = uc.Role.RoleId,
                    RoleName = uc.Role.Name,
                    Name = uc.User.Name,
                    LastActionDateTime = uc.User.LastActionDateTime,
                }).ToListAsync();

            return groupMembers;
        }

        public async Task DeleteGroupForEveryoneByIdAsync(Guid ownerId, Guid chatId)
        {
            var group = await replicaDbContext.Chats
                .FirstOrDefaultAsync(c => c.ChatId == chatId
                    && c.GroupChats.Any());

            if (group is null)
                throw new InvalidOperationException("Группа не найдена");

            var isOwner = await replicaDbContext.UserChats
                .AsNoTracking()
                .AnyAsync(uc => uc.UserId == ownerId
                    && uc.ChatId == chatId
                    && uc.LeftDateTime == null
                    && uc.DeletedDateTime == null
                    && uc.Role.Name == "owner");

            if (!isOwner)
                throw new UnauthorizedAccessException("Недостаточно прав");

            replicaDbContext.Remove(group);
            await replicaDbContext.SaveChangesAsync();
        }

        public async Task DeleteUserByIdAsync(Guid ownerId, Guid chatId, Guid memberId)
        {
            if (ownerId == memberId)
                throw new InvalidOperationException(
                    "Владелец не может исключить самого себя");

            var group = await replicaDbContext.Chats
                .FirstOrDefaultAsync(c => c.ChatId == chatId
                    && c.GroupChats.Any());

            if (group is null)
                throw new InvalidOperationException("Группа не найдена");

            var isOwner = await replicaDbContext.UserChats
                .AsNoTracking()
                .AnyAsync(uc => uc.UserId == ownerId
                    && uc.ChatId == chatId
                    && uc.LeftDateTime == null
                    && uc.DeletedDateTime == null
                    && uc.Role.Name == "owner");

            if (!isOwner)
                throw new UnauthorizedAccessException("Недостаточно прав");

            var existingMember = await replicaDbContext.UserChats
                .FirstOrDefaultAsync(uc => uc.UserId == memberId
                    && uc.ChatId == chatId
                    && uc.LeftDateTime == null
                    && uc.DeletedDateTime == null);

            if (existingMember is null)
                throw new InvalidOperationException("Пользователь не состоит в группе");

            var now = DateTime.UtcNow;

            existingMember.DeletedDateTime = now;
            existingMember.LeftDateTime = now;

            await replicaDbContext.SaveChangesAsync();
        }

        public async Task LeaveGroupAsync(Guid memberId, Guid chatId)
        {
            var chat = await replicaDbContext.UserChats
                .Include(uc => uc.Role)
                .FirstOrDefaultAsync(uc => uc.UserId == memberId
                    && uc.ChatId == chatId
                    && uc.LeftDateTime == null
                    && uc.DeletedDateTime == null
                    && uc.Chat.ChatType.Name == "group");

            if (chat is null)
                throw new InvalidOperationException("Чат не найден");

            if (chat.Role.Name == "owner")
                throw new InvalidOperationException("Владелец не может покинуть группу");

            var now = DateTime.UtcNow;

            chat.LeftDateTime = now;

            await replicaDbContext.SaveChangesAsync();
        }

        public async Task<Guid> CreateGroupAsync(Guid ownerId, string groupName, string? description)
        {
            if (String.IsNullOrWhiteSpace(groupName))
                throw new InvalidOperationException("Название группы не может быть пустым");

            var normalizedName = groupName.Trim();

            var ownerExists = await replicaDbContext.Users
                .AnyAsync(u => u.UserId == ownerId
                    && u.DeletedDateTime == null);

            if (!ownerExists)
                throw new InvalidOperationException("Пользователь не найден");

            var chatTypeId = await replicaDbContext.ChatTypes
                .Where(ct => ct.Name == "group")
                .Select(ct => ct.TypeId)
                .FirstOrDefaultAsync();

            if (chatTypeId <= 0)
                throw new InvalidOperationException("Тип группового чата не найден");

            var ownerRoleId = await replicaDbContext.Roles
                .Where(r => r.Name == "owner")
                .Select(r => r.RoleId)
                .FirstOrDefaultAsync();

            if (ownerRoleId <= 0)
                throw new InvalidOperationException("Роль владельца не найдена");

            var now = DateTime.UtcNow;
            var chatId = Guid.NewGuid();

            await using var transaction = await replicaDbContext.Database.BeginTransactionAsync();

            try
            {
                var chat = new Chat
                {
                    ChatId = chatId,
                    CreatedDateTime = now,
                    ChatTypeId = chatTypeId
                };

                var group = new GroupChat
                {
                    GroupId = Guid.NewGuid(),
                    ChatId = chatId,
                    Name = normalizedName,
                    Description = description?.Trim()
                };

                var owner = new UserChat
                {
                    UserId = ownerId,
                    ChatId = chatId,
                    RoleId = ownerRoleId,
                    JoinedDateTime = now
                };

                await replicaDbContext.Chats.AddAsync(chat);
                await replicaDbContext.GroupChats.AddAsync(group);
                await replicaDbContext.UserChats.AddAsync(owner);

                await replicaDbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return chatId;
            }
            catch(Exception ex)
            {
                await transaction.RollbackAsync();
                logService.LogError(ex, ex.ToString());
                throw;
            }
        }
    }
}
