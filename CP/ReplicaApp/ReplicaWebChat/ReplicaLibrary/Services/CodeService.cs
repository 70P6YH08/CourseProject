using Microsoft.Extensions.Caching.Memory;
using Org.BouncyCastle.Asn1.X509;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace ReplicaLibrary.Services
{
    public class CodeService(
        IMemoryCache memoryCache,
        IDataHasher dataHasher
        ) : ICodeService
    {
        private const string _cachePrefix = "cached_code:";
        private const string _attemptsPrefix = "attempts:";
        private const int _maxAttemptsCount = 3;
        private static readonly TimeSpan _codeValidityPeriod = TimeSpan.FromMinutes(5);


        public string GenerateAndCachingCode(Guid userId)
        {
            var code = GenerateCode();
            CachingCodeByUserId(userId, code);
            return code;
        }

        private string GenerateCode()
        {
            int code = RandomNumberGenerator.GetInt32(0, 1000000);
            return code.ToString("D6");
        }
        private void CachingCodeByUserId(Guid userId, string code)
        {
            var hashedCode = dataHasher.GetDataHash(code);

            memoryCache.Set($"{_cachePrefix}{userId}",
                hashedCode,
                _codeValidityPeriod);

            memoryCache.Set($"{_attemptsPrefix}{userId}",
                0,
                _codeValidityPeriod);
        }

        public (bool isCorrect, string? message) IsCorrectCode(Guid userId, string code)
        {
            var codeKey = $"{_cachePrefix}{userId}";
            var attemptsCountKey = $"{_attemptsPrefix}{userId}";

            if (!memoryCache.TryGetValue(codeKey, out string? cachedCode) || cachedCode is null)
                return (false, "Время действия кода истекло");

            if(memoryCache.Get<int>(attemptsCountKey) >= _maxAttemptsCount)
            {
                memoryCache.Remove(codeKey);
                return (false, "Попытки закончились. Запросите код ещё раз");
            }

            if (!dataHasher.IsValidData(code, cachedCode))
            {
                memoryCache.Set(attemptsCountKey,
                    memoryCache.Get<int>(attemptsCountKey) + 1);
                return (false, "Некорректный код");
            }

            memoryCache.Remove(codeKey);
            memoryCache.Remove(attemptsCountKey);
            return (true, null);
        }
    }
}
