using ReplicaLibrary.DTOs;
using ReplicaLibrary.DTOs.Create;
using ReplicaLibrary.Services.Interfaces;

namespace ReplicaLibrary.Services.Implementations
{
    public class VerificationService(
        IDataHasher dataHasher,
        ICodeService codeService,
        IEmailService emailService,
        IDataValidator dataValidator,
        IRegistrationService registrationService,
        IAuthorizationService authorizationService,
        UserService userService
        ) : IVerificationService
    {
        public async Task ConfirmRegistrationCodeAsync(string email, string code)
        {
            var codeKey = RegistrationCodeKey(email);
            var correctCode = codeService.IsCorrectCode(codeKey, code);
            if (!correctCode)
                throw new InvalidOperationException("Неверный код");

            var user = registrationService.GetPreliminaryRegistrationUser(email);
            await userService.CreateUserAsync(user);
            registrationService.RemovePreliminarySession(email);

        }

        public async Task<CurrentUserDto> ConfirmAuthorizationCodeAsync(Guid preliminaryId, string code)
        {
            var userId = authorizationService.GetUserId(preliminaryId)
                ?? throw new InvalidOperationException("Сессия подтверждения не найдена или истекла");

            var codeKey = AuthorizationCodeKey(userId);
            var correctCode = codeService.IsCorrectCode(codeKey, code);
            if (!correctCode)
                throw new InvalidOperationException("Неверный код");

            authorizationService.RemovePreliminarySession(preliminaryId);

            var user = await userService.GetCurrentUserByIdAsync(userId);
            if (user is null)
                throw new InvalidOperationException("Учётная запись пользователя не найдена");

            return user;
        }

        public async Task<Guid> SendAuthorizationCodeAsync(string login, string password)
        {
            var user = await userService.GetAuthorizationUserData(login, password);

            if (user is null)
                throw new InvalidOperationException("Неверный логин или пароль");


            var preliminaryId = authorizationService.SavePreliminaryAuthorization(user.UserId);

            var codeKey = AuthorizationCodeKey(user.UserId);
            var code = codeService.GenerateAndCachingCode(codeKey);
            await emailService.SendCodeToMailAsync(user.Email, code, "Код подтверждения входа");

            return preliminaryId;
        }

        public async Task SendRegistrationCodeAsync(PreliminaryRegistrationUserDto preliminaryRegistrationUserDto)
        {
            var loginValidation = dataValidator.IsValidLogin(preliminaryRegistrationUserDto.Login);
            if (!loginValidation.isValid)
                throw new InvalidOperationException(loginValidation.error);

            var emailValidation = dataValidator.IsValidEmail(preliminaryRegistrationUserDto.Email);
            if (!emailValidation.isValid)
                throw new InvalidOperationException(emailValidation.error);

            var passwordValidation = dataValidator.IsValidPassword(preliminaryRegistrationUserDto.Password);
            if (!passwordValidation.isValid)
                throw new InvalidOperationException(passwordValidation.error);

            if (await userService.IsAvailableLoginAsync(preliminaryRegistrationUserDto.Login))
                throw new InvalidOperationException("Такой логин занят");

            if (await userService.IsAvailableEmailAsync(preliminaryRegistrationUserDto.Email))
                throw new InvalidOperationException("Такая почта занята");

            //возможно сделаю общий интерфейс для валидации

            var user = new CreateUserDto
            {
                Name = preliminaryRegistrationUserDto.Name,
                Login = preliminaryRegistrationUserDto.Login,
                Email = preliminaryRegistrationUserDto.Email,
                PasswordHash = dataHasher.GetDataHash(preliminaryRegistrationUserDto.Password),
                BirthdayDate = preliminaryRegistrationUserDto.BirthdayDate,
            };

            var codeKey = RegistrationCodeKey(user.Email);
            var code = codeService.GenerateAndCachingCode(codeKey);
            registrationService.SavePreliminaryRegistration(user);
            await emailService.SendCodeToMailAsync(user.Email, code, "Код подтверждения регистрации");
        }

        private string AuthorizationCodeKey(Guid userId)
            => $"code_authorization:{userId}";
        private string RegistrationCodeKey(string email)
            => $"code_registration:{email}";
    }
}
