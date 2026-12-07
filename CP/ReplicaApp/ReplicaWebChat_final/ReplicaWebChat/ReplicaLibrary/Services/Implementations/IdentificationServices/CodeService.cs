using Microsoft.Extensions.Caching.Memory;
using ReplicaLibrary.DTOs.Read;
using ReplicaLibrary.Services.Interfaces.HelperInterfaces;
using ReplicaLibrary.Services.Interfaces.IdentificationInterfaces;
using System.Security.Cryptography;

namespace ReplicaLibrary.Services.Implementations.IdentificationServices
{
    public class CodeService(
        IMemoryCache memoryCache,
        IDataHasher dataHasher
        ) : ICodeService
    {
        private static readonly object _codeLock = new();

        private const int _maxAttemptsCount = 3;
        private static readonly TimeSpan _codeValidityPeriod = TimeSpan.FromMinutes(5);

        public string GenerateAndCachingCode(string codeKey)
        {
            var code = GenerateCode();
            CachingCode(codeKey, code);
            return code;
        }

        private string GenerateCode()
        {
            int code = RandomNumberGenerator.GetInt32(0, 1000000);
            return code.ToString("D6");
        }
        private void CachingCode(string codeKey, string code)
        {
            var codeHash = dataHasher.GetDataHash(code);

            memoryCache.Set(codeKey,
                new CodeEntity
                {
                    CodeHash = codeHash,
                    Attempts = 0,
                    ExpiresDateTime = DateTime.UtcNow + _codeValidityPeriod
                },
                _codeValidityPeriod);
        }
        public bool IsCorrectCode(string codeKey, string code)
        {
            lock (_codeLock)
            {
                if (!memoryCache.TryGetValue(codeKey, out CodeEntity? codeEntity) || codeEntity is null)
                    return false;

                if (DateTime.UtcNow > codeEntity.ExpiresDateTime)
                {
                    memoryCache.Remove(codeKey);
                    return false;
                }

                if (codeEntity.Attempts >= _maxAttemptsCount)
                {
                    memoryCache.Remove(codeKey);
                    return false;
                }

                if (!dataHasher.IsValidData(code, codeEntity.CodeHash))
                {
                    codeEntity.Attempts++;
                    memoryCache.Set(codeKey,
                        codeEntity,
                        codeEntity.ExpiresDateTime);
                    return false;
                }
                memoryCache.Remove(codeKey);
                return true;
            }
        }

        public void RemoveCode(string codeKey)
        {
            memoryCache.Remove(codeKey);
        }
    }
}
