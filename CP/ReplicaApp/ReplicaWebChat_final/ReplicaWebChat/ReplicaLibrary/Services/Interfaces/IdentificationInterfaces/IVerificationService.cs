using ReplicaLibrary.DTOs.Create;
using ReplicaLibrary.DTOs.Read;

namespace ReplicaLibrary.Services.Interfaces.IdentificationInterfaces
{
    public interface IVerificationService
    {
        Task<Guid> SendAuthorizationCodeAsync(string login, string password);
        Task SendRegistrationCodeAsync(PreliminaryRegistrationUserDto preliminaryRegistrationUserDto, string? sessionKey = null);
        Task ConfirmRegistrationCodeAsync(string email, string code);
        Task<CurrentUserDto> ConfirmAuthorizationCodeAsync(Guid userId, string code);
    }
}
