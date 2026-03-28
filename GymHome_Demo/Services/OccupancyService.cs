using System.Collections.Concurrent;
using System.Collections.Generic;

namespace GymHome_Demo.Services
{
    public static class OccupancyService
    {
        private static readonly ConcurrentDictionary<string, int> _counts = new();

        public static IReadOnlyDictionary<string, int> GetAll()
        {
            return new Dictionary<string, int>(_counts);
        }

        public static int Get(string area)
        {
            _counts.TryGetValue(area ?? "Gym", out var v);
            return v;
        }

        public static void Increment(string area)
        {
            area ??= "Gym";
            _counts.AddOrUpdate(area, 1, (_, old) => old + 1);
        }

        public static void Decrement(string area)
        {
            area ??= "Gym";
            _counts.AddOrUpdate(area, 0, (_, old) => old > 0 ? old - 1 : 0);
        }
    }
}
