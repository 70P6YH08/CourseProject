using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.Services
{
    public interface IAuthorizationService
    {
        Task SendCodeAsync(string login, string password);
    }
}
