# Мок-сервер для лабораторної 5

Простий HTTP-сервер на стандартній бібліотеці Python (без `pip install`).

```bash
python tools/mock_server/mock_server.py            # http://0.0.0.0:8080
python tools/mock_server/mock_server.py --port 9000
```

| Метод | Шлях | Призначення |
|-------|------|-------------|
| GET  | `/health` | перевірка, що сервер живий |
| GET  | `/api/telemetry` | телеметрія датчиків (CPU °C, обертів вентилятора, напруга БЖ, статус OK/WARN/ALERT) |
| GET  | `/api/telemetry?fail=1` | відповідь HTTP 500 — перевірка стану «помилка» в UI |
| GET  | `/api/telemetry?delay=3` | відповідь із затримкою 3 с — перевірка стану «завантаження» |
| POST | `/api/reports` | прийом JSON-звіту візарду → файл `reports/<reportId>.json` |
| GET  | `/api/reports` | список збережених звітів |

Приклади:

```bash
curl http://127.0.0.1:8080/api/telemetry
curl -X POST http://127.0.0.1:8080/api/reports -H "Content-Type: application/json" \
     -d '{"reportId":"demo1","operatorId":"042","errors":0,"durationSeconds":95.5}'
```

## Підключення з Unity

* У редакторі (ПК): адреса за замовчуванням `http://127.0.0.1:8080` (поле `Base Url` компонента `ApiClient` на об'єкті `Network`).
* На Meta Quest: запустіть сервер на ПК, у полі `Base Url` вкажіть IP ПК у локальній мережі (`http://192.168.x.x:8080`);
  ПК і шолом мають бути в одній мережі, а брандмауер — дозволяти порт 8080.
* Погода береться з публічного сервісу Open-Meteo (https://open-meteo.com), ключ не потрібен.
