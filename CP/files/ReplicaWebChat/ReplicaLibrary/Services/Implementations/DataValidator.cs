using ReplicaLibrary.Services.Interfaces;
using System.Text.RegularExpressions;

namespace ReplicaLibrary.Services.Implementations
{
    public class DataValidator : IDataValidator
    {
        private const string _loginRegex = @"^[a-zA-Z0-9_]{3,10}$";
        private const string _emailRegex = @"^[a-zA-Z0-9]{3,}@[a-zA-Z0-9]{2,}\.[a-zA-Z]{2,}$";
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
            if (!Regex.IsMatch(email, _emailRegex))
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
