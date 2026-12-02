using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.DTOs
{
    public class AuthorizationDto
    {
        public Guid UserId { get; set; }
        public string PasswordHash { get; set; } = null!;
        public string Email { get; set; } = null!;
    }
}
