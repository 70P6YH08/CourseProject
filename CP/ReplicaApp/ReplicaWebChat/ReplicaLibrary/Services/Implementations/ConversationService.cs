using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs;

namespace ReplicaLibrary.Services.Implementations
{
    public class ConversationService(ReplicaDbContext replicaDbContext)
    {
        public async Task<List<ConversationDto>?> GetConversationListAsync(Guid userId)
        {
            var chats = await replicaDbContext.Chats
                .Where(c => c.UserChats
                    .Any(uc => uc.UserId == userId))
                .Select(c => new ConversationDto
                {
                    Id = c.ChatId,
                    ConversationTypeId = c.ChatTypeId,
                    Name = c.ChatType.Name == "private"
                        ? c.UserChats
                            .Where(uc => uc.UserId != userId)
                            .Select(uc => uc.User.Name)
                            .First()
                        : c.GroupChats
                            .Select(g => g.Name)
                            .First(),
                    LastMessageContent = c.ChatType.Name == "private"
                        ? c.Messages
                            .OrderByDescending(m => m.CreatedDateTime)
                            .Select(m => m.Content)
                            .First()
                        : c.Messages
                            .OrderByDescending(m => m.CreatedDateTime)
                            .Select(m => $"{m.Sender.Name}: {m.Content}") // мб поменяю
                            .First(),
                    LastMessageDateTime = c.Messages
                        .OrderByDescending(m => m.CreatedDateTime)
                        .Select(m => m.CreatedDateTime)
                        .First(),
                    UnreadMessageCount = c.Messages
                        .Count(m => m.SenderId != userId
                            && !m.UsersReadMessages
                                .Any(r => r.UserId == userId))
                }).ToListAsync();

            return chats;
        }
    }
}
