using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs.Create;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.DTOs.Update;
using ReplicaLibrary.Models;
using ReplicaLibrary.Services.Interfaces;

namespace ReplicaLibrary.Services.Implementations
{
    public class MessageService(ReplicaDbContext replicaDbContext) : IMessageService
    {
        public async Task<List<PrivateMessageDto>> GetPrivateMessagesByChatIdAsync(
            Guid userId, Guid chatId)
        {
            var messages = await replicaDbContext.Messages
                .AsNoTracking()
                .Where(m => m.ChatId == chatId
                    && m.Chat.ChatType.Name == "private"
                    && m.Chat.UserChats
                        .Any(uc => uc.UserId == userId
                            && uc.LeftDateTime == null
                            && m.CreatedDateTime >= uc.JoinedDateTime
                            && (uc.ClearedDateTime == null
                                || m.CreatedDateTime >= uc.ClearedDateTime)
                            && (uc.DeletedDateTime == null
                                || m.CreatedDateTime > uc.DeletedDateTime))
                        && !m.UsersDeletedMessages
                            .Any(r => r.UsersUserId == userId))
                .Select(m => new PrivateMessageDto
                {
                    MessageId = m.MessageId,
                    Content = m.Content,
                    CreatedDateTime = m.CreatedDateTime,
                    EditedDateTime = m.EditedDateTime,
                    Status = m.SenderId == userId
                        && m.UsersReadMessages
                            .Any(r => r.UserId != userId)
                })
                .OrderByDescending(m => m.CreatedDateTime)
                .Take(100)
                .OrderBy(m => m.CreatedDateTime)
                .ToListAsync();

            return messages;
        }

        public async Task<List<GroupMessageDto>> GetGroupMessagesByChatIdAsync(
            Guid userId, Guid chatId)
        {
            var messages = await replicaDbContext.Messages
                .AsNoTracking()
                .Where(m => m.ChatId == chatId
                    && m.Chat.ChatType.Name == "group"
                    && m.Chat.UserChats
                    .Any(uc => uc.UserId == userId
                        && uc.LeftDateTime == null
                        && uc.DeletedDateTime == null
                        && m.CreatedDateTime >= uc.JoinedDateTime
                        && (uc.ClearedDateTime == null
                            || m.CreatedDateTime >= uc.ClearedDateTime))
                    && !m.UsersDeletedMessages
                        .Any(r => r.UsersUserId == userId))
                .Select(m => new GroupMessageDto
                {
                    SenderId = m.SenderId,
                    SenderName = m.Sender.Name,
                    MessageId = m.MessageId,
                    Content = m.Content,
                    CreatedDateTime = m.CreatedDateTime,
                    EditedDateTime = m.EditedDateTime,
                    ReadByCount = m.UsersReadMessages.Count()
                })
                .OrderByDescending(m => m.CreatedDateTime)
                .Take(100)
                .OrderBy(m => m.CreatedDateTime)
                .ToListAsync();

            return messages;
        }

        public async Task DeleteMessageForEveryoneByIdAsync(Guid userId, Guid chatId, Guid messageId)
        {
            var message = await replicaDbContext.Messages
                .FirstOrDefaultAsync(m => m.MessageId == messageId
                    && m.ChatId == chatId);

            if (message is null)
                throw new InvalidOperationException($"Cannot delete message");

            var hasRights = await replicaDbContext.UserChats
                .AnyAsync(uc => uc.UserId == userId
                    && uc.ChatId == chatId
                    && uc.LeftDateTime == null
                    && uc.DeletedDateTime == null);

            if (!hasRights)
                throw new InvalidOperationException("Недостаточно прав");

            if (message.SenderId != userId)
                throw new UnauthorizedAccessException("Можно удалять только собственные сообщения");

            replicaDbContext.Messages.Remove(message);
            await replicaDbContext.SaveChangesAsync();
        }

        public async Task DeleteMessageForMyselfByIdAsync(Guid userId, Guid chatId, Guid messageId)
        {
            var message = await replicaDbContext.Messages
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.MessageId == messageId
                    && m.ChatId == chatId);

            if (message is null)
                throw new InvalidOperationException("Нельзя удалить сообщение");

