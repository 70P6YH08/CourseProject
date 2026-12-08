namespace ReplicaLibrary.DTOs.Read
{
    public class InterlocutorDto
    {
        public Guid UserId { get; set; }
        public string Name { get; set; } = null!;
        public DateTime? LastActionDateTime { get; set; }
    }
}
