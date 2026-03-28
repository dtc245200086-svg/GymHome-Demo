using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;

namespace GymHome_Demo.Controllers
{
    [Authorize]
    public class TrainersController : Controller
    {
        public IActionResult Index()
        {
            var trainers = new List<(string Name, string Bio)>
            {
                ("Nguyen PT", "Chuyên giảm mỡ, tăng cơ"),
                ("Tran PT", "Đào tạo sức bền và HIIT"),
                ("Le PT", "Huấn luyện thể hình tổng quát")
            };
            return View(trainers);
        }
    }
}
