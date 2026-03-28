using Microsoft.AspNetCore.Mvc;

namespace GymHome_Demo.Controllers
{
    public class NotificationsController : Controller
    {
        public IActionResult Index(int? memberId)
        {
            var list = Services.InMemoryRepository.GetNotificationsForMember(memberId);
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult MarkRead(int id)
        {
            Services.InMemoryRepository.MarkNotificationRead(id);
            return RedirectToAction("Index");
        }
    }
}
