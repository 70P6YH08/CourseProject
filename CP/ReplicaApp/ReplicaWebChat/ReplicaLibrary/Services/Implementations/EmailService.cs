using MailKit;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;
using ReplicaLibrary.Options;
using ReplicaLibrary.Services.Interfaces;
using ReplicaLibrary.Validators;
using System.Security.Cryptography;

namespace ReplicaLibrary.Services.Implementations
{
    public class EmailService(
        IDataValidator dataValidator,
        ILogService logService,
        IOptions<SmtpOptions> smtpOptions
        ) : IEmailService
    {
        private readonly SmtpOptions _smtpOptions = smtpOptions.Value;
        public async Task SendCodeToMailAsync(string mail, string code, string subject)
        {
            var emailValidation = dataValidator.IsValidEmail(mail);
            if (!emailValidation.isValid)
                throw new InvalidOperationException(emailValidation.error + ": " + nameof(mail));

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Реплика", _smtpOptions.SenderAddress));
            message.To.Add(new MailboxAddress("Получатель", mail));

            message.Subject = subject;

            var messageBody = new BodyBuilder
            {
                HtmlBody = $"""
                    <html>
                        <body
                            <h2>Код: {code}</h2>
                            <h4>Время действия кода: 5 минут</h4>
                        </body>
                    </html>
                """
            };

            message.Body = messageBody.ToMessageBody();

            try
            {
                using (SmtpClient smtpClient = new())
                {
                    await smtpClient.ConnectAsync(_smtpOptions.Host, _smtpOptions.Port);

                    await smtpClient.AuthenticateAsync(_smtpOptions.SenderAddress, _smtpOptions.Password);

                    await smtpClient.SendAsync(message);

                    await smtpClient.DisconnectAsync(true);
                }
            }

            catch (SmtpCommandException ex)
            {
                logService.LogError(ex.ToString());
                throw;
            }

            catch (SmtpProtocolException ex)
            {
                logService.LogError(ex.ToString());
            }

            catch (Exception ex)
            {
                logService.LogError(ex.ToString());
            }
        }
    }
}
