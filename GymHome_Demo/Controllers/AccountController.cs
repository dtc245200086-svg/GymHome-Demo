using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using GymHome_Demo.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace GymHome_Demo.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserService _userService;

        public AccountController(UserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        public IActionResult RegisterFromQr(int? memberId, string? token = null)
        {
            var vm = new Models.RegistrationViewModel();
            // If a short-lived token was provided, validate it and extract memberId
            if (!string.IsNullOrEmpty(token))
            {
                var validated = Services.TokenService.ValidateToken(token);
                if (validated.HasValue)
                {
                    memberId = validated.Value;
                    // Invalidate token after use so it cannot be reused
                    Services.TokenService.InvalidateToken(token);
                }
            }

            if (memberId.HasValue)
            {
                var m = Services.InMemoryRepository.GetById(memberId.Value);
                if (m != null)
                {
                    vm.MemberId = m.Id;
                    vm.FullName = m.FullName;
                    vm.Email = m.Email;
                    vm.Phone = m.Phone;
                    vm.Tier = m.Tier;
                    vm.MembershipDuration = m.MembershipDuration;
                }
            }
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RegisterFromQr(Models.RegistrationViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            // Create a Member record (public-facing customer account)
            var member = new Models.Member
            {
                FullName = vm.FullName,
                Email = vm.Email,
                Phone = vm.Phone,
                Tier = vm.Tier,
                MembershipDuration = vm.MembershipDuration,
                JoinDate = System.DateTime.UtcNow
            };

            Services.InMemoryRepository.Add(member);

            // Create an application user for login (demo - plain text password)
            var created = _userService.AddUser(vm.Username, vm.Password, vm.FullName, "Customer");

            if (created)
            {
                TempData["Message"] = "Tạo tài khoản thành công. Bạn có thể đăng nhập bằng tên đăng nhập vừa tạo (demo).";
            }
            else
            {
                TempData["Message"] = "Tạo thành viên thành công nhưng không thể tạo tài khoản người dùng (tên đăng nhập có thể đã tồn tại).";
            }

            // If user account created, link member record to the application username
            if (created)
            {
                // Find the newly added member (by email and fullname heuristics) — in demo we have reference
                // The Add method returned the member object with assigned Id, but we didn't capture it; search by join date
                var found = Services.InMemoryRepository.GetAll().LastOrDefault(m => m.FullName == member.FullName && m.Email == member.Email && m.JoinDate == member.JoinDate);
                if (found != null)
                {
                    found.AccountUsername = vm.Username;
                    Services.InMemoryRepository.Update(found);
                }
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (User?.Identity?.IsAuthenticated == true)
            {
                // Inform view that user is already logged in
                ViewData["AlreadyLoggedIn"] = true;
                ViewData["LoggedUser"] = User.Identity.Name;
                return View();
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
        {
            if (User?.Identity?.IsAuthenticated == true)
            {
                ModelState.AddModelError(string.Empty, "Bạn đã đăng nhập. Vui lòng đăng xuất trước khi đăng nhập tài khoản khác.");
                return View();
            }

            var principal = await _userService.ValidateCredentialsAsync(username, password);
            if (principal == null)
            {
                ModelState.AddModelError(string.Empty, "Sai tên đăng nhập hoặc mật khẩu.");
                return View();
            }

            await HttpContext.SignInAsync(principal);
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RequestAccess(string reason, string? returnUrl = null)
        {
            // Demo: in real app this would create a ticket or send email to admins
            var user = User?.Identity?.Name ?? "(anonymous)";
            // Log to tempdata for demo visibility
            TempData["Message"] = $"Yêu cầu truy cập đã gửi bởi {user}. Lý do: {reason}";
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }
    }
}
