namespace ReplicaLibrary.DTOs.Create
{
    public class CreateMessgeDto
    {
        public Guid SenderId { get; set; }
        public Guid ChatId { get; set; }
        public string Content { get; set; } = null!;
        public DateTime CreatedDateTime { get; set; } = DateTime.Now;

    }
}
