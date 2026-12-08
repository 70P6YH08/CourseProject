using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.DTOs.Read
{
    public class SearchUserDto
    {
        public Guid UserId { get; set; }
        public string Name { get; set; } = null!;
        public string Login { get; set; } = null!;
    }
}
