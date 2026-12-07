using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.Services.Interfaces.HelperInterfaces
{
    public interface IDataHasher
    {
        bool IsValidData(string data, string dataHash);
        string GetDataHash(string data);
    }
}
