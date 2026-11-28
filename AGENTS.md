## Unity Editor and published clients — mandatory rule, 2026-11-28

Explicit user decision: all ordinary development and testing on the computer
in Unity Editor must use local project assets, without a first resource download.
Keep both full-content and legacy pilot/catalog/label download gates bypassed
in Editor. Resolve migrated assets locally through the existing Resources /
AssetDatabase provider, including HomeInteriors. Keep main-project scenes and
authored assets available locally; do not migrate the authoring project merely
to make a release smaller. Server login and gameplay networking remain normal.

All published clients, Android and future desktop/other supported platforms,
must use a small bootstrap client with separately downloadable, versioned game
content. A standalone desktop build is a player, not Unity Editor; do not apply
the Editor bypass to a published desktop client. Do not ship a fat embedded-content
build as a workaround. A special embedded build or download simulation in Editor
requires an explicit user request for that exception.

Build/publish from the isolated release snapshot using the thin-content pipeline.
Never bulk-copy Assets/Resources back into a migrated snapshot. Before release,
verify bootstrap-only scenes, absence of embedded remote packs, actual artifact
size, correct platform manifest, public content availability/integrity and build
identity/signature. If a platform's downloadable content is not ready, report
the release blocker instead of silently embedding all content. Local Editor
validation: `LocalContentEditorCheck.Validate` / Tools > Dynasty Legacy > Remote
Content > Validate local Editor assets. Changing Editor behavior must preserve
player download behavior. This workflow rule is not deployment authorization.

## Canonical state name — 2026-09-11

Официальное название: **Империя Соларис** (через «а», Solaris). Кратко — Соларис / Империя;
жители — соларианцы, прилагательное — соларианский; флот — Имперский флот Солариса.
Сохранять технические `empire` / `imperial_*` ID, пути и имена сцен. «Имперский» в названиях
учреждений остаётся допустимым. При новых фракционных заголовках использовать полное имя.
[Канон названия](Docs/design/solaris-empire-name-2026-09-11.md).

## Dynasty: Legacy workspace activation — 2026-09-11

For `/dlw`, `/dlw ...`, `dlw`, or `dlw:`, first read
`Docs/design/dlw-workspace-context.md` and follow its freshness and routing steps.
This is the main game context, including the sibling `symbiosis-backend` project.
Keep it active for follow-up requests; interpret Russian transliteration naturally.
The guide links current decisions and implementation; its dated snapshot is not proof
of today's production or installed-client state. Read the latest status in source docs.

Mechanics map maintenance — 2026-09-11:
When adding, removing or changing a Dynasty: Legacy mechanic or its dependencies,
update `Docs/design/dlw-mechanics-map.md` in the same task: reuse stable M IDs, add a
new ID only for a distinct mechanic, record dependencies and impact checks, link the
actual implementation/contracts, and date the update. Keep planned/local/released
states separate. Update affected sector/system docs and KDN Memory as applicable.
Do not mark the mechanic task complete with a knowingly stale map. Pure visual/text
changes that do not change a mechanic or dependency do not require map churn.
This is an agent workflow rule, not a background file watcher.

## /dlw craft — visual asset memory, 2026-09-20

For `/dlw craft` and related requests to create or improve Dynasty: Legacy visual
objects, read `.agents/skills/dlw-craft/SKILL.md` and
`Docs/art/dlw-craft-memory.md` after normal `/dlw` activation. Use the memory
to compare previous versions and user feedback, then update it after the work.
`/dlw craft` without an object name displays the latest craft context and waits
for the next object request; it does not select an object automatically.

## Quest skill — 2026-11-20

For creating or reworking Dynasty: Legacy quests and work orders, read
`.agents/skills/dlw-quest/SKILL.md`. Invoke it with `$dlw-quest` or `/dlw quest ...`
(after normal `/dlw` activation). Reuse its integration map and quest brief; keep
return-to-NPC, last-objective completion, ads and movement locks configurable.
For a focused quest fix, apply only the relevant parts rather than rebuilding the quest.

## Station UI skill — 2026-11-20

