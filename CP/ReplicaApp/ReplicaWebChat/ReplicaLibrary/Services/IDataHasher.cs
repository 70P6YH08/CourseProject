using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.Services
{
    public interface IDataHasher
    {
        bool IsValidData(string data, string dataHash);
        string GetDataHash(string data);
    }
}
