using ReplicaLibrary.DTOs;

namespace ReplicaLibrary.Services.Interfaces
{
    public interface IVerificationService
    {
        Task<Guid> SendAuthorizationCodeAsync(string login, string password);
        Task SendRegistrationCodeAsync(PreliminaryRegistrationUserDto preliminaryRegistrationUserDto);
        Task ConfirmRegistrationCodeAsync(string email, string code);
        Task<CurrentUserDto> ConfirmAuthorizationCodeAsync(Guid userId, string code);
    }
}
