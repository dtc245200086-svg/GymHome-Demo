using System;

namespace GymHome_Demo.Models
{
    public class Booking
    {
        public int Id { get; set; }
        public int MemberId { get; set; }
        public string PtUsername { get; set; } = string.Empty;
        public DateTime StartAt { get; set; }
        public bool Confirmed { get; set; } = false;
        public string Note { get; set; } = string.Empty;
    }
}
