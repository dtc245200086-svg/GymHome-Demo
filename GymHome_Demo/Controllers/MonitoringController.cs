using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymHome_Demo.Controllers
{
    [Authorize(Roles = "Admin,Receptionist")]
    public class MonitoringController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public IActionResult GetOccupancy()
        {
            var data = Services.OccupancyService.GetAll();
            return Json(data);
        }
    }
}
