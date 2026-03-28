using System;

namespace GymHome_Demo.Models
{
    public class Payment
    {
        public int Id { get; set; }
        public int MemberId { get; set; }
        public string PackageName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Status { get; set; } = "Pending"; // Pending, Completed, Failed
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
