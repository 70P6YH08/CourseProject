using Microsoft.Extensions.Caching.Memory;
using ReplicaLibrary.DTOs.Create;
using ReplicaLibrary.Services.Interfaces;

namespace ReplicaLibrary.Services.Implementations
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

        public void SavePreliminaryRegistration(CreateUserDto createUserDto)
        {
            memoryCache.Set($"{_cachePrefix}{createUserDto.Email}",
                createUserDto,
                _dataVaidityPeriod);
        }

        public void RemovePreliminarySession(string email)
            => memoryCache.Remove($"{_cachePrefix}{email}");
    }
}
