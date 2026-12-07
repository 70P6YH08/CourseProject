using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace ReplicaLibrary.Services.Interfaces.HelperInterfaces
{
    public interface IDataValidator
    {
        (bool isValid, string? error) IsValidLogin(string login);
        (bool isValid, string? error) IsValidEmail(string email);
        (bool isValid, string? error) IsValidPassword(string password);
        //(bool isValid, string? error) CheckUserDataValidationAsync(string login, string email, string? password = null);
    }
}
