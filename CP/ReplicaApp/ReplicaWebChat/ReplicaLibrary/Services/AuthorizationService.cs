using ReplicaLibrary.Contexts;
using ReplicaLibrary.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.Services
{
    public class AuthorizationService(
        ICodeService codeService,
        IEmailService emailService,
        UserService userService
        ) : IAuthorizationService
    {
        public async Task SendCodeAsync(string login, string password)
        {
            var user = await userService.GetAuthorizationUserData(login, password);

            if (user is null)
                throw new InvalidOperationException(nameof(user));

            var code = codeService.GenerateAndCachingCode(user.UserId);

            await emailService.SendCodeToMailAsync(user.Email, code);
        }
    }
}
