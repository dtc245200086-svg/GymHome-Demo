using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using GymHome_Demo.Models;
using GymHome_Demo.Services;

namespace GymHome_Demo.Controllers
{
    [Authorize(Roles = "Admin,Receptionist,PT")]
    public class MembersController : Controller
    {
        public IActionResult Index()
        {
            var members = InMemoryRepository.GetAll();
            return View(members);
        }

        public IActionResult Details(int id)
        {
            var m = InMemoryRepository.GetById(id);
            if (m == null) return NotFound();
            return View(m);
        }

        // QR for access: show QR that devices scan to validate identity/permissions at the door
        public IActionResult QR(int id)
        {
            var m = InMemoryRepository.GetById(id);
            if (m == null) return NotFound();
            // View will call ApiGenerateAccessQr to obtain a short-lived token and show access URL
            return View("QR", m);
        }

        public IActionResult Create()
        {
            return View(new Member());
        }

        // Generate short-lived access token and redirect to QR view showing link
        public IActionResult GenerateAccessQr(int id)
        {
            var m = InMemoryRepository.GetById(id);
            if (m == null) return NotFound();
            var token = Services.TokenService.CreateToken(id, TimeSpan.FromSeconds(60));
            // Build a URL that devices will call to validate access
            var accessUrl = Url.Action("CheckAccess", "Device", new { token }, Request.Scheme);
            // Provide the QR data directly to the QR view
            TempData["GeneratedQrUrl"] = accessUrl;
            return RedirectToAction("QR", new { id });
        }

        // API endpoint to create a short-lived access token (returns JSON) - used by client-side auto-refresh
        [HttpGet]
        public IActionResult ApiGenerateAccessQr(int id)
        {
            var m = InMemoryRepository.GetById(id);
            if (m == null) return NotFound();
            var token = Services.TokenService.CreateToken(id, TimeSpan.FromSeconds(60));
            var accessUrl = Url.Action("CheckAccess", "Device", new { token }, Request.Scheme);
            return Json(new { accessUrl });
        }

        // NOTE: registration/payment QR generation is handled elsewhere (customer UI). This controller only exposes access QR for door check-in.

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Member member)
        {
            if (!ModelState.IsValid) return View(member);
            InMemoryRepository.Add(member);
            TempData["Message"] = "Thành viên đã được thêm.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Edit(int id)
        {
            var m = InMemoryRepository.GetById(id);
            if (m == null) return NotFound();
            return View(m);
        }

        // Activate a package for a member (Admin/Receptionist)
        public IActionResult ActivatePackage(int id)
        {
            var m = InMemoryRepository.GetById(id);
            if (m == null) return NotFound();
            ViewData["Packages"] = Services.PackageService.GetAll();
            return View(m);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ActivatePackage(int id, string packageName)
        {
            var pkg = Services.PackageService.GetByName(packageName);
            if (pkg == null) return RedirectToAction(nameof(Index));
            var sessions = pkg.IsSessionBased ? pkg.Sessions : 0;
            InMemoryRepository.ActivatePackage(id, pkg.Name, sessions);
            TempData["Message"] = $"Kích hoạt gói {pkg.Name} cho thành viên ID {id} (demo).";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public IActionResult Edit(Member member)
        {
            if (!ModelState.IsValid) return View(member);
            InMemoryRepository.Update(member);
            TempData["Message"] = "Cập nhật thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public IActionResult Delete(int id)
        {
            InMemoryRepository.Remove(id);
            TempData["Message"] = "Thành viên đã bị xóa.";
            return RedirectToAction(nameof(Index));
        }
    }
}
