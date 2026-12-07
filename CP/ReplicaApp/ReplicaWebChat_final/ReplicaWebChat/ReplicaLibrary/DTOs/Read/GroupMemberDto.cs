namespace ReplicaLibrary.DTOs.Read
{
    public class GroupMemberDto
    {
        public Guid UserId { get; set; }
        public sbyte RoleId { get; set; }
        public string? RoleName { get; set; }
        public string Name { get; set; } = null!;
        public DateTime? LastActionDateTime { get; set; }
    }
}
