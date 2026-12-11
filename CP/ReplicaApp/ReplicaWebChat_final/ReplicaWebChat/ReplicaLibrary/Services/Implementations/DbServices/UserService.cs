using Microsoft.EntityFrameworkCore;
using ReplicaLibrary.Contexts;
using ReplicaLibrary.DTOs.Create;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.DTOs.Update;
using ReplicaLibrary.Models;
using ReplicaLibrary.Services.Interfaces.DbInterfaces;
using ReplicaLibrary.Services.Interfaces.HelperInterfaces;

namespace ReplicaLibrary.Services.Implementations.DbServices
{
    public class UserService(
        ReplicaDbContext replicaDbContext,
        IDataHasher dataHasher
        ) : IUserService
    {
        public async Task<bool> IsAvailableLoginAsync(string login, Guid? userId = null)
            => !await replicaDbContext.Users
                    .AsNoTracking()
                    .AnyAsync(u => u.Login == login
                        && (userId == null || u.UserId != userId));

        public async Task<bool> IsAvailableEmailAsync(string email, Guid? userId = null)
            => !await replicaDbContext.Users
                    .AsNoTracking()
                    .AnyAsync(u => u.Email == email
                        && (userId == null || u.UserId != userId));

        public async Task CreateUserAsync(CreateUserDto createUserDto)
        {
            var user = new User
            {
                UserId = Guid.NewGuid(),
                Name = createUserDto.Name,
                Login = createUserDto.Login,
                Email = createUserDto.Email,
                PasswordHash = createUserDto.PasswordHash,
                BirthdayDate = createUserDto.BirthdayDate,
                RegistrationDateTime = DateTime.UtcNow
            };

            await replicaDbContext.AddAsync(user);
            await replicaDbContext.SaveChangesAsync();
        }

        public async Task<AuthorizationDto?> GetAuthorizationUserDataAsync(string login, string password)
        {
            var user = await replicaDbContext.Users
                .AsNoTracking()
                .Where(u => u.Login == login
                    && u.DeletedDateTime == null)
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

        public async Task<List<SearchUserDto>?> SearchUsersAsync(string? search)
        {
            if (string.IsNullOrWhiteSpace(search))
                return new List<SearchUserDto>();

            search = search.Trim().ToLower();

            return await replicaDbContext.Users
                .AsNoTracking()
                .Where(u => u.DeletedDateTime == null
                    && (u.Login.ToLower().Contains(search)
                        || u.Name.ToLower().Contains(search)))
                .Select(u => new SearchUserDto
                {
                    UserId = u.UserId,
                    Name = u.Name,
                    Login = u.Login
                }).ToListAsync();
        }

        public async Task<CurrentUserDto> GetCurrentUserByIdAsync(Guid userId)
        {
            var user = await replicaDbContext.Users
                .AsNoTracking()
                .Where(u => u.UserId == userId
                    && u.DeletedDateTime == null)
                .Select(u => new CurrentUserDto
                {
                    Theme = u.Theme,
                    UserId = u.UserId,
                    Login = u.Login,
                    Name = u.Name,
                    Email = u.Email,
                    ProfileDescription = u.ProfileDescription,
                    BirthdayDate = u.BirthdayDate,
                    LastActionDateTime = u.LastActionDateTime,
                }).FirstOrDefaultAsync();

            if (user is null)
                throw new InvalidOperationException(nameof(user));

            return user;
        }

        public async Task DeleteUserAsync(Guid userId)
        {
            var user = await replicaDbContext.Users
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user is null)
                throw new InvalidOperationException("Такой пользователь не найден");

            user.DeletedDateTime = DateTime.UtcNow;
            await replicaDbContext.SaveChangesAsync();
        }

        public async Task UpdateUserInfoAsync(UpdateUserDto updateUserDto)
        {
            var user = await replicaDbContext.Users
                .FirstOrDefaultAsync(u => u.UserId == updateUserDto.UserId
                    && u.DeletedDateTime == null);

            if (user is null)
                throw new InvalidOperationException("Такой пользователь не найден");

            var isAvailableLogin = await IsAvailableLoginAsync(updateUserDto.Login, updateUserDto.UserId);

            if (!isAvailableLogin)
                throw new InvalidOperationException("Такой логин уже существует");

            var isAvailableEmail = await IsAvailableEmailAsync(updateUserDto.Email, updateUserDto.UserId);

            if (!isAvailableEmail)
                throw new InvalidOperationException("Такая почта уже существует");

            user.Login = updateUserDto.Login;
            user.Email = updateUserDto.Email;
            user.Name = updateUserDto.Name;
            user.BirthdayDate = updateUserDto.BirthdayDate;
            user.ProfileDescription = updateUserDto.ProfileDescription;

            await replicaDbContext.SaveChangesAsync();
        }

        public async Task UpdateUserPasswordAsync(Guid userId, string oldPassword, string newPassword)
        {
            var user = await replicaDbContext.Users
                .FirstOrDefaultAsync(u => u.UserId == userId
                    && u.DeletedDateTime == null);

            if (user is null)
                throw new InvalidOperationException("Пользователь не найден");

            if (!dataHasher.IsValidData(oldPassword, user.PasswordHash))
                throw new InvalidOperationException("Пароли не совпадают");

            var newPasswordHash = dataHasher.GetDataHash(newPassword);

            user.PasswordHash = newPasswordHash;

            await replicaDbContext.SaveChangesAsync();
        }

        public async Task UpdateThemeAsync(Guid userId, string theme)
        {
            if (!Appearance.Appearance.Themes.ContainsKey(theme))
                throw new ArgumentException("Неизвестная тема");

            var user = await replicaDbContext.Users
                .FirstOrDefaultAsync(u => u.UserId == userId
                    && u.DeletedDateTime == null);

            if(user is null)
                throw new InvalidOperationException("Пользователь не найден");

            user.Theme = theme;
            await replicaDbContext.SaveChangesAsync();
        }

        public async Task UpdateLastActionAsync(Guid userId)
        {
            var user = await replicaDbContext.Users
                .FirstOrDefaultAsync(u => u.UserId == userId
                    && u.DeletedDateTime == null);

            if (user is null)
                throw new InvalidOperationException("Пользователь не найден");

            user.LastActionDateTime = DateTime.UtcNow;

            await replicaDbContext.SaveChangesAsync();
        }
    }
}