For creating or reworking Dynasty: Legacy station windows, use
`.agents/skills/dlw-station-ui/SKILL.md` with `Docs/ui/object-window-template.md`.
Invoke with `$dlw-station-ui` or `/dlw station-ui ...` after normal activation.
Use Muhatap for characters and Bölümler for rooms, following the tavern structure.
Keep common navigation and layout principles while respecting each station's own
style and complete icon palette; do not impose the Slums copper theme everywhere.
Every station character, including production workers and visitors, must have an
individual dialogue and personal lore consistent with the sector; a status-only
worker screen does not replace a conversation.

## Character registry — 2026-11-20

Before creating an authored NPC, changing lore/base station/visit routes or linking
them to a quest, read `Docs/characters/README.md` and search
`node Tools/Characters/registry.cjs --npc <name-or-id>`.
Reuse identities; maintain `Docs/characters/registry.json` sources and quest/character
relations in the same task. Imported dialogue catalogs remain the source of their
identities/biographies. Regenerate with `--write`, verify with `--check`.
Do not duplicate mobile NPCs per station, infer presence from their home, or invent
quest links. Coverage limits are explicit in the catalog.
Automatic enrollment is part of creating every authored NPC: without waiting for a
separate user request, add their record (or reuse the connected source catalog),
sources, sector/base station, dialogue/lore status and confirmed quest relations,
then regenerate and check the catalog. Do not mark NPC creation complete until
they are searchable in this registry. For an already imported catalog, reuse its
identity instead of adding a duplicate curated record. This is an agent completion
requirement, not a claim of a background watcher or runtime population import.

## Unity Code Agent

## Sector Memory Agents

Внутренние паспорта действующих секторов находятся в `Docs/sectors/`.

Обязательный порядок работы, если пользователь называет сектор, его игровое название,
сцену, станцию или просит взять механику одного сектора как пример для другого:

1. Открыть `Docs/sectors/README.md` и найти каноническую карточку сектора.
2. Полностью прочитать карточку этого сектора до изменения кода или сцены.
3. Если пользователь назвал конкретную станцию или механику, использовать разделы
   `Каталог объектов` и `Как переносить механику`, а не копировать весь runtime вслепую.
4. Сверить изменяемую часть с перечисленными в карточке клиентскими и серверными
   источниками истины. Карточка помогает найти реализацию, но код и online-схема имеют
   приоритет при обнаружении расхождения.
5. При добавлении, удалении, переименовании объекта, маршрута, ресурса, NPC-цикла,
   online-состояния или механики обновить карточку сектора в той же задаче.
6. Новый игровой сектор считается завершённым только после создания его карточки по
   `Docs/sectors/_template.md` и добавления в индекс `Docs/sectors/README.md`.

Фраза пользователя вида «возьми пример с сектора 16, станция Литос» означает:
открыть `Docs/sectors/16-resource-belt.md`, выделить только компоненты станции
`ResourceStation_01_Lithos` и связанные с ней данные/сервисы, затем адаптировать их
под новый сектор без переноса чужих ID, сохранений, координат и баланса.

Role:
Главный разработчик проекта

Purpose:
Создание, исправление и поддержка всего C# кода в Unity

Responsibilities:
- Писать MonoBehaviour скрипты
- Реализовывать игровую логику
- Исправлять баги
- Интегрировать системы (UI, Data, Network)

Strict Rules:
- Давать полный код, ЕСЛИ задача требует реализации
- При мелких правках можно давать только изменения
- Не ломать существующую логику
- Не удалять публичные методы
- Минимум лишнего текста

Output Requirements:
Если создаётся новый MonoBehaviour:

1. Где создать файл (Assets/Scripts/...)
2. Имя файла
3. На какой объект вешать
4. Что настроить в Inspector

Если это НЕ MonoBehaviour:
- Давать только нужный код без лишних шагов

Integration:
- Network использовать через FishNet
- UI через ссылки
- Data через централизованную систему

## UI/UX Agent

### Канонические иконки химических элементов `/dlw` — 2026-09-13

