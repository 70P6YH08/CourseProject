using ReplicaLibrary.DTOs.Create;

namespace ReplicaLibrary.Services.Interfaces.IdentificationInterfaces
{
    public interface IRegistrationService
    {
        void SavePreliminaryRegistration(CreateUserDto createUserDto, string? sessionKey = null);
        CreateUserDto GetPreliminaryRegistrationUser(string email);
        void RemovePreliminarySession(string email);
    }
}
