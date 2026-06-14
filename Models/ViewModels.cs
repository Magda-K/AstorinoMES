using System.ComponentModel.DataAnnotations;

namespace AstorinoMES.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Nazwa użytkownika jest wymagana")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Hasło jest wymagane")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }

    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Aktualne hasło jest wymagane")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nowe hasło jest wymagane")]
        [MinLength(8, ErrorMessage = "Hasło musi mieć co najmniej 8 znaków")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Potwierdź nowe hasło")]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Hasła nie są zgodne")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class ProfileViewModel
    {
        public User User { get; set; } = null!;
        public RobotInfoDto? ConnectedRobot { get; set; }
        public bool IsRobotConnected { get; set; }
    }

    public class RobotInfoDto
    {
        public string Model { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string FirmwareVersion { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string Port { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    public class DashboardViewModel
    {
        public bool IsRobotConnected { get; set; }
        public RobotInfoDto? RobotInfo { get; set; }
        public RobotStatsDto? Stats { get; set; }
    }

    public class RobotStatsDto
    {
        public double Uptime { get; set; }
        public int TasksCompleted { get; set; }
        public double Efficiency { get; set; }
        public double AverageSpeed { get; set; }
        public int Errors { get; set; }
        public double TemperatureJ1 { get; set; }
        public double TemperatureJ2 { get; set; }
        public double TemperatureJ3 { get; set; }
        public double TemperatureJ4 { get; set; }
        public double TemperatureJ5 { get; set; }
        public double TemperatureJ6 { get; set; }
        public List<ChartPoint> SpeedHistory { get; set; } = new();
        public List<ChartPoint> LoadHistory { get; set; } = new();
    }

    public class ChartPoint
    {
        public string Label { get; set; } = string.Empty;
        public double Value { get; set; }
    }

    public class ConnectRobotViewModel
    {
        [Required(ErrorMessage = "Port USB jest wymagany")]
        public string Port { get; set; } = "COM3";
        public int BaudRate { get; set; } = 115200;
    }
}
