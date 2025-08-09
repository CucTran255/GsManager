using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace GsHoangAnh.Api.Models
{
    public class Message
    {
        public int Id { get; set; }
        public string Sender { get; set; }
        public string Receiver { get; set; } // có thể là user hoặc group
        public string Content { get; set; }
        public DateTime Timestamp { get; set; }
        public bool IsGroup { get; set; } // để phân biệt chat cá nhân và chat nhóm
        public string SenderDelete { get; set; } //nếu ai xóa rồi thì không hiển thị nội dung tn cho người đó
        public string ReceiverDelete { get; set; }
    }
    public class ChatMessageDto
    {
        public string FromUser { get; set; }
        public string ToUser { get; set; }
        public string Message { get; set; }
        public DateTime SentAt { get; set; } = DateTime.UtcNow;
        public string Type { get; set; } = "text"; // text, image, file...
    }

}