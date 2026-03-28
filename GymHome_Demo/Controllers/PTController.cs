using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GymHome_Demo.Services;

namespace GymHome_Demo.Controllers
{
    [Authorize(Roles = "PT")]
    public class PTController : Controller
    {
        public IActionResult Index()
        {
            // For demo, PT can see all members as their clients list
            var members = InMemoryRepository.GetAll();
            return View(members);
        }

        public IActionResult Schedule()
        {
            var user = User?.Identity?.Name ?? string.Empty;
            var schedule = Services.BookingService.GetByPt(user).Select(b => new { Id = b.Id, Date = b.StartAt.ToString("yyyy-MM-dd"), Time = b.StartAt.ToString("HH:mm"), Client = Services.InMemoryRepository.GetById(b.MemberId)?.FullName ?? "", Confirmed = b.Confirmed });
            return View(schedule);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmSession(int bookingId)
        {
            var ok = Services.BookingService.Confirm(bookingId);
            TempData["Message"] = ok ? "Đã xác nhận buổi. Số buổi còn lại đã được cập nhật (nếu có)." : "Không thể xác nhận buổi (đã xác nhận hoặc không tồn tại).";
            return RedirectToAction(nameof(Schedule));
        }
    }
}
