using ReplicaLibrary.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.DTOs.Read
{
    public class CurrentUserDto
    {
        public string Theme { get; set; } = "base";
        public Guid UserId { get; set; }
        public string Login { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? Name { get; set; }
        public DateTime BirthdayDate { get; set; }
        public string? ProfileDescription { get; set; }
        public DateTime? LastActionDateTime { get; set; }
    }
}
