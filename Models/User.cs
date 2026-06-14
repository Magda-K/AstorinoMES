using System.ComponentModel.DataAnnotations;

namespace AstorinoMES.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        public string Role { get; set; } = "Operator";

        public string? PreferredRobotIp { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? LastLoginAt { get; set; }
    }

    public class RobotSession
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string RobotIp { get; set; } = string.Empty;
        public string RobotModel { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public DateTime ConnectedAt { get; set; } = DateTime.UtcNow;
        public DateTime? DisconnectedAt { get; set; }
        public User? User { get; set; }
    }
}
