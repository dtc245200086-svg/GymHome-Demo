using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace GymHome_Demo.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly GymHome_Demo.Services.UserService _userService;

        public ProfileController(GymHome_Demo.Services.UserService userService)
        {
            _userService = userService;
        }
        public IActionResult Index()
        {
            var name = User.Identity?.Name ?? "";
            var displayName = User.Claims.FirstOrDefault(c => c.Type == "DisplayName")?.Value ?? name;
            ViewData["DisplayName"] = displayName;
            ViewData["Username"] = name;
            ViewData["Roles"] = string.Join(", ", User.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value));
            // attempt to find linked member for avatar/payment
            var member = Services.InMemoryRepository.GetByAccountUsername(name);
            if (member != null)
            {
                ViewData["Avatar"] = string.IsNullOrEmpty(member.AvatarUrl) ? "/images/gym-promo.svg" : member.AvatarUrl;
                ViewData["MemberId"] = member.Id;
            }
            // provide PT list for booking
            var pts = _userService.GetAll().Where(u => u.Role == "PT").ToList();
            ViewData["PTs"] = pts;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadAvatar(IFormFile avatar)
        {
            if (avatar == null || avatar.Length == 0) { TempData["Message"] = "Không có file được chọn."; return RedirectToAction(nameof(Index)); }
            // validate file size and type
            var maxBytes = 2 * 1024 * 1024; // 2MB
            if (avatar.Length > maxBytes)
            {
                if (Request.Headers.ContainsKey("X-Requested-With") || Request.Headers["Accept"].ToString().Contains("application/json"))
                    return Json(new { success = false, message = "File quá lớn (tối đa 2MB)." });
                TempData["Message"] = "File quá lớn (tối đa 2MB).";
                return RedirectToAction(nameof(Index));
            }
            if (!avatar.ContentType.StartsWith("image/"))
            {
                if (Request.Headers.ContainsKey("X-Requested-With") || Request.Headers["Accept"].ToString().Contains("application/json"))
                    return Json(new { success = false, message = "File không phải ảnh." });
                TempData["Message"] = "File không phải ảnh.";
                return RedirectToAction(nameof(Index));
            }
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username)) return RedirectToAction("Login", "Account");

            var member = Services.InMemoryRepository.GetByAccountUsername(username);
            if (member == null) { TempData["Message"] = "Không tìm thấy hồ sơ thành viên liên kết."; return RedirectToAction(nameof(Index)); }

            var uploads = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "avatars");
            if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);
            var ext = Path.GetExtension(avatar.FileName);
            var fileName = $"member_{member.Id}{ext}";
            var filePath = Path.Combine(uploads, fileName);
            using (var stream = System.IO.File.Create(filePath))
            {
                await avatar.CopyToAsync(stream);
            }
            member.AvatarUrl = "/uploads/avatars/" + fileName;
            Services.InMemoryRepository.Update(member);
            // If AJAX (fetch) request, return JSON with new avatar url
            var accept = Request.Headers["Accept"].ToString();
            if (Request.Headers.ContainsKey("X-Requested-With") || accept.Contains("application/json"))
            {
                return Json(new { success = true, avatarUrl = member.AvatarUrl });
            }

            TempData["Message"] = "Ảnh đại diện đã được cập nhật.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RegisterPackage(string packageName)
        {
            if (!User.Identity.IsAuthenticated) return RedirectToAction("Login", "Account");

            var pkg = Services.PackageService.GetByName(packageName);
            if (pkg == null)
            {
                TempData["Message"] = "Gói không tồn tại.";
                return RedirectToAction(nameof(Index));
            }

            // Create a Member record for this user (demo) and activate package
            var username = User.Identity.Name ?? "";
            var display = User.Claims.FirstOrDefault(c => c.Type == "DisplayName")?.Value ?? username;

            var member = new Models.Member
            {
                FullName = display,
                Email = "",
                Phone = "",
                Tier = pkg.Tier,
                MembershipDuration = pkg.Duration ?? "Month",
                PackageName = pkg.Name,
                SessionsRemaining = pkg.IsSessionBased ? pkg.Sessions : 0,
                JoinDate = System.DateTime.UtcNow,
                AccountUsername = username
            };

            var added = Services.InMemoryRepository.Add(member);
            // create a short-lived token that encodes packageName so QR links to PayFromToken
            var token = Services.TokenService.CreateToken(added.Id, TimeSpan.FromMinutes(10), pkg.Name);
            var paymentUrl = Url.Action("PayFromToken", "Payment", new { token }, Request.Scheme);
            ViewData["PaymentUrl"] = paymentUrl;
            ViewData["Member"] = added;
            ViewData["Package"] = pkg;
            return View("~/Views/Payment/PayQr.cshtml");
        }
    }
}