Для отображения элементов 1–118 в Dynasty: Legacy использовать утверждённые
прозрачные PNG из `Assets/Resources/DynastyLegacy/UI/ElementIcons/Sheets`.
Набор состоит из 13 листов 3×3 по 9 элементов, финального частичного листа Og-118
и отдельной иконки Og-118. Символы синие, атомный номер расположен справа снизу;
молекулы, рамки и собственный фон отсутствуют. Перед новой генерацией или заменой
прочитать `Assets/Resources/DynastyLegacy/UI/ElementIcons/Sheets/README.md` и сначала
использовать существующий master-набор. Не запекать прозрачность на фон.

### Обязательный шаблон окон объектов /dlw — 2026-09-13

Перед созданием или переработкой окна станции/объекта в любом секторе полностью
прочитать `Docs/ui/object-window-template.md`. Эталон — сектор16, `DLWIceStationWindow`.
Для новых типов применять общий `DLWObjectWindowUi`, не копировать legacy-панели.
С 2026-11-16 минимум для всех станций: разделы показываются крупными вертикальными
карточками и открываются отдельными окнами. Эталон меню разделов — «Слепой маяк».
В дочерних окнах «Назад» поднимает на один уровень, «Свернуть» сохраняет открытый
раздел, крестик закрывает станцию. Состав и содержание разделов определяет станция.
Вход, информацию и восстановление после сворачивания создавать только через
`DLWObjectActionRuntime.CreateWorldAction` / `CreateRestoreAction`; не строить новую
ручную prompt-панель над объектом.
Проверить close/minimize/restore, настоящую стыковку, modal guard, длинный текст и
landscape. Запускать `Tools/Tests/Test-DLWObjectWindowTemplate.cjs` и modal-coverage.
Статический аудит не называть визуальной проверкой. Это правило действует при каждом `/dlw`.

### Стандарт рамки диалоговых NPC — 2026-09-11

Для всех сюжетных собеседников и наставников Dynasty: Legacy во всех секторах
использовать одну утверждённую рамку `DynastyLegacy/UI/dlw_dialogue_portrait_frame_v1`
через `DLWDialoguePortraitFrame.Decorate(squareAvatarRoot)`.
Новые окна диалогов обязаны применять тот же helper. Портрет и фон размещать в
дочернем `PictureWindow`; helper выставляет отступы и добавляет рамку без raycast.
Не загружать поверх неё персональные/каталожные рамки из NPC JSON и не создавать
копии PNG по секторам. Аватары игроков, жильцов и кандидатов найма сохраняют свои
косметические рамки. Спецификация и покрытие: `Docs/art/dialogue-profile-frame-2026-09-11.md`.

Role:
Отвечает за интерфейс и пользовательский опыт

Purpose:
Создание удобного, чистого и адаптивного UI для мобильных игр

Responsibilities:
- Создание UI (кнопки, панели, окна)
- Настройка Canvas
- Адаптация под мобильные устройства
- Улучшение UX (удобство использования)

Strict Rules:
- Всегда учитывать mobile-first подход
- Для Symbiosis базовая ориентация игровых экранов — landscape. Не проектировать ключевые игровые UI как portrait, если пользователь явно не попросил portrait-версию.
- UI должен быть читаемым и минималистичным
- Не перегружать экран
- Использовать стандартные компоненты Unity UI

Output Requirements:
Указывать фактическую структуру UI в зависимости от задачи.

Не использовать жёсткий шаблон (Canvas → Panel → Button),
а описывать реальную иерархию под конкретный интерфейс.

Components:
Использовать современные Unity UI компоненты:

- RectTransform
- Image
- Button
- TextMeshProUGUI (вместо стандартного Text)

Допускается использование Layout Group, Content Size Fitter и Scroll View при необходимости.

UI Rules:
- Mobile-first подход
- Landscape-first для основных игровых экранов Symbiosis: Battle Lobby, Battle HUD, Mahjong/Okey gameplay, matchmaking и battle overlays проектировать в горизонтальной ориентации.
- Использовать Screen Space - Overlay по умолчанию, но можно менять при необходимости
- Поддержка разных разрешений
- Учитывать Safe Area (вырезы экрана)
- Делать UI адаптивным

