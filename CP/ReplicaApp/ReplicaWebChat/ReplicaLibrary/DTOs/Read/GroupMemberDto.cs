using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.DTOs.Read
{
    public class GroupMemberDto
    {
        public Guid UserId { get; set; }
        public sbyte RoleId { get; set; }
        public string? RoleName { get; set; } // Сделал возможным null для того, чтоб не отображать роли обычных участников
        public string Name { get; set; } = null!;
        public DateTime? LastActionDateTime { get; set; }
        public string Status { get; set; } = null!;
    }
}
