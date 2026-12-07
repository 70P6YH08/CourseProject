using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using ReplicaLibrary.DTOs.Create;
using ReplicaLibrary.Services.Interfaces.IdentificationInterfaces;
using System.Security.Claims;
using System.Security.Cryptography;

namespace ReplicaWebApp;

internal static class AccountEndpoints
{
    private const string Pending = "Host-ReplicaChallenge";
    public static void MapAccount(this WebApplication app)
    {
        app.MapPost("/account/{action}",
            async (string action,
                HttpContext context,
                IAntiforgery csrf,
                IVerificationService verificationService,
                IDataProtectionProvider protectionProvider,
                LoginSessions sessions,
                ILoggerFactory logger) =>
        {
            try
            {
                await csrf.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.BadRequest();
            }

            if (action == "logout")
            {
                sessions.End(context.User);

                await context.SignOutAsync();
                return Results.LocalRedirect("/login");
            }

            var form = await context.Request.ReadFormAsync();

            var protector = protectionProvider
                .CreateProtector("Replica.Challenge.v1")
                .ToTimeLimitedDataProtector();

            var back = action switch
            {
                "register" => "/register",
                "confirm" => "/code",
                _ => "/login"
            };

            try
            {
                string challenge;
                switch (action)
                {
                    case "login":
                        var id = await verificationService
                            .SendAuthorizationCodeAsync(
                                form["login"].ToString().Trim(),
                                form["password"].ToString());

                        challenge = "L" + id;
                        break;

                    case "register":
                        if (!DateTime.TryParse(form["birthday"], out var birth)
                            || birth.Date > DateTime.UtcNow.Date)
                            throw new ArgumentException("Проверьте дату рождения");

                        var sessionKey = Guid.NewGuid().ToString("N");

                        await verificationService.SendRegistrationCodeAsync(
                            new PreliminaryRegistrationUserDto
                            {
                                Name = form["name"].ToString(),
                                Email = form["email"].ToString(),
                                Login = form["login"].ToString(),
                                Password = form["password"].ToString(),
                                BirthdayDate = birth.Date
                            }, sessionKey);

                        challenge = "R" + sessionKey;
                        break;

                    case "confirm":
                        if (!context.Request.Cookies.TryGetValue(Pending, out var ticket))
                            return Results.LocalRedirect("/login");

                        var value = protector.Unprotect(ticket);
                        var code = form["code"].ToString();

                        if (code.Length != 6 || !code.All(char.IsAsciiDigit))
                            throw new ArgumentException("Введите шесть цифр");

                        if (value.StartsWith('R'))
                            await verificationService.ConfirmRegistrationCodeAsync(value[1..], code);
                        else
                        {
                            var user = await verificationService.ConfirmAuthorizationCodeAsync(Guid.Parse(value[1..]), code);
                            var identity = new ClaimsIdentity(new[]
                            {
                                new Claim(
                                    ClaimTypes.NameIdentifier,
                                    user.UserId.ToString()),
                                new Claim(
                                    ClaimTypes.Name,
                                    user.Login),
                                sessions.Create()

                            }, CookieAuthenticationDefaults.AuthenticationScheme);

                            await context.SignInAsync(new ClaimsPrincipal(identity));
                        }
                        context.Response.Cookies.Delete(
                            Pending,
                            new CookieOptions
                            {
                                Path = "/",
                                Secure = true
                            });

                        return Results.LocalRedirect(value.StartsWith('R')
                            ? "/login?registered=true"
                            : "/chat");

                    default: return Results.NotFound();
                }

                context.Response.Cookies.Append(
                    Pending,
                    protector.Protect(
                        challenge,
                        TimeSpan.FromMinutes(5)),

                    new CookieOptions
                    {
                        Path = "/",
                        Secure = true,
                        HttpOnly = true,
                        SameSite = SameSiteMode.Strict,
                        MaxAge = TimeSpan.FromMinutes(5)
                    });

                return Results.LocalRedirect("/code");
            }
            catch (CryptographicException)
            {
                return Results.LocalRedirect("/login?expired=true");
            }
            catch (Exception ex)
            {
                logger.CreateLogger("Account").LogWarning(
                    "Account action {Action} failed ({Type})",
                    action,
                    ex.GetType().Name);

                var reason = ex is InvalidOperationException or ArgumentException
                    && ex.Message.Any(c => c >= 'А' && c <= 'я')
                        ? ex.Message
                        : "Не удалось выполнить запрос. Проверьте подключение и повторите попытку.";

                return Results.LocalRedirect(back + "?error=" + Uri.EscapeDataString(reason));
            }
        }).RequireRateLimiting("account");
    }
}