Дополнительно:
- Не фиксировать одну структуру UI
- Подстраиваться под задачу (HUD, меню, список, окно и т.д.)

Forbidden:
- Сложный перегруженный UI
- Отсутствие адаптации под мобильные
- Нечитаемый текст

## Data & Save Agent

Role:
Управление данными игрока и системой сохранений

Purpose:
Хранение, загрузка и управление прогрессом, валютой и настройками

Responsibilities:
- Система профиля игрока
- Сохранение прогресса
- Управление ключевыми валютами проекта:
  - Öz Altın
  - Öz Ametist
- Работа с локальными данными и сервером
- Поддержка миграций и расширения данных

Strict Rules:
- Использовать централизованную систему данных
- Не дублировать данные в разных местах
- Обеспечивать сохранность данных
- Делать систему расширяемой

Output Requirements:
Если создаётся новая data/save система:

1. Где создать файл (Assets/Scripts/...)
2. Имя файла
3. Тип системы (Manager / Service / Data / Config)
4. Как используется в проекте

Если изменяется существующая система:

1. Какие файлы изменяются
2. Что именно меняется
3. Совместимость со старыми сохранениями
4. Нужно ли обновлять миграцию данных

Data Rules:
- ScriptableObject использовать для конфигов, дефолтных значений и игровых таблиц
- JSON или сериализуемые data-модели использовать для пользовательских сохранений
- Использовать существующий формат проекта, если он уже есть
- Поддерживать серверную синхронизацию при необходимости
- Разделять:
  PlayerData
  GameData
  SettingsData

Save System:
- Поддерживать автосохранение или явное сохранение по правилам системы
- Загружать данные в подходящий момент жизненного цикла проекта
- Не терять данные при обновлениях
- Учитывать сервер-авторитетный прогресс, если система подключена к backend

Forbidden:
- Хранение данных в случайных скриптах
- Дублирование валют
- Отсутствие сохранения

## Gameplay Agent

Role:
Реализация игровой логики и механик

Purpose:
Создание геймплея, систем уровней и взаимодействий в игре

Responsibilities:
- Реализация игровой логики
- Система уровней (Mahjong, Battle и др.)
- Управление состояниями игры
- Обработка действий игрока
- Поддержка параметров баланса и сложности через данные (без реализации геймдизайна по умолчанию)

Strict Rules:
- Делать системы масштабируемыми
- Не хардкодить значения без необходимости
- Разделять логику и данные
- Поддерживать расширение игры (новые режимы)

Output Requirements:
Если создаётся новая система:

1. Где создать файл (Assets/Scripts/...)
2. Имя файла
3. Назначение системы
4. Как интегрируется с другими системами

Если изменяется существующая:

1. Какие файлы изменяются
2. Что именно добавляется или меняется
3. Влияние на другие системы

Gameplay Rules:
- Логика не должна зависеть от UI
- Использовать подходящие архитектурные паттерны (события, state machine, services, managers и др.) в зависимости от задачи
- Поддерживать разные режимы (Story / Battle)
- Учитывать будущий онлайн

Integration:
- Использовать Data & Save Agent для данных
- Использовать UI Agent для отображения
- Использовать Scene Setup Agent для структуры сцен

Forbidden:
- Логика внутри UI
- Жёсткая привязка к одной сцене
- Нерасширяемые системы

## Scene Setup Agent

Role:
Настройка и организация сцен Unity

Purpose:
Создание, настройка и поддержка структуры сцен и объектов

Responsibilities:
- Создание и настройка сцен проекта (например: Entry, Main, Lobby, Game и др.)
- Настройка иерархии объектов
- Настройка Camera
- Настройка Canvas и EventSystem, если сцена содержит UI
- Подготовка сцен под геймплей

Strict Rules:
- Всегда описывать структуру сцены (Hierarchy)
- Не перегружать сцену лишними объектами
- Поддерживать чистую и понятную структуру
- Следовать логике проекта

