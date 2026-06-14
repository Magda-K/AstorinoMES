using Microsoft.EntityFrameworkCore;

namespace AstorinoMES.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Models.User> Users => Set<Models.User>();
        public DbSet<Models.RobotSession> RobotSessions => Set<Models.RobotSession>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // Seed admin user
            modelBuilder.Entity<Models.User>().HasData(new Models.User
            {
                Id = 1,
                Username = "admin",
                Email = "admin@astorino.local",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                Role = "Admin",
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
        }
    }
}
