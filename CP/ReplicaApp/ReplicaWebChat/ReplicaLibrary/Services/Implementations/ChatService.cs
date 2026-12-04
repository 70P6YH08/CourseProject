using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs;
using ReplicaLibrary.DTOs.Create;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.Models;

namespace ReplicaLibrary.Services.Implementations
{
    public class ChatService(
        ReplicaDbContext replicaDbContext,
        InterlocutorService interlocutorService,
        MessageService messageService,
        GroupService groupService)
    {
        public async Task<PrivateChatDetailsDto> GetPrivateChatDetailsAsync(Guid chatId, Guid userId)
        {
            var chat = await replicaDbContext.Chats
                .AsNoTracking()
                .Where(c => c.ChatId == chatId
                    && c.UserChats.Any(uc => uc.UserId == userId
                        && uc.LeftDateTime == null
                        && uc.DeletedDateTime == null
                        && uc.ClearedDateTime == null))
                .Select(c => new PrivateChatDetailsDto
                {
                    ChatId = chatId
                }).FirstOrDefaultAsync();

            if (chat is null)
                throw new InvalidOperationException(nameof(chat));

            chat.User = await interlocutorService.GetInterlocutorAsync(userId, chatId);

            if (chat.User is null)
                throw new InvalidOperationException($"{nameof(chat)} is null");

            chat.Messages = await messageService.GetPrivateMessagesByChatIdAsync(userId, chat.User.UserId, chatId);
            return chat;
        }

        public async Task<GroupChatDetailsDto> GetGroupChatDetailsAsync(Guid chatId, Guid userId)
        {
            var chat = await replicaDbContext.Chats
                .AsNoTracking()
                .Where(c => c.ChatId == chatId
                    && c.UserChats.Any(uc => uc.UserId == userId
                        && uc.LeftDateTime == null
                        && uc.DeletedDateTime == null
                        && uc.ClearedDateTime == null))
                .Select(c => new GroupChatDetailsDto
                {
                    ChatId = chatId
                }).FirstOrDefaultAsync();

            if (chat is null)
                throw new InvalidOperationException(nameof(chat));

            chat.Group = await groupService.GetGroupAsync(userId, chatId);

            if (chat.Group is null)
                throw new InvalidOperationException($"{nameof(chat)} is null");

            chat.Messages = await messageService.GetGroupMessagesByChatIdAsync(userId, chatId);
            return chat;
        }

        public async Task DeleteChatForMyselfByIdAsync(Guid chatId, Guid userId)
        {
            var chat = await replicaDbContext.Chats
                .Where(c => c.ChatId == chatId
                    && c.UserChats.Any(uc => uc.UserId == userId
                        && uc.LeftDateTime == null
                        && uc.DeletedDateTime == null
                        && uc.ClearedDateTime == null))
                .FirstOrDefaultAsync();

            if(chat is null)
                throw new InvalidOperationException($"Cannot delete chat");

            //

            replicaDbContext.Update(chat);
            await replicaDbContext.SaveChangesAsync();
        }

        public async Task DeleteChatForEveryoneByIdAsync(Guid chatId, Guid userId)
        {
            var chat = await replicaDbContext.Chats
                .Where(c => c.ChatId == chatId
                    && c.UserChats.Any(uc => uc.UserId == userId
                        && uc.LeftDateTime == null
                        && uc.DeletedDateTime == null
                        && uc.ClearedDateTime == null))
                .FirstOrDefaultAsync();

            if (chat is null)
                throw new InvalidOperationException($"Cannot delete chat");

            replicaDbContext.Remove(chat);
            await replicaDbContext.SaveChangesAsync();
        }

        public async Task CreatePrivateChatAsync(CreatePrivateChatDto createPrivateChatDto)
        {
            await replicaDbContext.AddAsync(new User //вызов поменяю мб
            {
                UserId = createPrivateChatDto.ChatId, //Guid.NewGuid(),
                //Name = createUserDto.Name,
                //Login = createUserDto.Login,
                //Email = createUserDto.Email,
                //PasswordHash = createUserDto.PasswordHash,
                //BirthdayDate = createUserDto.BirthdayDate,
                //RegistrationDateTime = createUserDto.RegistrationDateTime, //может поменяю
            });
            await replicaDbContext.SaveChangesAsync();
        }
    }
}
