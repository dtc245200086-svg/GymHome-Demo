using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace GymHome_Demo.Services
{
    public class UserService
    {
        public class AppUser
        {
            public string Username { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty; // demo only
            public string Role { get; set; } = string.Empty;
            public string DisplayName { get; set; } = string.Empty;
            public string AvatarUrl { get; set; } = string.Empty;
            public string Bio { get; set; } = string.Empty;
            public double Rating { get; set; } = 0.0;
        }

        private readonly List<AppUser> _users = new()
        {
            new AppUser { Username = "admin", Password = "admin", Role = "Admin", DisplayName = "Admin User" },
            new AppUser { Username = "pt", Password = "pt", Role = "PT", DisplayName = "Personal Trainer", Bio = "Chuyên đào tạo thể hình, giảm mỡ, tăng cơ.", Rating = 4.8 },
            new AppUser { Username = "reception", Password = "reception", Role = "Receptionist", DisplayName = "Receptionist" },
            new AppUser { Username = "customer", Password = "customer", Role = "Customer", DisplayName = "Khách hàng" }
        };

        public Task<ClaimsPrincipal?> ValidateCredentialsAsync(string username, string password)
        {
            var u = _users.FirstOrDefault(x => x.Username == username && x.Password == password);
            if (u == null) return Task.FromResult<ClaimsPrincipal?>(null);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, u.Username),
                new Claim("DisplayName", u.DisplayName),
                new Claim(ClaimTypes.Role, u.Role)
            };

            var identity = new ClaimsIdentity(claims, "Cookies");
            var principal = new ClaimsPrincipal(identity);
            return Task.FromResult<ClaimsPrincipal?>(principal);
        }

        public IEnumerable<AppUser> GetAll() => _users.Select(u => new AppUser { Username = u.Username, Role = u.Role, DisplayName = u.DisplayName });

        public AppUser? GetByUsername(string username) => _users.FirstOrDefault(u => u.Username == username);

        public bool UpdateAvatar(string username, string avatarUrl)
        {
            var u = _users.FirstOrDefault(x => x.Username == username);
            if (u == null) return false;
            u.AvatarUrl = avatarUrl;
            return true;
        }

        public bool UpdateRole(string username, string role)
        {
            var u = _users.FirstOrDefault(x => x.Username == username);
            if (u == null) return false;
            u.Role = role;
            return true;
        }

        public bool AddUser(string username, string password, string displayName, string role = "Customer")
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)) return false;
            if (_users.Any(u => u.Username == username)) return false; // already exists

            _users.Add(new AppUser { Username = username, Password = password, DisplayName = displayName, Role = role });
            return true;
        }
    }
}
