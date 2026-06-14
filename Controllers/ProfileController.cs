using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using AstorinoMES.Data;
using AstorinoMES.Models;
using AstorinoMES.Services;
using Microsoft.EntityFrameworkCore;

namespace AstorinoMES.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly AppDbContext _db;
        private readonly MesService _mes;

        public ProfileController(AppDbContext db, MesService mes)
        {
            _db = db;
            _mes = mes;
        }

        // GET /Profile
        public async Task<IActionResult> Index()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _db.Users.FindAsync(userId);
            if (user == null) return NotFound();

            var vm = new ProfileViewModel
            {
                User = user,
                IsRobotConnected = _mes.IsConnected,
                ConnectedRobot = await _mes.GetRobotInfoAsync()
            };

            return View(vm);
        }

        // GET /Profile/ChangePassword
        public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

        // POST /Profile/ChangePassword
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _db.Users.FindAsync(userId);
            if (user == null) return NotFound();

            if (!BCrypt.Net.BCrypt.Verify(model.CurrentPassword, user.PasswordHash))
            {
                ModelState.AddModelError("CurrentPassword", "Aktualne hasło jest nieprawidłowe");
                return View(model);
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Hasło zostało zmienione pomyślnie.";
            return RedirectToAction("Index");
        }

        // GET /Profile/Sessions
        public async Task<IActionResult> Sessions()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var sessions = await _db.RobotSessions
                .Where(s => s.UserId == userId)
                .OrderByDescending(s => s.ConnectedAt)
                .Take(20)
                .ToListAsync();
            return View(sessions);
        }
    }
}
