using System.Collections.Generic;
using System.Linq;
using GymHome_Demo.Models;

namespace GymHome_Demo.Services
{
    public static class CheckinService
    {
        private static readonly List<Checkin> _list = new();
        private static int _nextId = 1;
        private static readonly object _lock = new();

        public static Checkin Add(Checkin c)
        {
            lock (_lock)
            {
                c.Id = _nextId++;
                _list.Add(c);
                return c;
            }
        }

        public static IEnumerable<Checkin> GetAll() => _list.ToList();

        public static Checkin? GetById(int id) => _list.FirstOrDefault(x => x.Id == id);

        public static bool Checkout(int id)
        {
            lock (_lock)
            {
                var c = _list.FirstOrDefault(x => x.Id == id);
                if (c == null || c.CheckoutAt != null) return false;
                c.CheckoutAt = System.DateTime.UtcNow;
                return true;
            }
        }
    }
}
