using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.DTOs.Read
{
    public class CodeEntity
    {
        public string CodeHash { get; set; } = null!;
        public int Attempts { get; set; } = 0;
        public DateTime ExpiresDateTime { get; set; }
    }
}
