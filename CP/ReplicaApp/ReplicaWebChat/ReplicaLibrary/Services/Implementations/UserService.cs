using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs;
using ReplicaLibrary.DTOs.Create;
using ReplicaLibrary.Models;
using ReplicaLibrary.Services.Interfaces;

namespace ReplicaLibrary.Services.Implementations
{
    public class UserService(
        ReplicaDbContext replicaDbContext,
        IDataHasher dataHasher
        )
    {
        public async Task<bool> IsAvailableLoginAsync(string login, Guid? userId = null)
            => !await replicaDbContext.Users
                    .AsNoTracking()
                    .AnyAsync(u => u.Login == login && (userId == null || u.UserId != userId))
                        ? true
                        : false;

        public async Task<bool> IsAvailableEmailAsync(string email, Guid? userId = null)
            => !await replicaDbContext.Users
                    .AsNoTracking()
                    .AnyAsync(u => u.Email == email && (userId == null || u.UserId != userId))
                        ? true
                        : false;

        public async Task CreateUserAsync(CreateUserDto createUserDto)
        {
            await replicaDbContext.AddAsync(new User
            {
                UserId = createUserDto.UserId, //Guid.NewGuid(),
                Name = createUserDto.Name,
                Login = createUserDto.Login,
                Email = createUserDto.Email,
                PasswordHash = createUserDto.PasswordHash,
                BirthdayDate = createUserDto.BirthdayDate,
                RegistrationDateTime = createUserDto.RegistrationDateTime, //может поменяю
            });
            await replicaDbContext.SaveChangesAsync();
        }

        public async Task<AuthorizationDto?> GetAuthorizationUserData(string login, string password)
        {
            var user = await replicaDbContext.Users
                .AsNoTracking()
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

        public async Task<CurrentUserDto> GetCurrentUserByIdAsync(Guid userId)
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

            if (user is null)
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
                throw new InvalidOperationException("Пароли не совпадают");

            var newPasswordHash = dataHasher.GetDataHash(newPassword);

            user.PasswordHash = newPasswordHash;

            await replicaDbContext.SaveChangesAsync();
        }

    }
}
