namespace ReplicaLibrary.DTOs.Create
{
    public class CreateUserDto
    {
        public string Name { get; set; } = null!;
        public string Login { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public string Email { get; set; } = null!;
        public DateTime BirthdayDate { get; set; }
    }
}
