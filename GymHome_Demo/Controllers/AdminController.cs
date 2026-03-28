using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymHome_Demo.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly GymHome_Demo.Services.UserService _userService;

        public AdminController(GymHome_Demo.Services.UserService userService)
        {
            _userService = userService;
        }

        public IActionResult Index()
        {
            return View();
        }

        // demo report data
        public IActionResult Reports()
        {
            var reports = new[] {
                new { Name = "Doanh thu tháng", Value = "150,000,000 VND" },
                new { Name = "Số thành viên mới", Value = "24" }
            };
            return View(reports);
        }

        // Export simple CSV report for packages (demo)
        public IActionResult ReportsCsv()
        {
            var packages = Services.PackageService.GetAll();
            var members = Services.InMemoryRepository.GetAll();

            var lines = new System.Text.StringBuilder();
            lines.AppendLine("Package,MembersCount,Price,Revenue");
            foreach(var p in packages)
            {
                var count = members.Count(m => m.PackageName == p.Name);
                var revenue = count * p.Price;
                lines.AppendLine($"\"{p.Name}\",{count},{p.Price},{revenue}");
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(lines.ToString());
            return File(bytes, "text/csv", "package-report.csv");
        }

        // Manage demo users and roles
        public IActionResult Users()
        {
            var users = _userService.GetAll();
            return View(users);
        }

        public IActionResult CreateUser()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(string Username, string Password, string DisplayName, string Role)
        {
            if (string.IsNullOrEmpty(Username) || string.IsNullOrEmpty(Password))
            {
                TempData["Message"] = "Username và Password là bắt buộc.";
                return View();
            }
            var created = _userService.AddUser(Username, Password, DisplayName, Role);
            if (!created)
            {
                TempData["Message"] = "Không thể tạo người dùng (có thể đã tồn tại).";
                return View();
            }

            // handle optional avatar upload from form
            var file = Request.Form.Files.FirstOrDefault();
            if (file != null && file.Length > 0)
            {
                var uploads = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "avatars");
                if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);
                var ext = Path.GetExtension(file.FileName);
                var fileName = $"user_{Username}{ext}";
                var filePath = Path.Combine(uploads, fileName);
                using (var stream = System.IO.File.Create(filePath))
                {
                    await file.CopyToAsync(stream);
                }
                _userService.UpdateAvatar(Username, "/uploads/avatars/" + fileName);
            }

            TempData["Message"] = "Tạo người dùng thành công (demo).";
            return RedirectToAction(nameof(Users));
        }

        // Package management
        public IActionResult Packages()
        {
            var packages = Services.PackageService.GetAll();
            return View(packages);
        }

        public IActionResult CreatePackage()
        {
            return View(new Services.MembershipPackage());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreatePackage(Services.MembershipPackage pkg)
        {
            if (!ModelState.IsValid) return View(pkg);
            var ok = Services.PackageService.Add(pkg);
            TempData["Message"] = ok ? "Tạo gói thành công (demo)." : "Không thể tạo gói (có thể đã tồn tại).";
            return RedirectToAction(nameof(Packages));
        }

        public IActionResult EditPackage(string name)
        {
            var p = Services.PackageService.GetByName(name);
            if (p == null) return NotFound();
            return View(p);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditPackage(string originalName, Services.MembershipPackage pkg)
        {
            if (!ModelState.IsValid) return View(pkg);
            var ok = Services.PackageService.Update(originalName, pkg);
            TempData["Message"] = ok ? "Cập nhật gói thành công (demo)." : "Không thể cập nhật gói (trùng tên?).";
            return RedirectToAction(nameof(Packages));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeletePackage(string name)
        {
            var ok = Services.PackageService.Remove(name);
            TempData["Message"] = ok ? "Xóa gói thành công (demo)." : "Không thể xóa gói.";
            return RedirectToAction(nameof(Packages));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateRole(string username, string role)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(role)) return RedirectToAction(nameof(Users));
            _userService.UpdateRole(username, role);
            TempData["Message"] = "Cập nhật vai trò thành công (demo).";
            return RedirectToAction(nameof(Users));
        }
    }
}
