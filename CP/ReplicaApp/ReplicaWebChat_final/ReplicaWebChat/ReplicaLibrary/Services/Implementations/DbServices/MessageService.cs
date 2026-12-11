using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs.Create;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.DTOs.Update;
using ReplicaLibrary.Models;
using ReplicaLibrary.Services.Interfaces.DbInterfaces;

namespace ReplicaLibrary.Services.Implementations.DbServices
{
    public class MessageService(ReplicaDbContext replicaDbContext) : IMessageService
    {
        public async Task<List<PrivateMessageDto>> GetPrivateMessagesByChatIdAsync(
            Guid userId, Guid chatId, int limit = 100, string filter = "")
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
                .Where(m => filter == "" || m.Content.Contains(filter))
                .OrderByDescending(m => m.CreatedDateTime).ThenByDescending(m => m.MessageId)
                .Take(limit)
                .Select(m => new PrivateMessageDto
                {
                    SenderId = m.SenderId,
                    MessageId = m.MessageId,
                    Content = m.Content,
                    CreatedDateTime = m.CreatedDateTime,
                    EditedDateTime = m.EditedDateTime,
                    Status = m.SenderId == userId
                        && m.UsersReadMessages
                            .Any(r => r.UserId != userId)
                })
                .OrderBy(m => m.CreatedDateTime).ThenBy(m => m.MessageId)
                .ToListAsync();

            return messages;
        }

        public async Task<List<GroupMessageDto>> GetGroupMessagesByChatIdAsync(
            Guid userId, Guid chatId, int limit = 100, string filter = "")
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
                .Where(m => filter == ""
                    || m.Content.Contains(filter))
                .OrderByDescending(m => m.CreatedDateTime)
                .ThenByDescending(m => m.MessageId)
                .Take(limit)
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
                .OrderBy(m => m.CreatedDateTime)
                .ThenBy(m => m.MessageId)
                .ToListAsync();

            return messages;
        }

        public async Task MarkReadAsync(Guid userId, Guid chatId)
        {
            var userChat = await replicaDbContext.UserChats
                .Where(uc => uc.ChatId == chatId
                    && uc.UserId == userId
                    && uc.LeftDateTime == null
                    && uc.DeletedDateTime == null)
                .Select(uc => new
                {
                    uc.UserId,
                    uc.JoinedDateTime,
                    uc.ClearedDateTime
                })
                .FirstOrDefaultAsync();

            if (userChat is null)
                return;

            var messages = await replicaDbContext.Messages
                .Where(m => m.ChatId == chatId
                    && m.SenderId != userId
                    && m.CreatedDateTime >= userChat.JoinedDateTime
                    && (userChat.ClearedDateTime == null
                        || m.CreatedDateTime >= userChat.ClearedDateTime)
                    && !replicaDbContext.UsersDeletedMessages
                        .Any(d => d.MessageId == m.MessageId
                            && d.UsersUserId == userId)
                    && !replicaDbContext.UsersReadMessages
                        .Any(r => r.MessageId == m.MessageId
                            && r.UserId == userId))
                .Select(m => m.MessageId)
                .ToListAsync();

            var now = DateTime.UtcNow;

            var readMessages = messages.Select(messageId =>
                new UsersReadMessage
                {
                    MessageId = messageId,
                    UserId = userId,
                    ReadDateTime = now
                });

            await replicaDbContext.UsersReadMessages.AddRangeAsync(readMessages);
            await replicaDbContext.SaveChangesAsync();
        }

        public async Task DeleteMessageForEveryoneByIdAsync(Guid userId, Guid chatId, Guid messageId)
        {
            var message = await replicaDbContext.Messages
                .FirstOrDefaultAsync(m => m.MessageId == messageId
                    && m.ChatId == chatId);

            if (message is null)
                throw new InvalidOperationException($"Сообщение не найдено");

            var hasRights = await replicaDbContext.UserChats
                .AsNoTracking()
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
                .AsNoTracking()
                .AnyAsync(uc => uc.UserId == userId
                    && uc.ChatId == chatId
                    && uc.LeftDateTime == null
                    && uc.DeletedDateTime == null);

            if (!hasRights)
                throw new InvalidOperationException("Недостаточно прав");

            var isDeletedMessage = await replicaDbContext.UsersDeletedMessages
                .AsNoTracking()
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
                    && m.SenderId == senderId
                    && m.Chat.UserChats
                        .Any(x => x.UserId == senderId
                            && x.LeftDateTime == null
                            && x.DeletedDateTime == null));

            if (message is null)
                throw new InvalidOperationException("Сообщение не надено");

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

            if (isPrivate)
            {
                var members = await replicaDbContext.UserChats
                    .Where(x => x.ChatId == createMessageDto.ChatId)
                    .ToListAsync();

                foreach (var member in members) member.DeletedDateTime = null;
            }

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
