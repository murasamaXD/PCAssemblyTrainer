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
  Scripts/MR        — PassthroughSetup, MrSceneController, SpatialAnchorService, ...  (лаб. 6.2)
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

## Лабораторна 5 — REST API і телеметрія

1. Запустити сервер: `python tools/mock_server/mock_server.py` (див. `tools/mock_server/README.md`).
2. **VR Lab ▸ Лаб 5 ▸ Побудувати сцену з мережею** → `Lab5_Network.unity`, натиснути Play.
3. Вкладка **Телеметрія**: GET даних датчиків із сервера + реальна погода з Open-Meteo, індикатор статусу
   (завантаження / успіх / помилка). Після проходження візарду на кроці «Результат» надсилається POST із
   JSON-звітом (час, помилки, ідентифікатор); звіт з'являється в `tools/mock_server/reports/`.
4. Перевірка помилок: зупиніть сервер або в компоненті `TelemetryService` змініть `Telemetry Path` на `/api/telemetry?fail=1` — індикатор стане червоним.

## Лабораторна 6 (варіант 6.2) — Mixed Reality: Passthrough, Scene API, Spatial Anchors

Код лаб. 6 використовує типи Meta XR SDK, тому увесь він обгорнутий у `#if PCT_META_MR`: без пакетів Meta проєкт
(і лабораторні 1–5) компілюється як раніше. Символ `PCT_META_MR` вмикається автоматично, щойно в проєкті з'являються
**Meta XR Core SDK** і **Meta XR MR Utility Kit** (скрипт `Editor/MetaSdkDetector.cs`).

### Установка Meta SDK

Пакети Meta поширюються через Unity Asset Store (у `manifest.json` їх додати неможливо):

1. У браузері відкрийте Unity Asset Store, увійдіть під акаунтом Unity й додайте до «My Assets» (**Add to My Assets**):
   **Meta XR Core SDK** і **Meta XR MR Utility Kit** (видавець Meta Platforms Technologies; сторінка MRUK —
   `assetstore.unity.com/packages/tools/integration/meta-mr-utility-kit-272450`). Не обирайте «All-in-One» — він тягне зайве.
2. У Unity: **Window ▸ Package Management ▸ Package Manager ▸ My Assets** → спершу **Meta XR Core SDK ▸ Install**,
   потім **Meta XR MR Utility Kit ▸ Install**. Якщо Unity запропонує оновити OVRPlugin — погодьтеся й перезапустіть редактор.
3. **Edit ▸ Project Settings ▸ XR Plug-in Management** → вкладка PC → OpenXR ▸ **Features**: увімкніть функцію Meta
   (після встановлення Core SDK з'явиться пункт на кшталт «Meta XR Feature»). Далі **Meta ▸ Tools ▸ Project Setup Tool** →
   вкладка PC → **Fix All** (зауваження для Android можна пропустити, якщо збірка під Quest не потрібна).
4. **Meta XR Simulator** — той самий, що в лаб. 2–5, залишається активним OpenXR runtime. У його панелі інструментів
   натисніть **Choose environment** і оберіть кімнату зі столом (Game room, Living room, Bedroom або «feature rooms»).
   Якщо passthrough порожній — відкрийте `sim_core_configuration.json` у теці `config` установки симулятора й
   виставте `ses_texture_format` = `jpg` (рекомендація Meta); також passthrough краще працює з Direct3D, ніж з Vulkan.

### Побудова сцени

1. **VR Lab ▸ Лаб 6 ▸ 1. Перевірити Meta SDK** — покаже, чи знайдено обидва пакети, і ввімкне `PCT_META_MR`
   (Unity коротко перекомпілює скрипти).
2. **VR Lab ▸ Лаб 6 ▸ 2. Побудувати MR-сцену** → `Assets/_Project/Scenes/Lab6_MR.unity`: `OVRCameraRig`
   (камера з прозорим альфа-каналом + `OVRPassthroughLayer`, Underlay), `MRUK` (Scene API) і `MR Trainer`
   (логіка лабораторної). Білдер також виставляє Scene/Anchor/Passthrough Support = Required в `OVRProjectConfig`;
   якщо не вийде, у консолі буде підказка, що поставити вручну.
3. Запустіть симулятор, оберіть кімнату й натисніть **Play**.

### Що відбувається

* **Passthrough:** замість темного тла видно синтетичну кімнату симулятора; віртуальні об'єкти малюються поверх неї.
* **Scene API:** `MRUK` читає семантичні площини; `SemanticPlaneVisualizer` малює їх контури (синій — підлога,
  зелений — стіни, помаранчевий — стіл) з підписами, а в інформаційному вікні виводиться підсумок
  («Підлога×1, Стеля×1, Стіна×4, Стіл×1…»).
* **Прив'язка до столу:** `TableSurfaceFinder` знаходить найбільший стіл (мітка `TABLE`), рахує центр його
  верхньої грані й ставить туди цифрову материнську плату. Якщо столу в кімнаті немає, береться інший горизонтальний
  предмет меблів, а за його відсутності — підлога (у вікні буде написано, що саме знайдено).
* **Spatial Anchors:** інформаційне вікно з'являється праворуч від плати. Кнопка **A / 1** створює `OVRSpatialAnchor`
  у позі вікна й зберігає його (`SaveAnchorAsync`); UUID запам'ятовується в `PlayerPrefs`. Після перезапуску сцени
  якір завантажується за UUID (`LoadUnboundAnchorsAsync`), локалізується й прив'язується до вікна.

### Керування

| Дія | Контролер | Клавіатура (Game view у фокусі) |
|-----|-----------|---------------------------------|
| Закріпити вікно якорем і зберегти | A (правий) | `1` |
| Видалити якір зі сховища | B (правий) | `2` |
| Імітація перезапуску: знищити якір у сцені й відновити зі сховища | X (лівий) | `3` |
| Перенести вікно перед собою | Grip | `4` |
| Passthrough вкл/викл | Y (лівий) | `5` |
| Показати/сховати контури площин | натискання стіка | `6` |

### Перевірка збереження якоря

1. `4` — перенесіть вікно перед собою (щоб воно було не там, де за замовчуванням).
2. `1` — закріпіть. У вікні й консолі з'являться UUID та координати.
3. `3` — вікно зникає й відновлюється зі сховища: координати збігаються.
4. Зупиніть Play й запустіть знову — вікно відновлюється в тому самому місці автоматично.

> Якщо створити/завантажити Meta-якір не вдалося (наприклад, у налаштуваннях не ввімкнено Anchor Support або
> симулятор не підтримує якорі у вашій версії), поза вікна зберігається в `PlayerPrefs` як **резервний варіант**,
> а у вікні й консолі буде явно написано «резервний режим» — тоді в звіті це треба зазначити.

### Якщо щось не працює

* **«дані кімнати не отримано»** — у симуляторі оберіть кімнату (Choose environment) і перезапустіть Play; в об'єкті
  `MRUK` перевірте **Data Source = Device**. Для відладки без симулятора можна поставити **Prefab** і обрати кімнату зі списку.
* **Passthrough не видно** — `OVRManager ▸ Enable Passthrough` ✔, `OVRPassthroughLayer ▸ Placement = Underlay`,
  камера: Background Type = Solid Color з alpha = 0 (білдер робить це сам).
* **Помилки компіляції після встановлення Meta SDK** — скопіюйте текст з Console: назви в Meta SDK змінюються між версіями.
