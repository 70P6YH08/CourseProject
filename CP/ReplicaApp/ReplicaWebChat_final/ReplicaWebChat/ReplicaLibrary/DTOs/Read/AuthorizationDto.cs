namespace ReplicaLibrary.DTOs.Read
{
    public class AuthorizationDto
    {
        public Guid UserId { get; set; }
        public string Email { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
    }
}
