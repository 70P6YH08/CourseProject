using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs;
using ReplicaLibrary.Models;
using System.Security;
using ReplicaLibrary.Validators;

namespace ReplicaLibrary.Services
{
    public class UserService(
        ReplicaDbContext replicaDbContext,
        IDataHasher dataHasher
        )
    {

        public async Task<AuthorizationDto?> GetAuthorizationUserData(string login, string password)
        {
            var user = await replicaDbContext.Users
                .Where(u => u.Login == login)
                .Select(u => new AuthorizationDto
                {
                    UserId = u.UserId,
                    PasswordHash = u.PasswordHash,
                    Email = u.Email
                }).FirstOrDefaultAsync();

            if (user is null || !dataHasher.IsValidData(password, user.PasswordHash))
                return null;

            return user;
        }


        public async Task<List<SearchUserDto>?> SearchUsersAsync(string? search) // ХЗ ПОКА ЧТО
            => await replicaDbContext.Users
                .Where(u => u.Login.Contains(search ?? "", StringComparison.CurrentCultureIgnoreCase)
                    || u.Name.Contains(search ?? "", StringComparison.CurrentCultureIgnoreCase))
                .Select(u => new SearchUserDto
                {
                    UserId = u.UserId,
                    Name = u.Name,
                    Login = u.Login
                }).ToListAsync();

        public async Task<CurrentUserDto> GetCurrentUserAsync(Guid userId)
        {
            var user = await replicaDbContext.Users
                .AsNoTracking()
                .Where(u => u.UserId == userId)
                .Select(u => new CurrentUserDto
                {
                    UserId = userId,
                    Login = u.Login,
                    Name = u.Name,
                    ProfileDescription = u.ProfileDescription,
                    Email = u.Email,
                    BirthdayDate = u.BirthdayDate,
                    LastActionDateTime = u.LastActionDateTime,
                }).FirstOrDefaultAsync();

            if (user is null)
                throw new InvalidOperationException(nameof(user));

            return user;
        }

        public async Task<(bool isSeccess, string? message)> DeleteUserAsync(Guid userId)
        {
            var user = await replicaDbContext.Users
                .Where(u => u.UserId == userId)
                .FirstOrDefaultAsync();

            if(user is null)
                return (false, "Пользователь не найден");

            replicaDbContext.Remove(user);
            await replicaDbContext.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool isSeccess, string? message)> UpdateUserInfoAsync(UpdateUserDto updateUserDto)
        {
            var user = await replicaDbContext.Users
                .Where(u => u.UserId == updateUserDto.UserId)
                .FirstOrDefaultAsync();

            if (user is null)
                return (false, "Пользователь не найден");

            user.Login = updateUserDto.Login;
            user.Email = updateUserDto.Email;
            user.Name = updateUserDto.Name;
            user.BirthdayDate = updateUserDto.BirthdayDate;
            user.ProfileDescription = updateUserDto.ProfileDescription;

            await replicaDbContext.SaveChangesAsync();
            return (true, null);
        }

        public async Task UpdateUserPasswordAsync(Guid userId, string oldPassword, string newPassword)
        {
            var user = await replicaDbContext.Users
                .Where(u => u.UserId == userId)
                .FirstOrDefaultAsync();

            if (user is null)
                throw new InvalidOperationException(nameof(user));

            if (!dataHasher.IsValidData(oldPassword, user.PasswordHash)) // НЕПРАВИЛЬНЫЙ МЕТОД ! ! ! ! !
                throw new Exception("Пароли не совпадают");

            var newPasswordHash = dataHasher.GetDataHash(newPassword);

            user.PasswordHash = newPasswordHash;

            await replicaDbContext.SaveChangesAsync();
        }

    }
}
