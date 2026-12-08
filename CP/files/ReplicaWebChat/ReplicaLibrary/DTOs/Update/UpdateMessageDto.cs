namespace ReplicaLibrary.DTOs.Update
{
    public class UpdateMessageDto
    {
        public Guid MessageId { get; set; }
        public Guid ChatId { get; set; }
        public string Content { get; set; } = null!;
    }
}
