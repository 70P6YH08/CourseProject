namespace ReplicaLibrary.DTOs.Create
{
    public class CreateMessageDto
    {
        public Guid ChatId { get; set; }
        public string Content { get; set; } = null!;
    }
}
