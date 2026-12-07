namespace ReplicaLibrary.DTOs.Read
{
    public class PrivateMessageDto
    {
        public Guid SenderId { get; set; }
        public Guid MessageId { get; set; }
        public string Content { get; set; } = null!;
        public DateTime CreatedDateTime { get; set; }
        public DateTime? EditedDateTime { get; set; }
        public bool IsEdited => EditedDateTime.HasValue;
        public bool Status { get; set; }
    }
}
