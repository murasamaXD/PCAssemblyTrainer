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

## Лабораторна 2 — VR: пересування, захоплення, сокети (XRI + Meta XR Simulator)

Потрібні пакети (додаються до `Packages/manifest.json` автоматично): XR Interaction Toolkit, OpenXR.

1. **Project Settings ▸ XR Plug-in Management** → вкладка PC → увімкнути **OpenXR**; у OpenXR додати профіль
   **Oculus Touch Controller Profile**.
2. Встановити Meta XR Simulator (developers.meta.com), запустити його й увімкнути як активний OpenXR runtime;
   обрати синтетичну кімнату (Synthetic Environment).
3. **VR Lab ▸ Лаб 2 ▸ 1. Імпортувати Starter Assets (XRI)**, потім **2. Побудувати VR-сцену** → `Lab2_VR.unity`.
4. Play: телепортація по підлозі, захоплення/кидок деталей, фіксація деталі у слоті (`TypedSocket`).

## Лабораторна 3 — просторові інтерфейси та візард

1. **VR Lab ▸ Лаб 3 ▸ Побудувати сцену просторового UI** → `Lab3_SpatialUI.unity`.
2. Планшет відкривається кнопкою **Menu** лівого контролера (або клавішею `M`).
3. Вкладки: **Майстер** (безпека → тест → збирання → результат) та **Налаштування** (перемикачі, слайдер,
   поле введення з цифровим блоком, «Зберегти/Скинути»). Картка деталі з'являється при наведенні на неї.

## Лабораторна 4 — Hand Tracking

Додатково: пакет XR Hands. У **OpenXR ▸ Feature Groups** увімкнути **Hand Tracking Subsystem** та **Meta Hand Tracking Aim**.

1. **VR Lab ▸ Лаб 4 ▸ 1. Імпортувати приклади для рук** (Starter Assets, Hands Interaction Demo, HandVisualizer).
2. **VR Lab ▸ Лаб 4 ▸ 2. Побудувати сцену з руками** → `Lab4_Hands.unity`.
3. У Meta XR Simulator перемкнути ліву/праву руку на **Hand**. Щипок — взяти деталь, вказівний палець — натиснути
   тумблер «ЖИВЛЕННЯ» чи кнопку «ТЕСТ» на пульті; після збирання «монітор» показує `POST OK`.
