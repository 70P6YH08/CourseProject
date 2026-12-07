using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.Services.Interfaces;

namespace ReplicaLibrary.Services.Implementations
{
    public class ChatService(
        ReplicaDbContext replicaDbContext,
        IInterlocutorService interlocutorService,
        IMessageService messageService,
        IGroupService groupService
        ) : IChatService
    {
        public async Task<PrivateChatDetailsDto> GetPrivateChatDetailsAsync(Guid chatId, Guid userId)
        {
            var chat = await replicaDbContext.Chats
                .AsNoTracking()
                .Where(c => c.ChatId == chatId
                    && c.ChatType.Name == "private"
                    && c.UserChats
                        .Any(uc => uc.UserId == userId
                            && uc.LeftDateTime == null
                            && (uc.DeletedDateTime == null
                                || c.Messages
                                    .Any(m => m.SenderId != userId
                                        && m.CreatedDateTime > uc.DeletedDateTime))))
                .Select(c => new PrivateChatDetailsDto
                {
                    ChatId = chatId
                }).FirstOrDefaultAsync();

            if (chat is null)
                throw new InvalidOperationException("Чат не найден");

            chat.User = await interlocutorService.GetInterlocutorAsync(userId, chatId);

            chat.Messages = await messageService.GetPrivateMessagesByChatIdAsync(userId, chatId);

            return chat;
        }

        public async Task<GroupChatDetailsDto> GetGroupChatDetailsAsync(Guid chatId, Guid userId)
        {
            var chat = await replicaDbContext.Chats
                .AsNoTracking()
                .Where(c => c.ChatId == chatId
                    && c.ChatType.Name == "group"
                    && c.UserChats
                        .Any(uc => uc.UserId == userId
                            && uc.LeftDateTime == null
                            && uc.DeletedDateTime == null))
                .Select(c => new GroupChatDetailsDto
                {
                    ChatId = c.ChatId
                }).FirstOrDefaultAsync();

            if (chat is null)
                throw new InvalidOperationException(nameof(chat));

            chat.Group = await groupService.GetGroupAsync(userId, chatId);

            chat.Messages = await messageService.GetGroupMessagesByChatIdAsync(userId, chatId);

            return chat;
        }

        public async Task DeleteChatForMyselfByIdAsync(Guid chatId, Guid userId)
        {
            var chat = await replicaDbContext.UserChats
                .FirstOrDefaultAsync(c => c.ChatId == chatId
                    && c.UserId == userId
                    && c.LeftDateTime == null
                    && c.DeletedDateTime == null);

            if (chat is null)
                throw new InvalidOperationException("Чат не найден");

            var isGroupChat = await replicaDbContext.Chats
                .AnyAsync(c => c.ChatId == chatId
                    && c.GroupChats.Any());

            var now = DateTime.UtcNow;

            chat.DeletedDateTime = now;
            chat.ClearedDateTime = now;

            if (isGroupChat)
                chat.LeftDateTime = now;

            await replicaDbContext.SaveChangesAsync();
        }
    }
}
