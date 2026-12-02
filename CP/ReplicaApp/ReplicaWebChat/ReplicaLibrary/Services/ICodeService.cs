using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.Services
{
    public interface ICodeService
    {
        (bool isCorrect, string? message) IsCorrectCode(Guid userId, string code);
        string GenerateAndCachingCode(Guid userId);
        //void CachingCodeByUserId(Guid userId, string code);
        //string GenerateCode();
    }
}
