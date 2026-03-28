using System.Collections.Generic;

namespace GymHome_Demo.Services
{
    public class MembershipPackage
    {
        public string Name { get; set; } = string.Empty;
        public bool IsSessionBased { get; set; }
        public int Sessions { get; set; }
        public string Tier { get; set; } = "Standard"; // Standard/Premium/VIP
        public string Duration { get; set; } = "Month"; // Day/Week/Month/Year
        public decimal Price { get; set; } = 0m;
    }

    public static class PackageService
    {
        private static readonly List<MembershipPackage> _packages = new()
        {
            new MembershipPackage { Name = "Standard Month", IsSessionBased = false, Sessions = 0, Tier = "Standard", Duration = "Month", Price = 500000m },
            new MembershipPackage { Name = "Premium 6 Months", IsSessionBased = false, Sessions = 0, Tier = "Premium", Duration = "Month", Price = 2500000m },
            new MembershipPackage { Name = "VIP Year", IsSessionBased = false, Sessions = 0, Tier = "VIP", Duration = "Year", Price = 4500000m },
            new MembershipPackage { Name = "PT 10 Sessions", IsSessionBased = true, Sessions = 10, Tier = "Standard", Duration = "", Price = 3000000m }
        };

        public static IEnumerable<MembershipPackage> GetAll() => _packages;

        public static MembershipPackage? GetByName(string name) => _packages.Find(p => p.Name == name);

        public static bool Add(MembershipPackage pkg)
        {
            if (pkg == null) return false;
            if (_packages.Exists(p => p.Name == pkg.Name)) return false;
            _packages.Add(pkg);
            return true;
        }

        public static bool Update(string name, MembershipPackage pkg)
        {
            var idx = _packages.FindIndex(p => p.Name == name);
            if (idx < 0) return false;
            // ensure name uniqueness if changed
            if (pkg.Name != name && _packages.Exists(p => p.Name == pkg.Name)) return false;
            _packages[idx] = pkg;
            return true;
        }

        public static bool Remove(string name)
        {
            return _packages.RemoveAll(p => p.Name == name) > 0;
        }
    }
}
