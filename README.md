# Astorino MES Platform

Mini platforma internetowa do obsługi systemu MES robota edukacyjnego **Astorino AR-700**.

## Architektura

```
Przeglądarka  ──HTTP/SignalR──►  ASP.NET Core (C#)  ──REST──►  Python FastAPI  ──USB──►  Robot Astorino
   Chart.js                       SQLite / EF Core               pyserial
   Bootstrap 5                    SignalR Hub
```

## Wymagania

### C# (ASP.NET Core)
- .NET 8 SDK
- [dotnet.microsoft.com](https://dotnet.microsoft.com)

### Python MES Server
- Python 3.9+
- pip install fastapi uvicorn pyserial

## Uruchomienie

### 1. Python MES Server (NAJPIERW)
```bash
cd AstorinoMES
pip install fastapi uvicorn pyserial
python mes_server.py
# → Serwer działa na http://localhost:8765
# → Swagger UI: http://localhost:8765/docs
```

### 2. C# ASP.NET
```bash
cd AstorinoMES
dotnet restore
dotnet run
# → Aplikacja na https://localhost:5000
```

### 3. Logowanie
- Użytkownik: `admin`
- Hasło: `Admin123!`

## Funkcje

### Dashboard (`/`)
- Widok statystyk wydajności robota w czasie rzeczywistym
- Wykresy prędkości i obciążenia (live via SignalR)
- Temperatury wszystkich 6 osi
- Przycisk połącz/rozłącz

### Połączenie z robotem (`/Home/Connect`)
- Wybór portu USB (COM3, /dev/ttyUSB0 itp.)
- Wybór prędkości transmisji (domyślnie 115200 dla Astorino)
- Schemat komunikacji

### Profil użytkownika (`/Profile`)
- Dane konta i rola
- Informacje o podłączonym robocie:
  - Model, numer seryjny
  - Wersja firmware
  - Adres IP, port USB
- Zmiana hasła ze wskaźnikiem siły
- Historia sesji z robotem

## Tryb DEMO

Gdy Python MES (`mes_server.py`) nie jest uruchomiony, aplikacja C# automatycznie przechodzi w **tryb DEMO** — generuje realistyczne dane symulowane. Pozwala to testować UI bez fizycznego robota.

Gdy `mes_server.py` działa, ale robot USB nie jest podłączony — serwer Python też wchodzi w tryb DEMO.

## Konfiguracja

`appsettings.json`:
```json
{
  "MesService": {
    "BaseUrl": "http://localhost:8765"
  }
}
```

## Struktura projektu

```
AstorinoMES/
├── Controllers/
│   ├── AccountController.cs   # Logowanie/wylogowanie
│   ├── HomeController.cs      # Dashboard, connect/disconnect
│   └── ProfileController.cs   # Profil, zmiana hasła, sesje
├── Data/
│   └── AppDbContext.cs        # SQLite + EF Core
├── Hubs/
│   └── RobotHub.cs            # SignalR – live dane
├── Models/
│   ├── User.cs                # Modele bazy danych
│   └── ViewModels.cs          # DTO i ViewModels
├── Services/
│   └── MesService.cs          # Bridge C# ↔ Python REST API
├── Views/
│   ├── Account/Login.cshtml
│   ├── Home/Index.cshtml      # Dashboard
│   ├── Home/Connect.cshtml
│   ├── Profile/Index.cshtml
│   ├── Profile/ChangePassword.cshtml
│   ├── Profile/Sessions.cshtml
│   └── Shared/_Layout.cshtml
├── wwwroot/css/site.css       # Dark industrial theme
├── mes_server.py              # Python MES serwer
├── Program.cs
└── appsettings.json
```
