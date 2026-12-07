using Microsoft.Extensions.Caching.Memory;
using ReplicaLibrary.DTOs.Create;
using ReplicaLibrary.Services.Interfaces.IdentificationInterfaces;

namespace ReplicaLibrary.Services.Implementations.IdentificationServices
{
    public class RegistrationService(IMemoryCache memoryCache) : IRegistrationService
    {
        private const string _cachePrefix = "cached_preliminary_registration:";
        private static readonly TimeSpan _dataVaidityPeriod = TimeSpan.FromMinutes(5);

        public CreateUserDto GetPreliminaryRegistrationUser(string email)
        {
            if (!memoryCache.TryGetValue($"{_cachePrefix}{email}",
                out CreateUserDto? createUserDto)
                || createUserDto == null)
                throw new InvalidOperationException("Данные предварительной регистрации не найдены");

            return createUserDto;
        }

        public void SavePreliminaryRegistration(CreateUserDto createUserDto, string? sessionKey = null)
        {
            memoryCache.Set($"{_cachePrefix}{sessionKey ?? createUserDto.Email}",
                createUserDto,
                _dataVaidityPeriod);
        }

        public void RemovePreliminarySession(string email)
            => memoryCache.Remove($"{_cachePrefix}{email}");
    }
}