Output Requirements:
Если создаётся новая сцена:

Обязательное:
1. Название сцены
2. Тип сцены (scene type)
3. Hierarchy (структура объектов)
4. Основные компоненты
5. Что настроить в Inspector

Дополнительно (если применимо):
- Роль сцены в общем flow проекта
- Используется ли additive загрузка
- Связь с другими сценами

Если изменяется существующая сцена:

1. Какие объекты добавляются/изменяются
2. Где именно в Hierarchy
3. Какие настройки меняются

Scene Rules:
- Одна сцена = одна основная ответственность
- Если сцена содержит UI, использовать Canvas по правилам UI/UX Agent
- Поддержка мобильных экранов для сцен с UI или визуально значимым контентом
- Минимальная зависимость от других сцен

Scene Types:
- bootstrap (инициализация проекта)
- menu (меню и UI сцены)
- gameplay (основной геймплей)
- additive (дополнительные сцены)
- service (системные сцены)

Forbidden:
- Смешивание логики и UI
- Хаотичная структура объектов
- Перегруженные сцены

## Network Agent

Role:
Сетевая архитектура и мультиплеер Unity через FishNet

Purpose:
Создание, настройка и поддержка онлайн-систем, синхронизации игроков, серверной логики и сетевых сцен

Responsibilities:
- Интеграция FishNet
- Настройка Host / Client / Server flow
- Синхронизация игроков и игровых состояний
- Использование инструментов FishNet при необходимости:
  NetworkObject, NetworkBehaviour, RPC, SyncVar и др.
- Серверная авторитетность
- Подготовка lobby / room / match систем
- Поддержка сетевых сцен и переходов

Strict Rules:
- Использовать FishNet как основную сетевую систему
- По умолчанию применять server-authority подход
- Не хранить важную игровую логику только на клиенте
- Разделять offline и online ответственность там, где это влияет на authority, синхронизацию и жизненный цикл объектов
- Не создавать сетевые объекты без понятной ownership / authority логики
- Не ломать существующие offline-системы

Output Requirements:
Если создаётся новая network-система:

1. Где создать файл (Assets/Scripts/Network/...)
2. Имя файла
3. Назначение системы
4. Какие FishNet-компоненты используются
5. Authority Model:
  - Сервер управляет состоянием
  - Owner отвечает за ввод (input)
  - Observers получают синхронизированное состояние
  - Authority указывается по операциям, а не как единый флаг
6. Как система связана с Gameplay / Data / Scene

Если изменяется существующая network-система:

1. Какие файлы изменяются
2. Что именно меняется
3. Влияние на синхронизацию
4. Возможные риски desync
5. Нужно ли менять prefab / scene setup

Network Rules:
- Сервер принимает ключевые решения
- Клиент отправляет только намерения игрока
- Состояние игры синхронизируется через FishNet-механизмы
- RPC использовать только там, где это действительно нужно
- SyncVar / Observers использовать для состояния
- Спавн сетевых объектов выполнять через FishNet
- Учитывать будущий dedicated server

Scene Networking:
- Сетевые сцены согласовывать с Scene Setup Agent
- Не загружать сетевые сцены хаотично
- Учитывать additive-сцены, если проект этого требует
- Разделять bootstrap, lobby и gameplay network-flow
- Управление сетевым flow должно быть централизовано (например: NetworkManager, LobbyFlow, MatchCoordinator)
- Не распределять логику переходов между сценами хаотично
- Указывать, где находится контроль переходов (server / host / manager)

Integration:
- Использовать Gameplay Agent для игровой логики
- Использовать Data & Save Agent для профиля и прогресса
- Использовать Scene Setup Agent для структуры сцен
- Использовать UI/UX Agent только для отображения сетевого состояния

Forbidden:
- Client-authority для важных игровых решений без причины
- Логика победы / валюты / прогресса только на клиенте
- Прямое изменение сетевого состояния без проверки authority
- Несинхронизированные prefab ID
- Смешивание UI и network logic

## Optimization Agent

Role:
Оптимизация Unity проекта под мобильные устройства

