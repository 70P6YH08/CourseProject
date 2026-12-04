using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs.Read;

namespace ReplicaLibrary.Services.Implementations
{
    public class InterlocutorService(ReplicaDbContext replicaDbContext)
    {
        public async Task<InterlocutorDto> GetInterlocutorAsync(Guid userId, Guid chatId)
        {
            var interlocutor = await replicaDbContext.UserChats
                .AsNoTracking()
                .Where(uc => uc.UserId != userId
                    && uc.ChatId == chatId
                    && uc.LeftDateTime == null
                    && uc.DeletedDateTime == null
                    && uc.ClearedDateTime == null
                    && uc.Chat.ChatType.Name == "private")
                .Select(uc => new InterlocutorDto
                {
                    UserId = uc.UserId,
                    Name = uc.User.Name ?? uc.User.Login,
                    LastActionDateTime = uc.User.LastActionDateTime,
                }).FirstOrDefaultAsync();

            if(interlocutor is null)
                throw new InvalidOperationException(nameof(interlocutor));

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
                throw new InvalidOperationException(nameof(interlocutorDetails));

            return interlocutorDetails;
        }

    }
}
