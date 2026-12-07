using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.Options
{
    public class SmtpOptions
    {
        public string Host { get; set; } = null!;
        public int Port { get; set; }
        public bool UseSsl { get; set; }
        public string SenderAddress { get; set; } = null!;
        public string Password { get; set; } = null!;
    }
}
