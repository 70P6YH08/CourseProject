namespace ReplicaLibrary.DTOs
{
    public class CodeKey
    {
        public static string AuthorizationCodeKey(Guid userId)
            => new($"code_authorzation:{userId}");
        public static string RegistrationCodeKey(string email)
            => new($"code_authorzation:{email}");
    }
}
