using ReplicaLibrary.Services.Interfaces.HelperInterfaces;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace ReplicaLibrary.Services.Implementations.HelperServices
{
    public class DataValidator : IDataValidator
    {
        private const string _loginRegex = @"^[a-zA-Z0-9_]{3,10}$";
        private const string _passwordRegex = @"^(?=.*?[a-z])(?=.*?[A-Z])(?=.*?[0-9])(?=.*?[!@#$%^&*()-]).{12,}$";

        public (bool isValid, string? error) IsValidLogin(string login)
        {
            if (String.IsNullOrWhiteSpace(login))
                return (false, "Логин пуст");
            if (!Regex.IsMatch(login, _loginRegex))
                return (false, "Неверный формат логина");
            return (true, null);
        }

        public (bool isValid, string? error) IsValidEmail(string email)
        {
            if (String.IsNullOrWhiteSpace(email))
                return (false, "Почта пуста");
            if (!MailAddress.TryCreate(email, out var address)
                || address.Address != email
                || !address.Host.Contains('.'))
                return (false, "Неверный формат почты");
            return (true, null);
        }

        public (bool isValid, string? error) IsValidPassword(string password)
        {
            if (String.IsNullOrWhiteSpace(password))
                return (false, "Пароль пуст");
            if (!Regex.IsMatch(password, _passwordRegex))
                return (false, "Ненадёжный пароль");
            return (true, null);
        }

        //public (bool isValid, string? error) CheckUserDataValidationAsync(string login, string email, string? password = null)
        //{
        //    var loginValidation = IsValidLogin(login);
        //    if (!loginValidation.isValid)
        //        return loginValidation;

        //    var emailValidation = IsValidEmail(email);
        //    if (!emailValidation.isValid)
        //        return emailValidation;

        //    if (password != null)
        //    {
        //        var passwordValidation = IsValidPassword(password);
        //        if (!passwordValidation.isValid)
        //            return passwordValidation;
        //    }

        //    return (true, null);
        //}
    }
}
