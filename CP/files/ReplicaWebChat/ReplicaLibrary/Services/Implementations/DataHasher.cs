using ReplicaLibrary.Services.Interfaces;

namespace ReplicaLibrary.Services.Implementations
{
    public class DataHasher : IDataHasher
    {
        public bool IsValidData(string data, string dataHash)
            => BCrypt.Net.BCrypt.Verify(data, dataHash);

        public string GetDataHash(string data)
            => BCrypt.Net.BCrypt.HashPassword(data);
    }
}
