# PC Assembly Trainer — тренажер збирання ПК у VR/MR

Навчальний проєкт з дисципліни «Розроблення VR/AR застосунків» (Unity 6, URP).
Усі лабораторні — одна наскрізна тема: користувач збирає вузол ПК (процесор, 2 модулі RAM, SSD, відеокарта)
у віртуальному цеху. Кожна лабораторна — окрема гілка `lab-N`, злита в `main`.

## Структура

```
Assets/_Project/
  Scripts/Core      — PCPart, InputShim (старий/новий Input System), ProceduralAudio, TrainerSettings
  Scripts/Lab1      — камера, підбирання, зони-тригери, HUD, спавнер
  Scripts/XR        — TypedSocket, AssemblyStation, StationBoard              (лаб. 2)
  Scripts/UI        — UiKit, SpatialTablet, PartInfoCard, SettingsTab         (лаб. 3)
  Scripts/Wizard    — AssemblyWizard (стан-машина), WizardTab, WizardResult   (лаб. 3)
  Scripts/Hands     — HandTrackingProbe, PokeButton3D, SystemPower, HandsTab  (лаб. 4)
  Scripts/Net       — ApiClient, TelemetryService, ReportService, ...         (лаб. 5)
  Editor            — білдери сцен: меню «VR Lab» у верхньому рядку Unity
tools/mock_server   — мок-сервер для лаб. 5 (Python, без залежностей)
```

Усі сцени, префаби й матеріали створюються з коду через меню **VR Lab** (повторний запуск перебудовує їх).

## Лабораторна 1 — сцена цеху, префаби, скрипти, фізика (без XR)

1. Меню **VR Lab ▸ Лаб 1 ▸ Побудувати сцену цеху** → відкриється `Assets/_Project/Scenes/Lab1_Workshop.unity`.
2. Натисніть **Play**. Керування: `WASD` — рух, `Q/E` — вниз/вгору, `Shift` — швидше, утримувати `ПКМ` — огляд,
   `F` — взяти/опустити деталь, `G` — кинути, `Space` — створити деталь, `R` — перезапуск сцени.
3. Що перевірити: деталі падають і зіштовхуються (лог `[Collision]`), слот під плату підсвічується зеленим
   при правильній деталі й спалахує червоним при неправильній (`OnTriggerEnter`).
