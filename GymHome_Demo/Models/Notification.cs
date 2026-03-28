using System;

namespace GymHome_Demo.Models
{
    public class Notification
    {
        public int Id { get; set; }
        public int? MemberId { get; set; } // null for system-wide
        public string Message { get; set; } = string.Empty;
        public string Type { get; set; } = "Info"; // Info, Payment, System
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsRead { get; set; } = false;
    }
}
