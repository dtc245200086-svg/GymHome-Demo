using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymHome_Demo.Controllers
{
    [Authorize(Roles = "Admin,Receptionist")]
    public class DeviceController : Controller
    {
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult OpenLock()
        {
            // Demo: would send command to hardware. Here just return success JSON.
            return Json(new { success = true, message = "Lệnh mở khoá đã gửi (demo)." });
        }

        [HttpGet]
        public IActionResult Status()
        {
            // Demo device status
            return Json(new { connected = true, lastSeen = System.DateTime.UtcNow });
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult CheckAccess(string token)
        {
            // Validate token and return basic member info and allowed floors based on Tier
            var memberId = Services.TokenService.ValidateToken(token);
            if (memberId == null) return Json(new { success = false, message = "Token không hợp lệ hoặc đã hết hạn." });

            var m = Services.InMemoryRepository.GetById(memberId.Value);
            if (m == null) return Json(new { success = false, message = "Thành viên không tồn tại." });

            // Determine allowed floors/areas based on Tier
            var allowed = new List<string> { "Gym" };
            if (m.Tier == "VIP") { allowed.Add("Tầng 4"); allowed.Add("Tầng 5"); }
            if (m.Tier == "Premium") { allowed.Add("Tầng 4"); }

            // If the caller accepts HTML (e.g. scanned via browser), render a simple result page
            var accept = Request.Headers["Accept"].ToString();
            if (accept != null && accept.Contains("text/html"))
            {
                ViewData["Success"] = true;
                ViewData["Name"] = m.FullName;
                ViewData["MemberId"] = m.Id;
                ViewData["AllowedAreas"] = allowed;
                ViewData["Package"] = m.PackageName;
                ViewData["SessionsRemaining"] = m.SessionsRemaining;
                return View("CheckAccessResult");
            }

            return Json(new
            {
                success = true,
                memberId = m.Id,
                name = m.FullName,
                package = m.PackageName,
                sessionsRemaining = m.SessionsRemaining,
                allowedAreas = allowed
            });
        }
    }
}
