#!/usr/bin/env python3
"""
Мок-сервер для лабораторної 5 (Тренажер збирання ПК).

Лише стандартна бібліотека Python 3.8+, без зовнішніх залежностей.

  GET  /health            -> {"status": "ok"}
  GET  /api/telemetry     -> телеметрія датчиків стенда (динамічні значення)
        ?fail=1           -> відповідає HTTP 500 (перевірка стану "помилка" в UI)
        ?delay=3          -> затримує відповідь на 3 с (перевірка стану "завантаження")
  POST /api/reports       -> приймає JSON-звіт візарду, зберігає у reports/<id>.json
  GET  /api/reports       -> список збережених звітів

Запуск:
    python mock_server.py                 # 0.0.0.0:8080
    python mock_server.py --port 9000
"""
import argparse
import json
import math
import random
import time
from datetime import datetime, timezone
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import parse_qs, urlparse

REPORTS_DIR = Path(__file__).resolve().parent / "reports"
START = time.time()

DEVICES = [
    {"deviceId": "psu-01", "label": "PSU-1", "cpu": 48.0, "rpm": 1250.0, "volt": 12.04},
    {"deviceId": "node-02", "label": "Стенд-2", "cpu": 61.0, "rpm": 1480.0, "volt": 11.98},
    {"deviceId": "node-03", "label": "Стенд-3", "cpu": 72.0, "rpm": 1710.0, "volt": 11.86},
]


def utc_now() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds").replace("+00:00", "Z")


def classify(cpu_temp: float, volt: float) -> str:
    if cpu_temp >= 85.0 or volt < 11.4:
        return "ALERT"
    if cpu_temp >= 70.0 or volt < 11.8:
        return "WARN"
    return "OK"


def build_telemetry() -> dict:
    t = time.time() - START
    samples = []
    for i, d in enumerate(DEVICES):
        cpu = d["cpu"] + 6.0 * math.sin(t / 7.0 + i) + random.uniform(-0.8, 0.8)
        rpm = d["rpm"] + 120.0 * math.sin(t / 9.0 + i * 2) + random.uniform(-15, 15)
        volt = d["volt"] + 0.05 * math.sin(t / 5.0 + i) + random.uniform(-0.01, 0.01)
        samples.append({
            "deviceId": d["deviceId"],
            "label": d["label"],
            "cpuTempC": round(cpu, 1),
            "fanRpm": round(rpm, 0),
            "psuVoltage": round(volt, 2),
            "status": classify(cpu, volt),
        })
    return {"generatedAtUtc": utc_now(), "samples": samples}


class Handler(BaseHTTPRequestHandler):
    server_version = "PCTrainerMock/1.0"

    # ---------- допоміжні методи ----------
    def _send_json(self, code: int, payload) -> None:
        body = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        self.send_response(code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Access-Control-Allow-Origin", "*")
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, fmt, *args):  # компактний лог у консоль
        print(f"[{datetime.now().strftime('%H:%M:%S')}] {self.address_string()} {fmt % args}")

    # ---------- GET ----------
    def do_GET(self):
        url = urlparse(self.path)
        query = parse_qs(url.query)

        delay = float(query.get("delay", ["0"])[0] or 0)
        if delay > 0:
            time.sleep(min(delay, 30.0))

        if url.path == "/health":
            return self._send_json(200, {"status": "ok", "time": utc_now()})

        if url.path == "/api/telemetry":
            if query.get("fail", ["0"])[0] in ("1", "true"):
                return self._send_json(500, {"ok": False, "message": "Симульована помилка сервера"})
            return self._send_json(200, build_telemetry())

        if url.path == "/api/reports":
            REPORTS_DIR.mkdir(exist_ok=True)
            items = sorted(p.stem for p in REPORTS_DIR.glob("*.json"))
            return self._send_json(200, {"count": len(items), "ids": items})

        return self._send_json(404, {"ok": False, "message": "Не знайдено"})

    # ---------- POST ----------
    def do_POST(self):
        url = urlparse(self.path)
        if url.path != "/api/reports":
            return self._send_json(404, {"ok": False, "message": "Не знайдено"})

        length = int(self.headers.get("Content-Length", "0") or 0)
        raw = self.rfile.read(length) if length > 0 else b""
        try:
            report = json.loads(raw.decode("utf-8"))
            if not isinstance(report, dict):
                raise ValueError("очікувався JSON-об'єкт")
        except (ValueError, UnicodeDecodeError) as exc:
            return self._send_json(400, {"ok": False, "id": "", "message": f"Некоректний JSON: {exc}"})

        report_id = str(report.get("reportId") or "").strip()
        if not report_id or not all(c.isalnum() or c in "-_" for c in report_id):
            return self._send_json(422, {"ok": False, "id": "", "message": "Поле reportId відсутнє або містить недопустимі символи"})

        REPORTS_DIR.mkdir(exist_ok=True)
        stored = dict(report, receivedAtUtc=utc_now())
        (REPORTS_DIR / f"{report_id}.json").write_text(json.dumps(stored, ensure_ascii=False, indent=2), encoding="utf-8")
        print(f"    -> збережено reports/{report_id}.json (помилок: {report.get('errors')}, час: {report.get('durationSeconds')} с)")

        return self._send_json(201, {"ok": True, "id": report_id, "receivedAtUtc": stored["receivedAtUtc"], "message": "Звіт збережено"})


def main() -> None:
    parser = argparse.ArgumentParser(description="Мок-сервер лабораторної 5")
    parser.add_argument("--host", default="0.0.0.0")
    parser.add_argument("--port", type=int, default=8080)
    args = parser.parse_args()

    server = ThreadingHTTPServer((args.host, args.port), Handler)
    print(f"Мок-сервер запущено: http://{args.host}:{args.port}  (Ctrl+C — зупинити)")
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        print("\nЗупинено.")
    finally:
        server.server_close()


if __name__ == "__main__":
    main()
