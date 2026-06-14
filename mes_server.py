"""
Astorino MES – Python Backend
==============================
Serwer FastAPI obsługujący komunikację z robotem Astorino przez USB.

Uruchomienie:
    pip install fastapi uvicorn pyserial
    python mes_server.py

Serwer uruchamia się na http://localhost:8765
C# ASP.NET łączy się z tym serwerem przez REST API.
"""

import json
import random
import time
import math
from datetime import datetime
from typing import Optional

try:
    from fastapi import FastAPI, HTTPException
    from fastapi.middleware.cors import CORSMiddleware
    from pydantic import BaseModel
    import uvicorn
except ImportError:
    print("Zainstaluj wymagane pakiety: pip install fastapi uvicorn pyserial")
    raise

# Opcjonalny import pyserial (do prawdziwego USB)
try:
    import serial
    import serial.tools.list_ports
    SERIAL_AVAILABLE = True
except ImportError:
    SERIAL_AVAILABLE = False
    print("UWAGA: pyserial niedostępny – tryb DEMO bez prawdziwego USB")

# ─────────────────────────────────────────────────────────
app = FastAPI(title="Astorino MES", version="1.0.0")

app.add_middleware(
    CORSMiddleware,
    allow_origins=["http://localhost:5000", "https://localhost:5001", "*"],
    allow_methods=["*"],
    allow_headers=["*"],
)

# ─────────────────────────────────────────────────────────
# Stan serwera MES
# ─────────────────────────────────────────────────────────

class RobotState:
    def __init__(self):
        self.connected: bool = False
        self.port: str = ""
        self.baud_rate: int = 115200
        self.serial_conn: Optional[object] = None
        self.connected_at: Optional[float] = None
        self.tasks_completed: int = 0
        self.errors: int = 0
        self.start_time = time.time()

        # Demo dane robota (w prawdziwym systemie pobierane z USB)
        self.robot_info = {
            "model": "Astorino AR-700",
            "serialNumber": "AST-2024-00142",
            "firmwareVersion": "v3.2.1",
            "ipAddress": "192.168.1.200",
            "port": "COM3",
            "status": "ONLINE"
        }

robot = RobotState()

# ─────────────────────────────────────────────────────────
# Models
# ─────────────────────────────────────────────────────────

class ConnectRequest(BaseModel):
    port: str
    baud_rate: int = 115200


# ─────────────────────────────────────────────────────────
# Endpoints
# ─────────────────────────────────────────────────────────

@app.get("/")
def root():
    return {"service": "Astorino MES", "version": "1.0.0", "status": "running"}


@app.post("/api/robot/connect")
def connect_robot(req: ConnectRequest):
    """Łączy się z robotem przez port USB/Serial."""
    global robot

    if robot.connected:
        return {"success": True, "message": "Robot już połączony"}

    if SERIAL_AVAILABLE:
        try:
            robot.serial_conn = serial.Serial(
                port=req.port,
                baudrate=req.baud_rate,
                timeout=2.0
            )
            robot.connected = True
            robot.port = req.port
            robot.connected_at = time.time()
            robot.robot_info["port"] = req.port
            robot.robot_info["status"] = "ONLINE"

            # Wyślij komendę inicjalizacji do robota
            robot.serial_conn.write(b"INIT\r\n")
            time.sleep(0.3)

            return {"success": True, "message": f"Połączono z {req.port} @ {req.baud_rate} baud"}

        except Exception as e:
            return {"success": False, "message": f"Błąd USB: {str(e)}"}
    else:
        # TRYB DEMO bez fizycznego USB
        robot.connected = True
        robot.port = req.port
        robot.connected_at = time.time()
        robot.robot_info["port"] = req.port
        robot.robot_info["status"] = "DEMO"
        return {"success": True, "message": f"DEMO: Symulowane połączenie na {req.port}"}


@app.post("/api/robot/disconnect")
def disconnect_robot():
    """Rozłącza robota."""
    global robot

    if not robot.connected:
        return {"success": True, "message": "Robot nie był połączony"}

    if robot.serial_conn and SERIAL_AVAILABLE:
        try:
            robot.serial_conn.write(b"SHUTDOWN\r\n")
            time.sleep(0.1)
            robot.serial_conn.close()
        except:
            pass
        robot.serial_conn = None

    robot.connected = False
    robot.port = ""
    return {"success": True, "message": "Rozłączono"}


