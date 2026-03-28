using System;

namespace GymHome_Demo.Models
{
    public class Checkin
    {
        public int Id { get; set; }
        public int MemberId { get; set; }
        public DateTime CheckinAt { get; set; } = DateTime.UtcNow;
        public DateTime? CheckoutAt { get; set; }
        public string Area { get; set; } = "Gym";
    }
}
