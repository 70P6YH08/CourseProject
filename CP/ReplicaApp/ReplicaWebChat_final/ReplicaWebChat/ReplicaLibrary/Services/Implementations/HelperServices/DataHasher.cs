using ReplicaLibrary.Services.Interfaces.HelperInterfaces;

namespace ReplicaLibrary.Services.Implementations.HelperServices
{
    public class DataHasher : IDataHasher
    {
        public bool IsValidData(string data, string dataHash)
            => BCrypt.Net.BCrypt.Verify(data, dataHash);

        public string GetDataHash(string data)
            => BCrypt.Net.BCrypt.HashPassword(data);
    }
}
