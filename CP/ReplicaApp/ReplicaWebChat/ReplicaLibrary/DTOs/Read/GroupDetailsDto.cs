namespace ReplicaLibrary.DTOs.Read
{
    public class GroupDetailsDto
    {
        public Guid GroupId { get; set; }
        public Guid ChatId { get; set; }
        public string Name { get; set; } = null!;
        public string? GroupDescription { get; set; }
        public int MembersCount { get; set; }
        public List<GroupMemberDto> GroupMembers { get; set; } = new();
    }
}
