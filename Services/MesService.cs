using System.Text;
using System.Text.Json;
using AstorinoMES.Models;

namespace AstorinoMES.Services
{
    /// <summary>
    /// Serwis komunikacji z systemem MES napisanym w Pythonie.
    /// Python MES wystawia REST API na localhost:8765.
    /// Komunikacja: C# -> HTTP REST -> Python FastAPI -> USB -> Robot Astorino
    /// </summary>
    public class MesService
    {
        private readonly HttpClient _http;
        private readonly ILogger<MesService> _logger;
        private readonly string _mesBaseUrl;
        private static bool _isConnected = false;
        private static RobotInfoDto? _cachedInfo;

        public MesService(HttpClient http, ILogger<MesService> logger, IConfiguration config)
        {
            _http = http;
            _logger = logger;
            _mesBaseUrl = config["MesService:BaseUrl"] ?? "http://localhost:8765";
        }

        public bool IsConnected => _isConnected;

        /// <summary>
        /// Łączy się z robotem przez system MES (Python).
        /// MES obsługuje fizyczne połączenie USB.
        /// </summary>
        public async Task<(bool Success, string Message)> ConnectAsync(string port, int baudRate = 115200)
        {
            try
            {
                var payload = JsonSerializer.Serialize(new { port, baud_rate = baudRate });
                var content = new StringContent(payload, Encoding.UTF8, "application/json");
                var response = await _http.PostAsync($"{_mesBaseUrl}/api/robot/connect", content);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var result = JsonSerializer.Deserialize<MesResponse>(json, _jsonOptions);
                    _isConnected = result?.Success ?? false;
                    if (_isConnected) _cachedInfo = null; // reset cache
                    return (_isConnected, result?.Message ?? "OK");
                }

                return (false, $"Błąd HTTP {(int)response.StatusCode}");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning("MES niedostępny: {Msg}", ex.Message);
                // TRYB DEMO: gdy MES Python nie jest uruchomiony, symulujemy połączenie
                _isConnected = true;
                return (true, "DEMO: Symulowane połączenie (uruchom MES Python dla prawdziwego robota)");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Błąd połączenia z robotem");
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// Rozłącza robota przez MES.
        /// </summary>
        public async Task<(bool Success, string Message)> DisconnectAsync()
        {
            try
            {
                var response = await _http.PostAsync($"{_mesBaseUrl}/api/robot/disconnect", null);
                _isConnected = false;
                _cachedInfo = null;

                if (response.IsSuccessStatusCode)
                    return (true, "Rozłączono pomyślnie");

                return (false, $"Błąd HTTP {(int)response.StatusCode}");
            }
            catch
            {
                // TRYB DEMO
                _isConnected = false;
                return (true, "Rozłączono (tryb DEMO)");
            }
        }

        /// <summary>
        /// Pobiera informacje o robocie z systemu MES.
        /// </summary>
        public async Task<RobotInfoDto?> GetRobotInfoAsync()
        {
            if (!_isConnected) return null;
            if (_cachedInfo != null) return _cachedInfo;

            try
            {
                var response = await _http.GetAsync($"{_mesBaseUrl}/api/robot/info");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    _cachedInfo = JsonSerializer.Deserialize<RobotInfoDto>(json, _jsonOptions);
                    return _cachedInfo;
                }
            }
            catch
            {
                // TRYB DEMO
            }

            // Dane demo gdy MES niedostępny
            _cachedInfo = new RobotInfoDto
            {
                Model = "Astorino AR-700",
                SerialNumber = "AST-2024-00142",
                FirmwareVersion = "v3.2.1",
                IpAddress = "192.168.1.200",
                Port = "COM3",
                Status = "DEMO"
            };
            return _cachedInfo;
        }

        /// <summary>
        /// Pobiera statystyki wydajności z systemu MES.
        /// Dane są streamowane przez SignalR do przeglądarki.
        /// </summary>
        public async Task<RobotStatsDto?> GetStatsAsync()
        {
            if (!_isConnected) return null;

            try
            {
                var response = await _http.GetAsync($"{_mesBaseUrl}/api/robot/stats");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonSerializer.Deserialize<RobotStatsDto>(json, _jsonOptions);
                }
            }
            catch
            {
                // TRYB DEMO: generujemy realistyczne dane demonstracyjne
            }

            return GenerateDemoStats();
        }

        /// <summary>
        /// Pobiera dostępne porty USB z systemu operacyjnego (przez MES).
        /// </summary>
        public async Task<List<string>> GetAvailablePortsAsync()
        {
            try
            {
                var response = await _http.GetAsync($"{_mesBaseUrl}/api/system/ports");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var result = JsonSerializer.Deserialize<List<string>>(json, _jsonOptions);
                    return result ?? new List<string>();
                }
            }
            catch { }

            // DEMO
            return new List<string> { "COM3", "COM4", "COM5", "/dev/ttyUSB0", "/dev/ttyUSB1" };
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private static readonly Random _rng = new();
        private static double _lastSpeed = 85.0;
        private static double _lastLoad = 45.0;

        private static RobotStatsDto GenerateDemoStats()
        {
            // Realistyczna symulacja z lekkim dryfem
            _lastSpeed = Math.Clamp(_lastSpeed + (_rng.NextDouble() - 0.5) * 5, 60, 100);
            _lastLoad = Math.Clamp(_lastLoad + (_rng.NextDouble() - 0.5) * 8, 20, 90);

            var history = Enumerable.Range(0, 20).Select(i => new ChartPoint
            {
                Label = DateTime.Now.AddSeconds(-((19 - i) * 3)).ToString("HH:mm:ss"),
                Value = Math.Round(60 + _rng.NextDouble() * 40, 1)
            }).ToList();

            var loadHistory = Enumerable.Range(0, 20).Select(i => new ChartPoint
            {
                Label = DateTime.Now.AddSeconds(-((19 - i) * 3)).ToString("HH:mm:ss"),
                Value = Math.Round(20 + _rng.NextDouble() * 70, 1)
            }).ToList();

            return new RobotStatsDto
            {
                Uptime = 98.7,
                TasksCompleted = 1247 + _rng.Next(0, 3),
                Efficiency = Math.Round(_lastSpeed, 1),
                AverageSpeed = Math.Round(_lastSpeed * 0.9, 1),
                Errors = _rng.Next(0, 2),
                TemperatureJ1 = Math.Round(38 + _rng.NextDouble() * 10, 1),
                TemperatureJ2 = Math.Round(40 + _rng.NextDouble() * 12, 1),
                TemperatureJ3 = Math.Round(35 + _rng.NextDouble() * 8, 1),
                TemperatureJ4 = Math.Round(32 + _rng.NextDouble() * 6, 1),
                TemperatureJ5 = Math.Round(30 + _rng.NextDouble() * 5, 1),
                TemperatureJ6 = Math.Round(28 + _rng.NextDouble() * 4, 1),
                SpeedHistory = history,
                LoadHistory = loadHistory
            };
        }

        private class MesResponse
        {
            public bool Success { get; set; }
            public string Message { get; set; } = string.Empty;
        }
    }
}
