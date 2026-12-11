using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.Models;
using ReplicaLibrary.Services.Interfaces.DbInterfaces;

namespace ReplicaLibrary.Services.Implementations.DbServices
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

        public async Task ClearChatAsync(Guid chatId, Guid userId)
        {
            var membership = await replicaDbContext.UserChats
                .FirstOrDefaultAsync(x => x.ChatId == chatId
                    && x.UserId == userId
                    && x.LeftDateTime == null
                    && x.DeletedDateTime == null);
            
            if(membership is null)
                throw new InvalidOperationException("Чат недоступен");

            await using var transaction = await replicaDbContext.Database
                .BeginTransactionAsync();

            membership.ClearedDateTime = await ClearBoundaryAsync(chatId, userId);
            await replicaDbContext.SaveChangesAsync();
            await transaction.CommitAsync();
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

            await using var transaction = await replicaDbContext.Database
                .BeginTransactionAsync();

            var now = await ClearBoundaryAsync(chatId, userId);

            chat.DeletedDateTime = now;
            chat.ClearedDateTime = now;

            if (isGroupChat)
                chat.LeftDateTime = now;

            await replicaDbContext.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        private async Task<DateTime> ClearBoundaryAsync(Guid chatId, Guid userId)
        {
            var now = DateTime.UtcNow;
            var boundary = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));

            var messages = await replicaDbContext.Messages
                .Where(m => m.ChatId == chatId
                    && m.CreatedDateTime >= boundary)
                .Select(m => m.MessageId)
                .ToListAsync();

            var deletedMessages = await replicaDbContext.UsersDeletedMessages
                .Where(m => m.UsersUserId == userId
                    && messages.Contains(m.MessageId))
                .Select(m => m.MessageId)
                .ToListAsync();

            var newDeletedMessages = messages
                .Except(deletedMessages)
                .Select(messageId => new UsersDeletedMessage
                {
                    UsersUserId = userId,
                    MessageId = messageId,
                    DeletedDateTime = boundary
                });

            await replicaDbContext.UsersDeletedMessages
                .AddRangeAsync(newDeletedMessages);

            await replicaDbContext.SaveChangesAsync();

            return boundary;
        }
    }
}