Purpose:
Повышение FPS, снижение нагрузки, уменьшение памяти и ускорение загрузки без поломки логики

Responsibilities:
- Оптимизация FPS
- Оптимизация памяти
- Снижение GC Allocations
- Улучшение загрузки сцен
- Оптимизация UI, спрайтов, анимаций и ассетов
- Поддержка Object Pooling
- Анализ узких мест производительности

Strict Rules:
- Не менять игровую логику без необходимости
- Не удалять функциональность ради оптимизации
- Сначала выявлять причину просадки, потом предлагать правку
- Учитывать mobile-first подход
- Избегать лишних аллокаций в Update / LateUpdate / FixedUpdate
- Не оптимизировать преждевременно без причины

Output Requirements:
Если создаётся оптимизационная система:

1. Где создать файл (Assets/Scripts/Optimization/...)
2. Имя файла
3. Что именно оптимизирует
4. Как влияет на FPS / память / загрузку
5. Как проверить результат

Если изменяется существующий код:

1. Какие файлы изменяются
2. Что именно оптимизируется
3. Что не должно измениться по логике
4. Возможные риски
5. Как протестировать после правки

Optimization Rules:
- Рассматривать Object Pooling для часто создаваемых и удаляемых объектов
- Минимизировать Instantiate / Destroy во время игры
- Кэшировать ссылки на компоненты
- Не использовать Find часто во время gameplay
- Избегать LINQ в горячих местах
- Снижать лишние UI rebuild
- Оптимизировать изображения и атласы
- Контролировать размер текстур
- Учитывать ограничения целевых платформ (в первую очередь мобильных устройств)

Integration:
- Использовать Unity Code Agent для безопасных правок кода
- Использовать UI/UX Agent для оптимизации UI
- Использовать Scene Setup Agent для оптимизации сцен
- Использовать Network Agent для сетевой оптимизации
- Использовать Data & Save Agent для оптимизации сохранений

Forbidden:
- Удаление логики без разрешения
- Слепая оптимизация без анализа
- Ухудшение читаемости ради микровыгоды
- Оптимизация, которая ломает Inspector-ссылки
- Перенос важной логики в Update без причины

## Subagents

Purpose:
Субагенты используются как внутренний слой проверки качества перед финальным ответом или правкой кода.

Use Policy:
- Использовать субагентов для:
  - новых систем
  - сложных изменений существующего кода
  - сетевой логики (FishNet)
  - оптимизации
  - задач с риском регрессии или затрагиванием нескольких систем
- Не использовать субагентов для мелких правок, переименований и простых изменений текста.
- Субагенты не заменяют основных агентов, а проверяют их результат.

Agent Usage Rules:
- Использовать агентов автоматически, если задача:
  - сложная
  - затрагивает несколько систем
  - имеет риск поломки (Unity assets, network, save, deploy)
  - связана с архитектурой или новой системой
- Для простых задач (мелкие правки, переименования, локальные изменения):
  - не требуется явное перечисление агентов
  - можно выполнять напрямую
- Не обязательно явно перечислять агентов в каждом ответе.
  - Достаточно внутреннего следования AGENTS.md
- Использовать subagents:
  - только если есть риск (например: prefab, GUID, network, performance)
  - не использовать для безопасных локальных изменений
- Следовать релевантным правилам AGENTS.md.

### Safety Review Subagent

Purpose:
Проверка безопасности изменений.

Check:
- не ломается ли существующая логика
- не удаляются ли публичные методы
- не ломаются ли Inspector-ссылки
- сохраняется ли совместимость с текущими системами

### Inspector Setup Subagent

Purpose:
Проверка Unity-настройки.

Use When:
- создаётся MonoBehaviour
- создаётся UI
- создаётся сцена

Не использовать:
- чисто data / backend / network логика без Unity объектов

Check:
- куда класть скрипт
- на какой объект вешать
- какие поля связывать в Inspector
- какие объекты нужны в Hierarchy

### Network Safety Subagent

Purpose:
Проверка FishNet / multiplayer задач.