            var hasRights = await replicaDbContext.UserChats
                .AnyAsync(uc => uc.UserId == userId
                    && uc.ChatId == chatId
                    && uc.LeftDateTime == null
                    && uc.DeletedDateTime == null);

            if (!hasRights)
                throw new InvalidOperationException("Недостаточно прав");

            var isDeletedMessage = await replicaDbContext.UsersDeletedMessages
                .AnyAsync(um => um.MessageId == messageId
                    && um.UsersUserId == userId);

            if (isDeletedMessage)
                throw new InvalidOperationException("Сообщение уже удалено для пользователя");

            var deletedMessage = new UsersDeletedMessage
            {
                UsersUserId = userId,
                MessageId = messageId,
                DeletedDateTime = DateTime.UtcNow
            };

            await replicaDbContext.UsersDeletedMessages.AddAsync(deletedMessage);
            await replicaDbContext.SaveChangesAsync();
        }

        public async Task UpdateMessageAsync(Guid senderId, UpdateMessageDto updateMessageDto)
        {
            var message = await replicaDbContext.Messages
                .FirstOrDefaultAsync(m => m.MessageId == updateMessageDto.MessageId
                    && m.ChatId == updateMessageDto.ChatId
                    && m.SenderId == senderId);

            if (message is null)
                throw new InvalidOperationException("Сообщение не надено или нет прав на его изменение");

            message.Content = updateMessageDto.Content;
            message.EditedDateTime = DateTime.UtcNow;

            await replicaDbContext.SaveChangesAsync();
        }

        public async Task CreateMessageAsync(Guid senderId, CreateMessageDto createMessageDto)
        {
            if (String.IsNullOrWhiteSpace(createMessageDto.Content))
                throw new InvalidOperationException("Сообщение не может быть пустым");

            var userChat = await replicaDbContext.UserChats
                .FirstOrDefaultAsync(uc => uc.UserId == senderId
                    && uc.ChatId == createMessageDto.ChatId
                    && uc.LeftDateTime == null
                    && uc.DeletedDateTime == null);

            if (userChat is null)
                throw new UnauthorizedAccessException("Нет доступа к чату");

            var isPrivate = await replicaDbContext.Chats
                .AnyAsync(c => c.ChatId == createMessageDto.ChatId
                    && c.ChatType.Name == "private");

            if (isPrivate)
            {
                if (userChat.LeftDateTime is not null)
                    throw new UnauthorizedAccessException("Нет доступа к чату");

                userChat.DeletedDateTime = null;
            }
            else
            {
                if (userChat.LeftDateTime is not null
                    || userChat.DeletedDateTime is not null)
                    throw new UnauthorizedAccessException("Нет доступа к чату");
            }

            var message = new Message
            {
                SenderId = senderId,
                ChatId = createMessageDto.ChatId,
                Content = createMessageDto.Content,
                CreatedDateTime = DateTime.UtcNow,
            };

            await replicaDbContext.Messages.AddAsync(message);
            await replicaDbContext.SaveChangesAsync();
        }

        public async Task<List<Guid>> SearchMessagesAsync(Guid userId, Guid chatId, string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText))
                return new List<Guid>();

            searchText = searchText.ToLower().Trim();

            var messages = await replicaDbContext.Messages
                .AsNoTracking()
                .Where(m => m.ChatId == chatId
                    && m.Chat.ChatType.Name == "private"
                    && m.Chat.UserChats.Any(uc =>
                        uc.UserId == userId
                        && uc.LeftDateTime == null
                        && m.CreatedDateTime >= uc.JoinedDateTime
                        && (uc.ClearedDateTime == null
                            || m.CreatedDateTime >= uc.ClearedDateTime)
                        && (uc.DeletedDateTime == null
                            || m.CreatedDateTime > uc.DeletedDateTime))
                    && !m.UsersDeletedMessages.Any(r =>
                        r.UsersUserId == userId)
                    && m.Content.ToLower().Contains(searchText))
                .OrderBy(m => m.CreatedDateTime)
                .Select(m => m.MessageId)
                .ToListAsync();

            return messages;
        }

    }
}
