using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.Services
{
    public interface IEmailService
    {
        Task SendCodeToMailAsync(string mail, string code);
    }
}