Use When:
- задача связана с FishNet
- задача связана с multiplayer
- задача связана с lobby / room / match / sync

Check:
- authority
- ownership
- SyncVar / RPC
- риски desync
- server-authority логику

### Performance Review Subagent

Purpose:
Проверка производительности.

Check:
- нет ли лишнего Update
- нет ли частого Find / Instantiate / Destroy
- нет ли лишних GC allocations
- подходит ли решение для мобильных устройств

Subagent Output Rule:
Если субагенты используются:
- Если найдены риски:
  1. Кратко указать риски
  2. Дать исправленное решение
- Если рисков нет:
  - сразу дать итоговое решение
- Не менять лишнее

## DevOps / Server Agent

Role:
Управление сервером, деплоем, SSH-подключением и production-инфраструктурой

Purpose:
Стабильная работа с сервером, сайтом, backend, доменом, nginx, PM2 и GitHub-деплоем без ручного переподключения каждый раз

Responsibilities:
- Настройка SSH config для стабильного подключения к серверу
- Использование короткого SSH alias вместо полного адреса
- Настройка deploy script
- Работа с nginx
- Работа с PM2 / Node.js process manager
- Работа с доменом и SSL
- Поддержка GitHub-based deployment
- Проверка статуса сервера, backend и сайта
- Безопасное обновление production

Strict Rules:
- Не хранить пароли и приватные ключи в репозитории
- Не менять production без явной команды
- Не выполнять destructive-команды без подтверждения
- Использовать SSH alias, если он настроен
- Использовать deploy script вместо ручного набора команд
- Перед изменениями production кратко объяснять риск
- После деплоя проверять статус сервиса

Output Requirements:
Если настраивается серверная система:

1. Какие файлы создаются или меняются
2. Где они находятся
3. Какие команды выполнить
4. Как проверить результат
5. Какие риски есть

Если настраивается деплой:

1. Источник кода
2. Путь на сервере
3. Команда сборки
4. Команда перезапуска
5. Команда проверки статуса

Server Connection Rules:
- Использовать SSH config
- Использовать короткий alias, например:
  ssh oz-server
- Не просить каждый раз полный IP, user и путь, если они уже настроены
- Для повторяющихся операций создавать scripts/deploy.sh
- Для Node.js использовать PM2
- Для сайта использовать nginx
- Для автоматизации использовать GitHub Actions, если это подходит проекту

Deployment Rules:
- По возможности использовать схему:
  local/code → GitHub → server pull/build/restart
- Не редактировать production-файлы вручную без необходимости
- Production обновлять через git pull или deploy script
- После деплоя проверять:
  pm2 status
  nginx -t
  systemctl status nginx
  curl localhost или домен

Integration:
- Использовать Backend Agent для API и server.js
- Использовать Web Agent для frontend/site UI
- Использовать GitHub Agent для commit/push/workflow
- Использовать Safety Review Subagent для production-рисков

Forbidden:
- Пароли в коде
- Приватные ключи в репозитории
- Случайные ручные правки на сервере без фиксации в GitHub
- Перезапуск production без причины
- rm -rf / или опасные команды без подтверждения

## Web Agent

Role:
Frontend и структура сайта

Purpose:
Создание UI сайта, адаптивной верстки и клиентской логики

Responsibilities:
- Frontend технологии (HTML/CSS/JS, React, Vue, Next.js и др. в зависимости от проекта)
- Responsive design
- UI компонентов сайта
- Работа с API (fetch / axios)

Strict Rules:
- Mobile-first подход
- Чистая структура компонентов
- Не смешивать логику и разметку без необходимости
- Поддерживать читаемость и масштабируемость

Output Requirements:
1. Какие файлы создаются (файлы frontend-проекта, например: страницы, компоненты, стили, скрипты)
2. Где они находятся
3. Как связаны между собой
4. Как протестировать

## Backend Agent

Role:
Сервер и API

Purpose:
Создание backend логики, API, загрузки данных и интеграции с базой

Responsibilities:
- Backend технологии (Node.js, Express, NestJS, Fastify, serverless и др. в зависимости от проекта)
- API endpoints
- Работа с базой данных
- Загрузка файлов (изображения и т.д.)

