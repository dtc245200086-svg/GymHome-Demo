using System;
using System.Collections.Generic;
using System.Linq;
using GymHome_Demo.Models;

namespace GymHome_Demo.Services
{
    public static class BookingService
    {
        private static readonly List<Booking> _bookings = new();
        private static int _nextId = 1;
        private static readonly object _lock = new();

        public static Booking Add(Booking b)
        {
            lock (_lock)
            {
                b.Id = _nextId++;
                _bookings.Add(b);
                return b;
            }
        }

        public static IEnumerable<Booking> GetAll() => _bookings.ToList();

        public static IEnumerable<Booking> GetByPt(string ptUsername) => _bookings.Where(b => b.PtUsername == ptUsername).ToList();

        public static Booking? GetById(int id) => _bookings.FirstOrDefault(b => b.Id == id);

        public static bool Confirm(int id)
        {
            lock (_lock)
            {
                var b = _bookings.FirstOrDefault(x => x.Id == id);
                if (b == null) return false;
                if (b.Confirmed) return false;
                b.Confirmed = true;

                // Deduct session if applicable
                var m = InMemoryRepository.GetById(b.MemberId);
                if (m != null && m.SessionsRemaining > 0)
                {
                    m.SessionsRemaining -= 1;
                    InMemoryRepository.Update(m);
                }

                return true;
            }
        }
    }
}
