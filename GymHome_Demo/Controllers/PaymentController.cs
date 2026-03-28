using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Linq;
using GymHome_Demo.Models;
using Microsoft.AspNetCore.SignalR;
using GymHome_Demo.Hubs;
using Microsoft.Extensions.Configuration;
using Stripe;
using Stripe.Checkout;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace GymHome_Demo.Controllers
{
    public class PaymentController : Controller
    {
        private readonly IConfiguration _config;
        private readonly Microsoft.AspNetCore.SignalR.IHubContext<GymHome_Demo.Hubs.PaymentHub> _hub;

        public PaymentController(IConfiguration config, Microsoft.AspNetCore.SignalR.IHubContext<GymHome_Demo.Hubs.PaymentHub> hub)
        {
            _config = config;
            _hub = hub;
            // Configure Stripe API key (set in appsettings or env vars)
            var sk = _config["Stripe:SecretKey"] ?? _config["StripeSecret"];
            if (!string.IsNullOrEmpty(sk)) StripeConfiguration.ApiKey = sk;
        }
        // Public endpoint that a QR scanner will open: /Payment/Pay?memberId=1&packageName=Premium
        [HttpGet]
        public IActionResult Pay(int memberId, string packageName)
        {
            var m = Services.InMemoryRepository.GetById(memberId);
            if (m == null) return NotFound();

            var pkg = Services.PackageService.GetByName(packageName);

            ViewData["Member"] = m;
            ViewData["Package"] = pkg;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmPayment(int memberId, string packageName, decimal amount)
        {
            var m = Services.InMemoryRepository.GetById(memberId);
            if (m == null) return NotFound();

            var payment = new Payment
            {
                MemberId = memberId,
                PackageName = packageName,
                Amount = amount,
                Status = "Completed"
            };
            Services.InMemoryRepository.AddPayment(payment);
            // add to balance and broadcast update
            Services.InMemoryRepository.AddToBalance(payment.Amount);
            var newBal = Services.InMemoryRepository.GetBalance();
            // send notification to connected clients
            _hub.Clients.All.SendAsync("BalanceUpdated", newBal);

            // Activate package (simple demo: sessions depending on package)
            var pkg = Services.PackageService.GetByName(packageName);
            var sessions = pkg?.IsSessionBased == true ? pkg.Sessions : 0;
            Services.InMemoryRepository.ActivatePackage(memberId, packageName, sessions);

            // Add notification for the member
            var notif = new Models.Notification
            {
                MemberId = memberId,
                Message = $"Thanh toán {amount:C0} cho gói {packageName} đã hoàn tất.",
                Type = "Payment"
            };
            Services.InMemoryRepository.AddNotification(notif);
            // broadcast notification
            _hub.Clients.All.SendAsync("NewNotification", new { message = notif.Message, memberId = notif.MemberId, type = notif.Type, createdAt = notif.CreatedAt });

            return RedirectToAction("Success", new { id = payment.Id });
        }

        public IActionResult Success(int id)
        {
            var p = Services.InMemoryRepository.GetAllPayments().FirstOrDefault(x => x.Id == id);
            if (p == null) return NotFound();
            return View(p);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateCheckoutSession(int memberId, string packageName)
        {
            var m = Services.InMemoryRepository.GetById(memberId);
            if (m == null) return NotFound();
            var pkg = Services.PackageService.GetByName(packageName);
            if (pkg == null) return BadRequest("Gói không tồn tại");
            var domain = Request.Scheme + "://" + Request.Host.Value;
            // check stripe key configured
            var sk = _config["Stripe:SecretKey"] ?? _config["StripeSecret"];
            if (string.IsNullOrEmpty(sk) || sk.Contains("your_key") || sk.Contains("replace") )
            {
                // fallback: show internal payment QR so user can confirm payment manually
                var token = Services.TokenService.CreateToken(memberId, TimeSpan.FromMinutes(10), pkg.Name);
                var paymentUrl = Url.Action("PayFromToken", "Payment", new { token }, Request.Scheme);
                ViewData["PaymentUrl"] = paymentUrl;
                ViewData["Member"] = m;
                ViewData["Package"] = pkg;
                ViewData["Warning"] = "Stripe chưa được cấu hình, sử dụng QR thanh toán nội bộ (demo).";
                return View("~/Views/Payment/PayQr.cshtml");
            }
            var options = new SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },
                Mode = "payment",
                LineItems = new List<SessionLineItemOptions>
                {
                    new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            UnitAmount = (long)(pkg.Price * 100m),
                            Currency = "vnd",
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = pkg.Name,
                                Description = pkg.Tier
                            }
                        },
                        Quantity = 1
                    }
                },
                SuccessUrl = domain + Url.Action("StripeSuccess", "Payment") + "?session_id={CHECKOUT_SESSION_ID}",
                CancelUrl = domain + Url.Action("Pay", "Payment", new { memberId = memberId, packageName = packageName }),
                Metadata = new Dictionary<string, string>
                {
                    { "memberId", memberId.ToString() },
                    { "packageName", packageName }
                }
            };

            var service = new SessionService();
            try
            {
                var session = service.Create(options);
                return Redirect(session.Url);
            }
            catch (StripeException ex)
            {
                // fallback to QR payment if Stripe fails
                var token = Services.TokenService.CreateToken(memberId, TimeSpan.FromMinutes(10), pkg.Name);
                var paymentUrl = Url.Action("PayFromToken", "Payment", new { token }, Request.Scheme);
                ViewData["PaymentUrl"] = paymentUrl;
                ViewData["Member"] = m;
                ViewData["Package"] = pkg;
                ViewData["Warning"] = "Lỗi kết nối Stripe, sử dụng QR thanh toán nội bộ (demo).";
                return View("~/Views/Payment/PayQr.cshtml");
            }
        }

        // GET variant for convenience to allow redirect from Profile after creating member
        [HttpGet]
        public IActionResult CreateCheckoutSessionGet(int memberId, string packageName)
        {
            var m = Services.InMemoryRepository.GetById(memberId);
            if (m == null) return NotFound();
            var pkg = Services.PackageService.GetByName(packageName);
            if (pkg == null) return BadRequest("Gói không tồn tại");
            var domain = Request.Scheme + "://" + Request.Host.Value;
            var sk = _config["Stripe:SecretKey"] ?? _config["StripeSecret"];
            if (string.IsNullOrEmpty(sk) || sk.Contains("your_key") || sk.Contains("replace"))
            {
                var token = Services.TokenService.CreateToken(memberId, TimeSpan.FromMinutes(10), pkg.Name);
                var paymentUrl = Url.Action("PayFromToken", "Payment", new { token }, Request.Scheme);
                ViewData["PaymentUrl"] = paymentUrl;
                ViewData["Member"] = m;
                ViewData["Package"] = pkg;
                ViewData["Warning"] = "Stripe chưa được cấu hình, sử dụng QR thanh toán nội bộ (demo).";
                return View("~/Views/Payment/PayQr.cshtml");
            }
            var options = new SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },
                Mode = "payment",
                LineItems = new List<SessionLineItemOptions>
                {
                    new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            UnitAmount = (long)(pkg.Price * 100m),
                            Currency = "vnd",
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = pkg.Name,
                                Description = pkg.Tier
                            }
                        },
                        Quantity = 1
                    }
                },
                SuccessUrl = domain + Url.Action("StripeSuccess", "Payment") + "?session_id={CHECKOUT_SESSION_ID}",
                CancelUrl = domain + Url.Action("Pay", "Payment", new { memberId = memberId, packageName = packageName }),
                Metadata = new Dictionary<string, string>
                {
                    { "memberId", memberId.ToString() },
                    { "packageName", packageName }
                }
            };

            var service = new SessionService();
            try
            {
                var session = service.Create(options);
                return Redirect(session.Url);
            }
            catch (StripeException ex)
            {
                var token = Services.TokenService.CreateToken(memberId, TimeSpan.FromMinutes(10), pkg.Name);
                var paymentUrl = Url.Action("PayFromToken", "Payment", new { token }, Request.Scheme);
                ViewData["PaymentUrl"] = paymentUrl;
                ViewData["Member"] = m;
                ViewData["Package"] = pkg;
                ViewData["Warning"] = "Lỗi kết nối Stripe, sử dụng QR thanh toán nội bộ (demo).";
                return View("~/Views/Payment/PayQr.cshtml");
            }
        }

        // Called after checkout redirection (optional - webhook is authoritative)
        [HttpGet]
        public IActionResult StripeSuccess(string session_id)
        {
            // Show a friendly message; actual payment handling is done via webhook
            ViewData["SessionId"] = session_id;
            return View();
        }

        [HttpPost]
        [Route("/payment/webhook")]
        public async Task<IActionResult> StripeWebhook()
        {
            var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
            var sigHeader = Request.Headers["Stripe-Signature"].FirstOrDefault();
            var webhookSecret = _config["Stripe:WebhookSecret"] ?? _config["StripeWebhookSecret"];

            try
            {
                Event stripeEvent;
                if (!string.IsNullOrEmpty(webhookSecret) && !string.IsNullOrEmpty(sigHeader))
                {
                    stripeEvent = EventUtility.ConstructEvent(json, sigHeader, webhookSecret);
                }
                else
                {
                    stripeEvent = EventUtility.ParseEvent(json);
                }

                if (stripeEvent.Type == "checkout.session.completed")
                {
                    var session = stripeEvent.Data.Object as Stripe.Checkout.Session;
                    if (session != null)
                    {
                        var memberIdStr = session.Metadata.ContainsKey("memberId") ? session.Metadata["memberId"] : null;
                        var packageName = session.Metadata.ContainsKey("packageName") ? session.Metadata["packageName"] : null;
                        if (int.TryParse(memberIdStr, out var memberId) && !string.IsNullOrEmpty(packageName))
                        {
                            var amount = session.AmountTotal.HasValue ? session.AmountTotal.Value / 100m : 0m;
                            var payment = new Models.Payment
                            {
                                MemberId = memberId,
                                PackageName = packageName,
                                Amount = amount,
                                Status = "Completed",
                                CreatedAt = System.DateTime.UtcNow
                            };
                            Services.InMemoryRepository.AddPayment(payment);
                            Services.InMemoryRepository.AddToBalance(payment.Amount);
                            var newBal = Services.InMemoryRepository.GetBalance();
                            // broadcast balance update and notification
                            _hub.Clients.All.SendAsync("BalanceUpdated", newBal);
                            var pkg = Services.PackageService.GetByName(packageName);
                            var sessions = pkg?.IsSessionBased == true ? pkg.Sessions : 0;
                            Services.InMemoryRepository.ActivatePackage(memberId, packageName, sessions);
                            var notif = new Models.Notification
                            {
                                MemberId = memberId,
                                Message = $"Thanh toán {amount:C0} cho gói {packageName} (Stripe) đã hoàn tất.",
                                Type = "Payment"
                            };
                            Services.InMemoryRepository.AddNotification(notif);
                            _hub.Clients.All.SendAsync("NewNotification", new { message = notif.Message, memberId = notif.MemberId, type = notif.Type, createdAt = notif.CreatedAt });
                        }
                    }
                }

                return Ok();
            }
            catch (StripeException ex)
            {
                // log
                return BadRequest();
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult PayFromToken(string token)
        {
            var vp = Services.TokenService.ValidateTokenWithPayload(token);
            if (vp.MemberId == null) return Content("Token không hợp lệ hoặc đã hết hạn.");
            var m = Services.InMemoryRepository.GetById(vp.MemberId.Value);
            if (m == null) return NotFound();
            var pkgName = vp.Payload ?? string.Empty;
            var pkg = Services.PackageService.GetByName(pkgName);
            // Invalidate token after use
            Services.TokenService.InvalidateToken(token);
            ViewData["Member"] = m;
            ViewData["Package"] = pkg;
            return View("Pay");
        }
    }
}
