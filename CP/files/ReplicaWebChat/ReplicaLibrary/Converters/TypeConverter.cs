using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ReplicaLibrary.Converters
{
    public class TypeConverter : ValueConverter<Guid, byte[]>
    {
        public TypeConverter()
            : base(guid => guid.ToByteArray(),
                  bytes => new Guid(bytes))
        { }
    }
}
