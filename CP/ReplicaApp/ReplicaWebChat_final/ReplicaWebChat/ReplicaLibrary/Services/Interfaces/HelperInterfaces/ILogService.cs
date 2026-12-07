using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.Services.Interfaces.HelperInterfaces
{
    public interface ILogService
    {
        void LogInformation(string message);
        void LogWarning(string message);
        void LogError(string message);
        void LogError(Exception exception, string message);
    }
}
