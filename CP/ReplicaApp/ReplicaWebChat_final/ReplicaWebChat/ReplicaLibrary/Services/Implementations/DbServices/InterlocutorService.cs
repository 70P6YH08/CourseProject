using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs.Create;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.Models;
using ReplicaLibrary.Services.Interfaces.DbInterfaces;
using ReplicaLibrary.Services.Interfaces.HelperInterfaces;

namespace ReplicaLibrary.Services.Implementations.DbServices
{
    public class InterlocutorService(
        ReplicaDbContext replicaDbContext,
        IMessageService messageService,
        ILogService logService
        ) : IInterlocutorService
    {
        public async Task<InterlocutorDto> GetInterlocutorAsync(Guid userId, Guid chatId)
        {
            var interlocutor = await replicaDbContext.UserChats
                .AsNoTracking()
                .Where(uc => uc.UserId != userId
                    && uc.ChatId == chatId
                    && uc.Chat.ChatType.Name == "private")
                .Select(uc => new InterlocutorDto
                {
                    UserId = uc.UserId,
                    Name = uc.User.Name,
                    LastActionDateTime = uc.User.LastActionDateTime,
                }).FirstOrDefaultAsync();

            if (interlocutor is null)
                throw new InvalidOperationException("Пользователь не найден");

            return interlocutor;
        }

        public async Task<InterlocutorDetailsDto> GetInterlocutorDetailsAsync(Guid interlocutorId)
        {
            var interlocutorDetails = await replicaDbContext.Users
                .AsNoTracking()
                .Where(u => u.UserId == interlocutorId)
                .Select(u => new InterlocutorDetailsDto
                {
                    UserId = u.UserId,
                    Name = u.Name,
                    Login = u.Login,
                    BirthdayDate = u.BirthdayDate,
                    ProfileDescription = u.ProfileDescription,
                    LastActionDateTime = u.LastActionDateTime,
                }).FirstOrDefaultAsync();

            if (interlocutorDetails is null)
                throw new InvalidOperationException("Пользователь не найден");

            return interlocutorDetails;
        }

        public async Task<Guid> CreatePrivateChatAsync(Guid userId, Guid interlocutorId, string messageContent)
        {
            if (userId == interlocutorId)
                throw new InvalidOperationException("Нельзя создать личный чат с самим собой");

            if (String.IsNullOrWhiteSpace(messageContent))
                throw new InvalidOperationException("Сообщение не может быть пустым");

            var normalizedMessage = messageContent.Trim();

            await using var transaction = await replicaDbContext.Database.BeginTransactionAsync();

            try
            {
                var usersExist = await replicaDbContext.Users
                    .CountAsync(u => u.DeletedDateTime == null
                        && (u.UserId == userId
                            || u.UserId == interlocutorId));

                if (usersExist != 2)
                    throw new InvalidOperationException("Пользователь не найден");

                var existingChat = await replicaDbContext.Chats
                    .Where(c => c.ChatType.Name == "private"
                        && c.UserChats
                            .Any(uc => uc.UserId == userId)
                        && c.UserChats
                            .Any(uc => uc.UserId == interlocutorId))
                    .Select(c => c.ChatId)
                    .FirstOrDefaultAsync();


                Guid chatId;

                if (existingChat != Guid.Empty)
                {
                    chatId = existingChat;
                    await RestorePrivateChatAsync(userId, chatId);
                }
                else
                    chatId = await CreateNewPrivateChatAsync(userId, interlocutorId);

                await messageService.CreateMessageAsync(userId, new CreateMessageDto
                {
                    ChatId = chatId,
                    Content = normalizedMessage
                });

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

        private async Task<Guid> CreateNewPrivateChatAsync(Guid userId, Guid interlocutorId)
        {
            if (userId == interlocutorId)
                throw new InvalidOperationException("Нельзя создать личный чат с самим собой");

            var chatTypeId = await replicaDbContext.ChatTypes
                .Where(ct => ct.Name == "private")
                .Select(ct => ct.TypeId)
                .FirstOrDefaultAsync();

            if (chatTypeId <= 0)
                throw new InvalidOperationException("Тип личного чата не найден");

            var userRoleId = await replicaDbContext.Roles
                .Where(c => c.Name == "member")
                .Select(c => c.RoleId)
                .FirstOrDefaultAsync();

            if (userRoleId <= 0)
                throw new InvalidOperationException("Роль участника не найдена");

            var now = DateTime.UtcNow;
            var chatId = Guid.NewGuid();

            var chat = new Chat
            {
                ChatId = chatId,
                CreatedDateTime = now,
                ChatTypeId = chatTypeId
            };

            var chatUsers = new List<UserChat>
            {
                new()
                {
                    ChatId = chatId,
                    UserId = userId,
                    RoleId = userRoleId,
                    JoinedDateTime = now,
                },
                new()
                {
                    ChatId = chatId,
                    UserId = interlocutorId,
                    RoleId = userRoleId,
                    JoinedDateTime = now,
                },
            };


            await using var transaction = await replicaDbContext.Database.BeginTransactionAsync();

            try
            {
                await replicaDbContext.Chats.AddAsync(chat);
                await replicaDbContext.UserChats.AddRangeAsync(chatUsers);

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

        private async Task RestorePrivateChatAsync(Guid userId, Guid chatId)
        {
            var userChat = await replicaDbContext.UserChats
                .FirstOrDefaultAsync(uc => uc.UserId == userId
                    && uc.ChatId == chatId);

            if (userChat is null)
                throw new InvalidOperationException("Участник чата не найден");

            userChat.DeletedDateTime = null;
            await replicaDbContext.SaveChangesAsync();
        }
    }
}
