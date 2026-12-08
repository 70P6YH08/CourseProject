namespace ReplicaLibrary.DTOs.Update
{
    public class UpdateGroupDto
    {
        public Guid OwnerId { get; set; }
        public Guid ChatId { get; set; }
        public Guid GruopId { get; set; }
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
    }
}
