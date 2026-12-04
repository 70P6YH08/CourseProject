using ReplicaLibrary.DTOs.Create;

namespace ReplicaLibrary.Services.Interfaces
{
    public interface IRegistrationService
    {
        void SavePreliminaryRegistration(CreateUserDto createUserDto);
        CreateUserDto GetPreliminaryRegistrationUser(string email);
        void RemovePreliminarySession(string email);
    }
}
