using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.Services.Interfaces.IdentificationInterfaces
{
    public interface ICodeService
    {
        bool IsCorrectCode(string codeKey, string code);
        string GenerateAndCachingCode(string codeKey);
        void RemoveCode(string codeKey);
    }
}
