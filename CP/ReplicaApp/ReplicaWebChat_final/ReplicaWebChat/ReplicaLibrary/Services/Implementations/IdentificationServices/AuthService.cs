using Microsoft.Extensions.Caching.Memory;
using ReplicaLibrary.Services.Interfaces.IdentificationInterfaces;

namespace ReplicaLibrary.Services.Implementations.IdentificationServices
{
    public class AuthService(IMemoryCache memoryCache) : IAuthService
    {
        private const string _cachePrefix = "cached_preliminary_authorization:";
        private static readonly TimeSpan _dataValidityPeriod = TimeSpan.FromMinutes(5);
        public Guid? GetUserId(Guid preliminaryId)
        {
            return memoryCache.TryGetValue($"{_cachePrefix}{preliminaryId}",
                out Guid userId)
                ? userId
                : null;
        }

        public Guid SavePreliminaryAuthorization(Guid userId)
        {
            var preliminaryId = Guid.NewGuid();
            memoryCache.Set($"{_cachePrefix}{preliminaryId}",
                userId,
                _dataValidityPeriod);

            return preliminaryId;
        }

        public void RemovePreliminarySession(Guid preliminaryId)
            => memoryCache.Remove($"{_cachePrefix}{preliminaryId}");
    }
}
