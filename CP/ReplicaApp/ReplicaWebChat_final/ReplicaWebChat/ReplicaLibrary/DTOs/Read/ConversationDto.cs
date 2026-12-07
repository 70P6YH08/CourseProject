using ReplicaLibrary.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ReplicaLibrary.DTOs.Read
{
    public class ConversationDto
    {
        public bool IsGroup { get; set; }
        public Guid? PeerId { get; set; }
        public Guid ChatId { get; set; }
        public sbyte ConversationTypeId { get; set; }
        public string ChatName { get; set; } = null!;
        public string? LastMessageSenderName { get; set; }
        public string? LastMessageContent { get; set; }
        public DateTime? LastMessageDateTime { get; set; }
        public int UnreadMessageCount { get; set; }
    }
}
