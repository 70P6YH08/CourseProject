using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.Services.Interfaces.DbInterfaces;

namespace ReplicaLibrary.Services.Implementations.DbServices
{
    public class ConversationService(ReplicaDbContext replicaDbContext) : IConversationService
    {
        public async Task<List<ConversationDto>?> GetConversationListAsync(Guid userId)
        {
            var chats = await replicaDbContext.Chats
                .Where(c => c.UserChats
                    .Any(uc => uc.UserId == userId
                        && uc.LeftDateTime == null
                        && (uc.DeletedDateTime == null
                            || c.Messages
                                .Any(m => m.SenderId != userId
                                    && m.CreatedDateTime > uc.DeletedDateTime))))
                .Select(c => new ConversationDto
                {
                    ChatId = c.ChatId,
                    IsGroup = c.ChatType.Name == "group",
                    PeerId = c.ChatType.Name == "private"
                        ? c.UserChats.Where(uc => uc.UserId != userId)
                            .Select(uc => uc.UserId)
                            .FirstOrDefault()
                        : null,
                    ConversationTypeId = c.ChatTypeId,
                    ChatName = c.ChatType.Name == "private"
                        ? c.UserChats
                            .Where(uc => uc.UserId != userId)
                            .Select(uc => uc.User.Name)
                            .First()
                        : c.GroupChats
                            .Select(g => g.Name)
                            .First(),
                    LastMessageSenderName = c.ChatType.Name == "group"
                         ? c.Messages
                            .Where(m => c.UserChats
                            .Any(uc => uc.UserId == userId
                                && m.CreatedDateTime >= uc.JoinedDateTime
                                && (uc.ClearedDateTime == null
                                    || m.CreatedDateTime >= uc.ClearedDateTime)
                                && (uc.DeletedDateTime == null
                                    || m.CreatedDateTime > uc.DeletedDateTime)
                                && !m.UsersDeletedMessages
                                    .Any(r => r.UsersUserId == userId)))
                            .OrderByDescending(m => m.CreatedDateTime)
                            .Select(m => m.Sender.Name)
                            .FirstOrDefault()
                        : null,
                    LastMessageContent = c.Messages
                        .Where(m => c.UserChats
                            .Any(uc => uc.UserId == userId
                                && m.CreatedDateTime >= uc.JoinedDateTime
                                && (uc.ClearedDateTime == null
                                    || m.CreatedDateTime >= uc.ClearedDateTime)
                                && (uc.DeletedDateTime == null
                                    || m.CreatedDateTime > uc.DeletedDateTime)
                                && !m.UsersDeletedMessages
                                    .Any(r => r.UsersUserId == userId)))
                        .OrderByDescending(m => m.CreatedDateTime)
                        .Select(m => m.Content)
                        .FirstOrDefault(),
                    LastMessageDateTime = c.Messages
                        .Where(m => c.UserChats
                            .Any(uc => uc.UserId == userId
                                && m.CreatedDateTime >= uc.JoinedDateTime
                                && (uc.ClearedDateTime == null
                                    || m.CreatedDateTime >= uc.ClearedDateTime)
                                && (uc.DeletedDateTime == null
                                    || m.CreatedDateTime > uc.DeletedDateTime)
                                && !m.UsersDeletedMessages
                                    .Any(r => r.UsersUserId == userId)))
                        .OrderByDescending(m => m.CreatedDateTime)
                        .Select(m => m.CreatedDateTime)
                        .FirstOrDefault(),
                    UnreadMessageCount = c.Messages
                        .Count(m => m.SenderId != userId
                            && c.UserChats
                                .Any(uc => uc.UserId == userId
                                    && m.CreatedDateTime >= uc.JoinedDateTime
                                    && (uc.ClearedDateTime == null
                                        || m.CreatedDateTime >= uc.ClearedDateTime)
                                    && (uc.DeletedDateTime == null
                                        || m.CreatedDateTime > uc.DeletedDateTime))
                                && !m.UsersDeletedMessages
                                    .Any(r => r.UsersUserId == userId)
                                && !m.UsersReadMessages
                                    .Any(r => r.UserId == userId))
                }).ToListAsync();

            return chats;
        }
    }
}
