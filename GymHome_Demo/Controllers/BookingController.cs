using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymHome_Demo.Controllers
{
    [Authorize]
    public class BookingController : Controller
    {
        public IActionResult Index()
        {
            var bookings = Services.BookingService.GetAll();
            return View(bookings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(int memberId, string ptUsername, DateTime startAt, string note)
        {
            var b = new Models.Booking { MemberId = memberId, PtUsername = ptUsername, StartAt = startAt, Note = note };
            Services.BookingService.Add(b);
            TempData["Message"] = "Yêu cầu booking đã được gửi (demo).";
            return RedirectToAction(nameof(Index));
        }
    }
}
