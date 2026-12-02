using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.DTOs
{
    public class UpdateUserDto
    {
        public Guid UserId { get; set; }
        public string Login { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Name { get; set; } = null!;
        public DateTime BirthdayDate { get; set; }
        public string? ProfileDescription { get; set; }
    }
}
