using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using AstorinoMES.Data;
using AstorinoMES.Models;
using AstorinoMES.Services;
using AstorinoMES.Hubs;
using Microsoft.EntityFrameworkCore;

namespace AstorinoMES.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly MesService _mes;
        private readonly AppDbContext _db;
        private readonly IHubContext<RobotHub> _hub;
        private readonly ILogger<HomeController> _logger;

        public HomeController(MesService mes, AppDbContext db, IHubContext<RobotHub> hub, ILogger<HomeController> logger)
        {
            _mes = mes;
            _db = db;
            _hub = hub;
            _logger = logger;
        }

        // GET /
        public async Task<IActionResult> Index()
        {
            var vm = new DashboardViewModel
            {
                IsRobotConnected = _mes.IsConnected,
                RobotInfo = await _mes.GetRobotInfoAsync(),
                Stats = _mes.IsConnected ? await _mes.GetStatsAsync() : null
            };
            return View(vm);
        }

        // GET /Home/Connect
        public async Task<IActionResult> Connect()
        {
            var ports = await _mes.GetAvailablePortsAsync();
            ViewBag.Ports = ports;
            return View(new ConnectRobotViewModel());
        }

        // POST /Home/Connect
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Connect(ConnectRobotViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Ports = await _mes.GetAvailablePortsAsync();
                return View(model);
            }

            var (success, message) = await _mes.ConnectAsync(model.Port, model.BaudRate);

            if (success)
            {
                // Zapisz sesję w bazie
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var info = await _mes.GetRobotInfoAsync();

                _db.RobotSessions.Add(new RobotSession
                {
                    UserId = userId,
                    RobotIp = info?.IpAddress ?? "N/A",
                    RobotModel = info?.Model ?? "N/A",
                    SerialNumber = info?.SerialNumber ?? "N/A",
                    ConnectedAt = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();

                TempData["Success"] = $"Połączono z robotem! {message}";
                await _hub.Clients.All.SendAsync("ConnectionStatus", true);
                return RedirectToAction("Index");
            }

            TempData["Error"] = $"Nie udało się połączyć: {message}";
            return RedirectToAction("Index");
        }

        // POST /Home/Disconnect
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Disconnect()
        {
            var (success, message) = await _mes.DisconnectAsync();

            if (success)
            {
                // Zamknij ostatnią sesję
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var session = await _db.RobotSessions
                    .Where(s => s.UserId == userId && s.DisconnectedAt == null)
                    .OrderByDescending(s => s.ConnectedAt)
                    .FirstOrDefaultAsync();

                if (session != null)
                {
                    session.DisconnectedAt = DateTime.UtcNow;
                    await _db.SaveChangesAsync();
                }

                await _hub.Clients.All.SendAsync("ConnectionStatus", false);
                TempData["Success"] = "Rozłączono od robota.";
            }
            else
            {
                TempData["Error"] = $"Błąd rozłączenia: {message}";
            }

            return RedirectToAction("Index");
        }

        // GET /Home/Stats (AJAX endpoint)
        [HttpGet]
        public async Task<IActionResult> Stats()
        {
            if (!_mes.IsConnected)
                return Json(new { connected = false });

            var stats = await _mes.GetStatsAsync();
            return Json(new { connected = true, data = stats });
        }
    }
}
