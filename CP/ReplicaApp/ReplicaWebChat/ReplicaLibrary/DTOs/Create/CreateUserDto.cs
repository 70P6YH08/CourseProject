namespace ReplicaLibrary.DTOs.Create
{
    public class CreateUserDto
    {
        public Guid UserId { get; set; } = new Guid(); //СКОРЕЕ ВСЕГО НЕ НАДО
        public string Name { get; set; } = null!;
        public string Login { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public string Email { get; set; } = null!;
        public DateTime BirthdayDate { get; set; }
        public DateTime RegistrationDateTime { get; set; } = DateTime.Now;
    }
}
