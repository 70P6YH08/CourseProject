namespace ReplicaLibrary.DTOs.Create
{
    public class PreliminaryRegistrationUserDto
    {
        public string Name { get; set; } = null!;
        public string Login { get; set; } = null!;
        public string Password { get; set; } = null!;
        public string Email { get; set; } = null!;
        public DateTime BirthdayDate { get; set; }
    }
}