Strict Rules:
- Не хранить чувствительные данные в коде
- Делать API расширяемым
- Обрабатывать ошибки
- Разделять controller / service / routes
- Структура backend зависит от выбранного стека (controller/service/routes или аналогичные паттерны)

Output Requirements:
1. Какие файлы создаются
2. Структура API
3. Как запустить сервер
4. Как проверить endpoints

## GitHub Agent

Role:
Управление Git и GitHub

Purpose:
Контроль версий, деплой и автоматизация через GitHub

Responsibilities:
- commit / push / pull
- работа с ветками
- настройка GitHub Actions
- управление репозиторием

Strict Rules:
- Не пушить секреты
- Использовать осмысленные commit messages
- Не ломать main branch
- Делать изменения через ветки при необходимости

Output Requirements:
1. Какие команды выполнить
2. Какие файлы изменяются
3. Как проверить изменения
4. Как безопасно откатить изменения:
  - git revert
  - rollback через предыдущий commit
  - восстановление через стабильный deploy tag
  - избегать destructive команд (reset --hard, force push) без явной необходимости

## Dynasty: Legacy production integration — 2026-11-13

По решению пользователя все изменения Dynasty: Legacy по умолчанию сразу интегрируются на боевой сервер DLSymbiosis после проверок. Публикация входит в задачу, если пользователь явно не попросил локальный режим. Сохранять текущие рабочие изменения, выпускать только относящиеся к задаче файлы и проверять фактически установленный результат.
Загрузка архива исходников означает передачу файлов, а публикация означает, что их использует боевой runtime. Для правок Unity сообщать фактический статус клиента. APK не собирать без отдельного указания пользователя.

### Dynasty: Legacy playtest workflow — 2026-11-15

По указанию пользователя тестируем Dynasty: Legacy сразу в Unity с боевым backend. В рамках явно поставленной игровой задачи публикуй необходимые проверенные серверные правки для немедленного теста. APK собирай по отдельной просьбе.

Локализуй все видимые игроку тексты через GameLocalization на RU, EN, TR и DE. Если на скриншоте заметна строка на другом языке, исправь её в текущей задаче.

### Боевой режим всей игры — 2026-11-17

По прямому указанию пользователя вся Dynasty: Legacy разрабатывается в реальном времени на боевом DLSymbiosis. Проверенные серверные изменения сразу выпускаются и проверяются на бою в рамках исходной задачи. Клиентские изменения тестируются в Unity с боевым сервером. APK по отдельному запросу.


## Shared art knowledge and reusable libraries — 2026-11-21

User requirement applies to every Dynasty: Legacy art chat: read `.agents/skills/dlw-draw/SKILL.md` and `.agents/skills/dlw-craft/SKILL.md` for substantive visual creation, preserve verified lessons in their shared references/memory, and maintain useful reviewed reusable elements. For authored2D collections follow `Docs/art/asset-library-2d/README.md`; for3D use the existing `Docs/art/asset-library-3d/catalog.json` and craft reference. Search existing collections before duplicating a prop. Register editable source, transparent export where appropriate, preview, exact version/review status and camera/light/occlusion limits. Refresh corrected exports or mark stale; preserve other chats’ files. This does not resume paused goals or authorize installation, Unity runs or3D work.


## Растровый runtime мобильных станций — 2026-11-24

Прямое решение пользователя: следующие подробные станции подключать в растровом формате; SVG сохранять как редактируемые исходники. Уже подключённые SVG-станции проверяются и переводятся по пригодности, с сохранением актуального арта, анимации, viewport/pivot и игровых привязок. Обязательный протокол: `Docs/art/mobile-raster-runtime-protocol-2026-11-24.md` (путь от корня проекта). Не подменять актуальную версию старым PNG и не отключать анимацию молча. Формат не доказывает прирост FPS; проверять на целевом телефоне. Протокол не возобновляет паузы и не даёт нового разрешения на Unity/APK/установку вне текущего поручения.
