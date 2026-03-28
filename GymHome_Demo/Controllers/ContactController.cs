using Microsoft.AspNetCore.Mvc;

namespace GymHome_Demo.Controllers
{
    public class ContactController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Send(string name, string email, string message)
        {
            TempData["Message"] = "Cảm ơn, chúng tôi đã nhận được thông tin liên hệ của bạn (demo).";
            return RedirectToAction(nameof(Index));
        }
    }
}
