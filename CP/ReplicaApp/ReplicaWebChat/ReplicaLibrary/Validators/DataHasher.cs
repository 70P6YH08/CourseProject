using ReplicaLibrary.Services;
using System;
using System.Collections.Generic;
using System.Security;
using System.Text;

namespace ReplicaLibrary.Validators
{
    public class DataHasher : IDataHasher
    {
        public bool IsValidData(string data, string dataHash)
            => BCrypt.Net.BCrypt.Verify(data, dataHash);

        public string GetDataHash(string data)
            => BCrypt.Net.BCrypt.HashPassword(data);
    }
}