@app.get("/api/robot/info")
def get_robot_info():
    """Zwraca informacje o robocie."""
    if not robot.connected:
        raise HTTPException(404, "Robot nie połączony")

    if robot.serial_conn and SERIAL_AVAILABLE:
        # W prawdziwym systemie: wyślij zapytanie INFO do robota i odczytaj odpowiedź
        try:
            robot.serial_conn.write(b"INFO?\r\n")
            time.sleep(0.2)
            line = robot.serial_conn.readline().decode("ascii", errors="ignore").strip()
            if line.startswith("{"):
                data = json.loads(line)
                return data
        except:
            pass

    return robot.robot_info


@app.get("/api/robot/stats")
def get_robot_stats():
    """Zwraca statystyki wydajności robota."""
    if not robot.connected:
        raise HTTPException(404, "Robot nie połączony")

    t = time.time()
    elapsed = t - (robot.connected_at or robot.start_time)

    # Symulacja realistycznych danych (w prawdziwym systemie: odczyt z USB)
    if robot.serial_conn and SERIAL_AVAILABLE:
        try:
            robot.serial_conn.write(b"STATS?\r\n")
            time.sleep(0.1)
            line = robot.serial_conn.readline().decode("ascii", errors="ignore").strip()
            if line.startswith("{"):
                return json.loads(line)
        except:
            pass

    # Demo dane z realistyczną symulacją
    robot.tasks_completed += random.randint(0, 1)

    speed = 75 + 20 * math.sin(t / 8) + random.uniform(-3, 3)
    load  = 40 + 25 * math.sin(t / 5 + 1) + random.uniform(-5, 5)
    speed = max(50, min(100, speed))
    load  = max(15, min(95, load))

    history_labels = [
        datetime.now().strftime("%H:%M:%S")
        for _ in range(20)
    ]

    speed_history = [
        {"label": history_labels[i],
         "value": round(50 + 40 * math.sin((t - (19-i)*2) / 8) + random.uniform(-2, 2), 1)}
        for i in range(20)
    ]
    load_history = [
        {"label": history_labels[i],
         "value": round(30 + 35 * math.sin((t - (19-i)*2) / 5 + 1) + random.uniform(-3, 3), 1)}
        for i in range(20)
    ]

    return {
        "uptime": round(min(99.9, 100 - random.uniform(0, 0.5)), 1),
        "tasksCompleted": robot.tasks_completed,
        "efficiency": round(speed, 1),
        "averageSpeed": round(speed * 0.92, 1),
        "errors": robot.errors,
        "temperatureJ1": round(38 + 12 * math.sin(t/15) + random.uniform(-1, 1), 1),
        "temperatureJ2": round(42 + 10 * math.sin(t/12) + random.uniform(-1, 1), 1),
        "temperatureJ3": round(36 + 8  * math.sin(t/18) + random.uniform(-0.5, 0.5), 1),
        "temperatureJ4": round(33 + 6  * math.sin(t/20) + random.uniform(-0.5, 0.5), 1),
        "temperatureJ5": round(30 + 5  * math.sin(t/22) + random.uniform(-0.5, 0.5), 1),
        "temperatureJ6": round(28 + 4  * math.sin(t/25) + random.uniform(-0.3, 0.3), 1),
        "speedHistory": speed_history,
        "loadHistory": load_history
    }


@app.get("/api/system/ports")
def get_ports():
    """Zwraca listę dostępnych portów USB/COM."""
    if SERIAL_AVAILABLE:
        ports = [p.device for p in serial.tools.list_ports.comports()]
        return ports if ports else ["Brak wykrytych portów"]
    else:
        # Demo
        return ["COM3", "COM4", "/dev/ttyUSB0", "/dev/ttyACM0"]


@app.get("/api/health")
def health():
    return {
        "status": "ok",
        "robot_connected": robot.connected,
        "serial_available": SERIAL_AVAILABLE,
        "timestamp": datetime.now().isoformat()
    }


# ─────────────────────────────────────────────────────────
if __name__ == "__main__":
    print("=" * 50)
    print("  Astorino MES – Python Backend")
    print("  http://localhost:8765")
    print("  /docs – Swagger UI")
    print("=" * 50)
    uvicorn.run(app, host="0.0.0.0", port=8765, log_level="info")
