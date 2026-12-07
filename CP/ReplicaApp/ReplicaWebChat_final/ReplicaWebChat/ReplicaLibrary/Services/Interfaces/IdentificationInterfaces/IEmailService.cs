using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.Services.Interfaces.IdentificationInterfaces
{
    public interface IEmailService
    {
        Task SendCodeToMailAsync(string mail, string code, string subject);
    }
}
