namespace ReplicaLibrary.DTOs
{
    public class CreateUserDto
    {
        public Guid UserId { get; set; } = new Guid();
        public string Name { get; set; } = null!;
        public string Login { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public string Email { get; set; } = null!;
        public DateTime BirthdayDate { get; set; }
    }
}
