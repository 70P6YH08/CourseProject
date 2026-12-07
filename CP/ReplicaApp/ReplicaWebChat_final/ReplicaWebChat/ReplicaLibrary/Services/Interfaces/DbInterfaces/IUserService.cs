using ReplicaLibrary.DTOs.Create;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.DTOs.Update;
using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.Services.Interfaces.DbInterfaces
{
    public interface IUserService
    {
        Task<bool> IsAvailableLoginAsync(string login, Guid? userId = null);
        Task<bool> IsAvailableEmailAsync(string email, Guid? userId = null);
        Task CreateUserAsync(CreateUserDto createUserDto);
        Task<AuthorizationDto?> GetAuthorizationUserDataAsync(string login, string password);
        Task<List<SearchUserDto>?> SearchUsersAsync(string? search);
        Task<CurrentUserDto> GetCurrentUserByIdAsync(Guid userId);
        Task DeleteUserAsync(Guid userId);
        Task UpdateUserInfoAsync(UpdateUserDto updateUserDto);
        Task UpdateUserPasswordAsync(Guid userId, string oldPassword, string newPassword);
        Task UpdateThemeAsync(Guid userId, string theme);
        Task UpdateLastActionAsync(Guid userId);
    }
}
