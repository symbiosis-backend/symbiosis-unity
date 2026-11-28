# Dynasty: Legacy — карта связей механик
2026-11-28 Unity/backend LOCAL, M20/M28: пользователь выбрал эквивалентные Apple IAP
для общего аккаунта. Подготовлены четыре consumable OzAmetist 50/120/300/700 и
семидневный non-renewing no-ads pass, серверный appAccountToken/JWS/idempotent ledger,
клиентская проверка до ConfirmPurchase и восстановление профиля. Sandbox QA не
начисляет товары на production. Android verifier сохранён. Офлайн компиляция клиента
с Unity IAP 5.0.4 прошла; это не StoreKit/device QA. Сервер не опубликован, товары и
Paid Apps договор Apple не оформлены. Node22 migration требует отдельной изолированной
проверки. [Границы](../releases/2026-11-28-ios-crossplatform-purchases.md).

2026-11-28 Unity LOCAL, M01/M16/M29: стартовый квест теперь ведёт через полный
обзор → выбор подсвеченного улья № 1 → «Войти» → автоподлёт и штатную стыковку.
Убраны обязательные ручной подлёт, кнопка маршрута и отдельное упражнение zoom-in.
Локальные стандартные квестовые переходы выбирают зарегистрированную станцию;
явные сценарные маршруты и межсекторные переходы сохраняют прежнее управление.
Награда/серверное завершение требуют реального входа, tutorial prefs не заменяют их.
RU/EN/TR/DE обновлены. StationMapQuestLessonCheck.ValidateAll PASS/exit 0 в отдельной
Unity: обзор, выбор, камера, геометрия; физические жесты/докинг требуют Play/device QA.
Без APK/публикации. [Контракт](first-camera-lesson-2026-11-28.md).

2026-11-28 Unity LOCAL preparation, M01: добавлен отдельный iOS target полного
thin-content pipeline, iOS manifest/cache namespace и однократный remount после
первой полной докачки. Editor остаётся локальным. iOS session persistence переведён
на Keychain с revocation tombstone; Android поведение сохранено. UBA callback
разрешает миграцию только cloud batch/iOS или существующие release snapshots;
исходный Editor не мигрируется. iOS пакеты/IPA/TestFlight ещё не собраны/проверены,
публикация не заявлена. [Проверки и оставшиеся gates](../releases/2026-11-28-ios-app-store-preparation.md).

2026-11-28 Unity LOCAL, M01/M16/M29: single-tap station selection replaces automatic
proximity rows: silhouette highlight + temporary camera fit/focus + actions together.
Blank-space cancels; action returns close ship view, remote enter queues flight then
original guarded docking callback. Info stays read-only; other services keep proximity
gates. NPC selection/window restore stay separate; manual zoom, drag/pinch/menu/modal,
dynamic target/character and owned-route cancellation handled. Final isolated flow +
geometry + camera checksPASS/exit0, including inactive-host nearby-only services,
close ship view and consume-before-callback exact-once. No server,
APK or public artifact changes. [Contract](station-selection-flow-2026-11-28.md).

2026-11-28 Unity LOCAL, M29/M16: station obstacles and autopilot share actual
Sprite tight-mesh hull rather than hand-authored ellipses when valid; preserveAspect,
rotation/scale, actor clearance, NPC steering, compound dedup and FullRect/stale
source fallback. Generic configured-obstacle hookup; actual5main Sector34 station
meshes verified (246/228/189/347/222vertices). Final isolated geometry/input compile/check
PASS including actual5profile binding, source-pick and expanded-AABB guards. No Play/device dockingQA,
no server/APK/pack publication. [Contract](station-silhouette-collision-2026-11-28.md).

2026-11-28 13:10 Europe/Istanbul, M01: Google Play Console refreshed:100047/1.0.30
is latest PRODUCTION with100% rollout, no unpublished changes, publication28Nov.
Earlier pending-review checkpoints below are superseded. Phone update/Google login
not tested in this status check. New camera tutorial and station contour work remain LOCAL.

2026-11-28 Unity LOCAL, M29/M01: mandatory first-camera lesson before first-hive
navigation: start near, explicit full-sector zoom OUT and settled view, then one
user zoom IN. Existing fingerprint art animated as noninteractive overlay; own
modal excludes only itself from camera input blocking, flight remains held. State
scoped to account+character, first-step replay clears it; existing completed
navigation lessons are not reset. Keyboard main+/− and numpad+/− added alongside
pinch/wheel, ignored while typing in input fields or other modals. Four languages.
Implementation: DLWFirstCameraLesson, DLWOrbitalZoomController.Gestures,
DLWCollapsibleHudColumns.GuideWelcome/QuestNavigationLesson, DLWSlumsRuntime.
No quest progress/reward/server mutations. Isolated compilation and input-handler/
asset checkPASS; physical keyboard/pinch/phone/visualQA not yet performed.
Global modal check currently fails in unrelated DLWOkeyGame.Help.cs:30.

2026-11-28 M01 LOCAL Editor authoring bypass: FullGameContentService disabled
Validation in isolated Unity passed: compilation + LocalContentEditorCheck gates,
local Entry and all six actual Sprite assets. Main open Editor Play not run by agent.
under UNITY_EDITOR; legacy pilot/catalog/label downloads also skipped, readiness
gates return immediately. FullGameResourceProvider uses local Resources plus
AssetDatabase fallback for the six migrated HomeInteriors sprites during Edit
AND Play Mode. DLWHomeContentSprites routes Editor to that provider. Entry/scenes
remain local in the main project. Android/player behavior and submitted100047
artifact unchanged; no server/catalog changes. LocalContentEditorCheck validates
gates/local Entry/six actual Sprite assets; real main-project Play QA separate.
2026-11-28 M01 latest100047/1.0.30 SUBMITTED to Google Play production release9.
FGS declaration saved with privacy-cropped actual phone video, blocker cleared;
explicit send-for-review confirmed, Console shows changes under review/quick
checks. Full rollout100%, existing countries;80.1MB initial /52.4MB update estimate.
NOT yet Google approved/public. Two diagnostic warnings only, no device loss.
No cache/data wipe. Google Play OAuth In production already configured; real
sign-in deferred by user until release. Release document contains exact evidence.
2026-11-28 M01 latest100047 BUILT/VERIFIED/UPLOADED to production draft9; NOT
submitted or public. Play reports80.1MB initial install (-1.08GB), no device loss.
BLOCKER: foreground dataSync declaration requires video of actual download and
notification/Pause. Demo100048 same-code APK built; phone disconnected, reconnect
requested, no data cleared. Do not bypass declaration/remove requested background
feature. Final AAB and tests in Docs/releases/2026-11-28-1.0.30-thin-client.md.
2026-11-28 M01 LOCAL release candidate100047/1.0.30: thin signed production AAB
readiness review: first completed AAB not uploaded; rebuilding after moving
one-time remount BEFORE first ready=true/callback publication, so profile/battle
assets cannot be instantiated then destroyed by bundle unload. Marker test PASS.
Google Play Android OAuth registration + public In production audience now saved
with explicit user approval; live server Web audience parity PASS, no backend
changes. User defers actual Google sign-in until after Play release.
2026-11-28 M01 LOCAL release candidate100047/1.0.30: thin signed production AAB
build started in isolated snapshot. Loading overlays RU/EN/TR/DE display percent,
known package counts/remaining and ETA; speed/byte totals hidden, internal estimator
unchanged. First complete verified/mounted install writes an atomic persistent marker
then reinitializes cached content before Entry, once; no native Activity restart
(Unity destroy can kill its process). Main Editor untouched, published261packs unchanged.
Google Play production draft9 has four localized notes; AAB not yet uploaded/released.
Implementation: FullGameContentBoot/Service/FirstInstallRestart, FullGameLoadingOverlay,
RemoteContentProgressOverlay/Localization. Build: Build-ThinPlayRelease-100047.ps1.
Device restart QA remains pending; details Docs/releases/2026-11-28-1.0.30-thin-client.md.
2026-11-28 M01 CURRENT testphone100046: user rejected experimental100045
HttpEngine performance; ordinary HttpURLConnection restored, actualnative log
verified. Userrequestedfullcachewipe: uninstall/cleaninstallSUCCESS, cache0/261
retained0, NOUSBpriming. Newdesign/provider fix retained; stabletwo-window
admission remains. ExperimentalAPI34 transport not enabled by normalfactory.
Publiccontent/server/Play unchanged. Evidence restored-download-100046-20261128
and CURRENT-ACCELERATION-20261128.md; olderentries below are history.
2026-11-28 M01 Android100044 INSTALLED on testphone: SVG mainGameObject→Sprite
compatibility restored current auth/language design (actual screenshots + install
log); source/payload/109scenes freshness audit complete. Native stable-admission
policy+timings included, Java regression tests PASS. After UI QA USB-seeding,
user explicitly requested uninstall/cachewipe/reinstall: ADB uninstall SUCCESS,
fresh install100044 SUCCESS, actual native cache0/261 retained0 and Internet
transfer4→6 positive confirmed. NO USB cache seeding in this final fresh run.
No controlled speed-gain claim, Play/server/content unchanged. Google auth remains
unfixed: live OAuth Android package lacks.dev; correction form prepared not saved.
See Docs/optimization/full-content-2026-11-28/CURRENT-ACCELERATION-20261128.md.
2026-11-28 M01 verified installed Android100042: native dataSync foreground
service + existing range/SHA cache. Phone52c08866 background interval
1795851499–1795851535 recorded positive payload window and foreground service
before/after. Evidence: Builds/Android/background-download-100042-20261128/
background-baseline-result.json + background-baseline-native.log.
100043 native adaptive stability correction/timing instrumentation IN PROGRESS;
not yet installed or proven faster. Published261packs unchanged; no new service,
server tuning or Play release. Older BUILDING/LOCAL entries below are history.

2026-11-28 M01 Android test100040 BUILDING: adaptive parallel coordinator
(4 initial, admission1–8, range/SHA/retry/drain), wire-only aggregate speed and
completed/total/remaining packs. Fourteen localized loading slides, menu-style
space/star trails and bare side arrows. Reuses published full-game-v1 content
without rebuilding packs; existing partial/full phone cache is retained.
Policy/progress tests PASS; earlier adaptive Unity compile PASS; final APK/device
verification pending. [Build receipt](../optimization/full-content-2026-11-28/accelerated-apk-100040.md).
2026-11-28 M01 Android static LIVE + test APK100039:261 raw packs/3703resources/
109scenes,1167272299bytes first download; server hashes/all public HEAD sizes,
manifest exact bytes/Range206 PASS. APK127537037bytes,V2/CRC PASS,onlylevel0,
no remote packs embedded; installed and started on phone, real2%/22.2MB observed.
Full download/gameplay phone QA pending; Windows packs not published; Play unchanged.
Subsequent gallery/UI/adaptive-source work is LOCAL for a future test client.
[Evidence and scope](../optimization/full-content-2026-11-28/README.md).

2026-11-28 Unity LOCAL source, M29/M01: камера переведена с меню/+− на два пальца и колесоПК. Один pinch/spread=одна прежняя ступень с отпусканием обоих пальцев; старые6уровней/обзорвсегосектора/V2prefs/слежение сохранены. Camera launcher/старыеcameraquickslots сняты, обучение4языка обновлено; modal/UI/release guards. [Контракт](orbital-camera-gestures-2026-11-28/README.md). Статические проверки только; Unity/компиляция/Play/APK/backendrelease не выполнялись.


2026-11-28 Unity LOCAL, M01: полный thin-client переводит gameplay Resources и
enabled scenes в скачиваемые raw AssetBundles; локально остаются ContentBootstrap,
точное intro, loader UI/fonts/preview art. Typed resource facade, SHA256/resume cache,
remote Entry readiness gate и защита от случайной fat Android сборки подключены.
Полный тестовый APK/публикация пакетов пока IN PROGRESS; Play не меняется.
[Статус и проверки](../optimization/full-content-2026-11-28/README.md).

2026-11-28 Unity LOCAL, M01: home-content pilot `dlw-home-interiors-v1` вынес
шесть фонов жилья из Resources в RemoteContent с сохранением GUID. Явные
catalog/download/preload cache, fail-closed Retry overlay и ожидание в
ProfileBootstrap/SceneNavigator подключены до игрового контента; механики жилья,
экономика, saves и backend не менялись. Content-only builds и binary catalog validation Windows/Android PASS; static delivery LIVE: `/downloads/content/home-interiors-v1/{StandaloneWindows64,Android}/catalog.bin`, HTTP200/SHA256 PASS. Ручной Unity Play PENDING; APK/Play не собирались. [Паспорт и Unity QA](../optimization/home-content-pilot-2026-11-28/README.md).

2026-11-24 Unity LOCAL, M01: по решению пользователя убрана общая карта космоса.
Кнопка HUD сразу открывает карту Империи; выбор SpaceMap и переключатель
ToggleKnownCosmosMap удалены, создание внешнего атласа больше не вызывается.
Сектора101–143/36, сцены, врата, соседство и навигационные маршруты сохранены.
Игрок может исследовать внешние сектора перелётами без общей пространственной схемы.
Backend не менялся; новая APK не собиралась. Это изменение интерфейса, не защита
данных графа от анализа модифицированного клиента.


2026-11-22 Unity LOCAL source, M19/M29: активный сборщик Аси
`slums-hive-scrap-collector-01` получил авторский vector10/motion13 (23 слоя).
Фактическая скорость управляет выдвижением двигателей. Существующий tractor target
подходит к передней точке приёма; локальный цикл клешней завершает загрузку перед
прежним server-authoritative `collect_asya_scrap`. На ошибке исходный debris
восстанавливается, занятый цикл блокирует новый target; награда/capacity и backend
не менялись. Зависимости: `DLWAsyaCollectorV10Visual.cs`, `DLWSlumsRuntime.cs`,
`DLWSlumsHiveVectorImporter.cs`, `Resources/DynastyLegacy/AsyaCollectorV10`.
Статический source-review пройден; Unity/import/компиляция/тесты/сборка не запускались.
[Протокол установки](../art/asya-collector-v10-installation-2026-11-22.md).


2026-11-22 Unity LOCAL source, M29. Общая стартовая player life-support capsule
обновлена до выбранного векторного runtime v45: 35 SVG-слоёв, плавное раскрытие
плавников, радиаторов, датчиков, выдвижного двигательного блока, больших кормовых
крыльев и парные RCS-струи. Полная существующая скорость доступна только после
`min(open,radiator,probe,extension,slide) >= 0.985`; до
этого локальный предел не выше 0,80, после latch коэффициент плавно достигает 1,0.
Базовые 820, input target, backend и баланс кораблей не менялись. Gate действует
только для общей стандартной капсулы игрока; это не механика сектора 34.
Источники: `DLWPlayerCapsuleV23Visual.cs`, `DLWSlumsRuntime.cs`,
[установка v45](../art/player-capsule-v45-installation-2026-11-22.md).

2026-11-20 Backend LOCAL / Unity LOCAL, M05/M19/M28. Новые домашние `sleep`
длятся 300с и сохраняют +40 отдыха. Раннее завершение доступно через verified
rewarded ad либо атомарное списание 3 VLT; SSV/клиент не начисляют награду сами.
Natural/cancel/ad/VLT сериализуются одной activity receipt, поэтому награда и
валюта не дублируются. Старые receipts сохраняют свои `ends_at/created_at/gain`.
Контракт: `services/hive-services.js`, `services/imperial-residency.js`,
`DLWMissingChildQuest.cs`, [решение KDN](../../../symbiosis-backend/docs/kdn/library/decisions/home-sleep-duration-and-skip-2026-11-20.md).

2026-11-20 Backend LOCAL / Unity LOCAL, M05/M19/M22. Во время активного сна
доступна ежедневная викторина по сектору 34: 30 канонических вопросов,
4 server-shuffled варианта, RU/EN/TR/DE, 3 SOL за правильный ответ. Прогресс общий
между снами и персонажами и ограничен уникальными UTC-day receipts: максимум
90 SOL/день. Клиент не знает correctIndex до ответа и не начисляет награду.

2026-11-20 Backend LOCAL / Unity LOCAL, M05/M19. Домашний `sleep` и
`full_sleep` можно остановить до серверного срока: клиент повторяет
`home_activity_cancel` с исходной квитанцией, backend под блокировками начисляет
отдых пропорционально только серверному elapsed и возвращает идемпотентную
квитанцию. Естественное завершение и отмена взаимоисключаются; гигиена, жильё,
склад и исходный `gain` не меняются. Контракт:
`services/hive-services.js`, `services/imperial-residency.js`,
`DLWMissingChildQuest.cs`, [Быт в Сотах](../../../symbiosis-backend/docs/systems/hive-services.md).

2026-11-16 Backend LIVE / Unity LOCAL, M10. Бонус первой выполненной работы Сэма +10 SOL резервируется при сдаче по аккаунту и дате UTC. Выплата входит в единственную квитанцию награды, квалификацию и опыт не меняет. Источник: `slums-logistics-work.js`. [Сектор 34](../sectors/34-shadows-sector.md).

2026-11-16 Backend LIVE / Unity LOCAL, M10. Две работы Сэма используют предметы в личном инвентаре и присутствие у станции. Прирост логистики начисляется после сдачи и ограничен текущим пределом квалификации. Рекламный вариант награды требует подтверждения Google AdMob. Контракт: `slums-logistics-work.js`, `character-professions.js`, `DLWMissingChildQuest.cs`. [Сектор 34](../sectors/34-shadows-sector.md).

2026-11-16 Backend LIVE / Unity LOCAL. Срочная доставка Сэма в секторе 34 использует серверный срок, одноразовый штраф репутации и часовой интервал между попытками. Таймер и маршрут считывают текущий статус персонажа. [Сектор 34](../sectors/34-shadows-sector.md). Реализация: `imperial-residency.js`, `DLWMissingChildQuest.cs`.

2026-11-15 Backend LIVE / Unity LOCAL, M06. Оплата роскошного пайка рекламой на Android использует AdMob SSV, одноразовый билет персонажа и обычный склад таверны. Подписанная проверка Google прошла на боевом URL. Фактический показ и получение пайка проверяются на Android. Реализация: `crew-tavern-services.js`, `DLWCrewTavernRuntime.cs`, `GoogleMobileAdsProvider.cs`.

2026-11-11 Backend LOCAL M30/M35. Резервная медицина использует
диагностический ИИ, одну койку на фракцию, физические припасы и энергию.
Медики первыми получают доступ к очереди. Частичная работа на воде и
пище Теней разрешена в сознании от 20% HP с коэффициентом 0,5.
[Правила и статус](../../../symbiosis-backend/docs/kdn/library/decisions/reserve-diagnostic-core-and-restricted-work-2026-11-11.md).


2026-11-11 Backend LIVE. Ожидающая лёд медицинская миссия
Теней влияет на выбор груза платного рейса 32 → 36. Выбор
учитывает уже отправленный лёд и использует свободные партии
после удержаний. 66/66 локально, 53/53 на боевых зависимостях.

2026-11-11 Backend LIVE. Текущий блокер добычи, связанный с экипажем,
учитывается при равной тяжести травм. Клиника сверяет корпус и
действующее назначение. Локальная проверка 134/134, на копии
боевого образа 42/42. На снимке тика 130303 бригадир добытчика
получил первое место среди четырёх пациентов с одинаковой тяжестью.

2026-11-11 Backend LIVE. При назначении курса имперская клиника
использует зафиксированное состояние пациента. Для травмы при
95–99% HP у пациента в сознании базовый курс длится 30 минут вместо
120. Порог считается от максимального HP. Модификатор клиники
применяется к обоим курсам. Очерёдность, расходники и таймеры уже
назначенных курсов сохраняются. На копии мира два тика без ошибок,
сверено 130 старых курсов. Локальная совместная проверка 133/133.

2026-11-10 Backend LIVE, 66013. После завершения рейса клиники пилот
003 погрузил ранее зарезервированную шину партии 197 и возвращается
на Аурион. Пилот 002 везёт один готовый комплект в депо 16. Рейс
концентрата для новой партии шин пока не назначен. В HUB два комплекта.

2026-11-10 Backend LIVE, 66007. После рейса ячеек пилот 002 вышел
за одним физическим ремкомплектом металлургии для депо 16 (рейс 66005).
003 занят кислородом клиники, 004 после рейса 74 получил экспорт пищи 75.
Диспетчер Volta теперь ждёт свободного пилота. Концентрат ещё на Mnemos,
серебро и шины не выпущены.

2026-11-10 Backend LIVE, 65995. Запрос концентрата Mnemos → Volta
дошёл до диспетчера, но сохраняется приоритет критического снабжения.
002 везёт ячейки в депо, 003 закупленный кислород в клинику, 004 на
экспорте пищи 74. 005/006 ожидают доступного медика. Концентрат ещё
не погружен, центральный склад держит два ремкомплекта.

2026-11-10 Backend LIVE. При подтверждённой заявке ремонта каравана
снабжение Volta учитывает до двух стадий сырья для медной шины:
концентрат → серебро → шина. Рейс по реальному остатку может получить
приоритет раньше обычного сырьевого рейса, штатные допуски сохраняются.
На 65988 у Mnemos 9540 концентрата, на Volta нет серебра. 65/65 на
точном кандидате `243ba9546195e63fa694887bde22da2d38def7b43e2888448a56dd09b1d03f07`.
Фактическая погрузка после выпуска ещё не подтверждена.

2026-11-10 Backend LIVE, 130153 / 65984. После выпуска приоритета
причала планировщик фиксирует циклы без ошибок. На 32 три топлива и
нет комплекта. На центральном складе два комплекта, один физически
доставлен в металлургию отдельным рейсом. У Volta шесть меди,
свободного серебра и шин нет. Новая партия и экспорт пока не начаты.

2026-11-10 Backend LIVE. Рейс 73 доставил один ремкомплект на станцию 32,
квитанция `fm32-receipt:ebe294115490ce9ac9cf08194fdd019b740b`. До ремонта
его купила Чёрная Орбита по сделке 0004. Планировщик теперь даёт ожидающему
каравану провести штатное обслуживание по физическому складу перед закупкой
Орбиты. Сделка 0004 сохранена. 64/64 локально, боевой файл
`38c8d3708ab49e7103f7848625786b5d8eb5c4de8f9c22839c8165cfaff99d55`.
Новый комплект и начало ремонта ещё не подтверждены.

2026-11-10 Backend LIVE, клиент в тестовом APK. Голос рядом через Vivox: кнопка
«Микрофон» в разделе «Системы → Другое» использует оформление HUD и общий
раскладочный слот `proximity-voice` в `DLWCharacterQuickSlotsRuntime`.
При разблокированной раскладке кнопка переносится в боковой или нижний слот.
В клиентских исходниках короткое нажатие слота включает передачу, повторное
выключает. Слот показывает «ВКЛ», «ВЫКЛ» или «НЕТ СВЯЗИ»; активное
состояние зелёное. Клиент проверяет подключение к позиционному каналу
и автоматически переподключается при его потере. Окно, перетаскивание,
потеря фокуса или смена сектора прекращают передачу.
Провайдер токенов назначается после запуска Unity Services, когда SDK уже
создал экземпляр Vivox, и до подключения Vivox к каналу.
Дистанция и серверный контракт `/dynasty/world/voice/session` сохраняются:
слышимость до 640 игровых единиц, затухание после 32. Backend подписывает
только позиционный канал с этими параметрами и отклоняет увеличение радиуса.
позиция из активной пешки, выход из канала при смене игрового подключения.
Backend `dynasty-proximity-voice.js` ограничивает выдачу токенов свежим
присутствием и текущим сектором, ключ хранится на сервере. Флаг
`DLW_PROXIMITY_VOICE_ENABLED` включён на production. Серверный тест прошёл,
публичный запрос без игровой сессии получает 401. Сборка
`Dynasty-Legacy-Voice-HUD.apk` с прежним режимом удержания прошла проверку
подписи и разрешения микрофона.
Слышимость между двумя клиентами требует отдельного игрового прогона.

2026-11-10 Backend LIVE, 65958. Центральный склад принял оба комплекта
рейса 65947, запас 5. Пилот 004 после клинического допуска назначен
на экспортный рейс `imperial-hightech-export:repair_kit:73` с одним
комплектом на станцию 32. Рейс на этапе запроса, погрузка ещё впереди.

2026-11-10 Backend LOCAL. Парус Меридиана на обычном рейсе 32→36
берёт энергию у станционного ретранслятора за одну подтверждённую
энергоячейку. Бортовой заряд для обратного рейса и износ сохраняются.
Включение `DLW_MERIDIAN_SAIL_ENABLED=1` по умолчанию выключено.
57/57 проверок. Приводы Солариса и Теней и обратное покрытие не подключены.

2026-11-10 Backend LIVE, 65934. После отдельного рейса стали Аурион
запустил обычную партию ремкомплектов `production:pilot.manufacture.repair_kit.v1:65931`
до 1794324602. Два комплекта защищённой партии 195 выпущены отдельно
и ожидают транспорт депо 16. В центральном складе три комплекта.

2026-11-10 Backend LIVE, 65928. Аурион принял отдельную шину
для заказа депо 195 и начал производство. Второй транспорт выполняет
отдельный рейс за двумя единицами стали на Аурион (`65924`).
Свободная шина остаётся на верфи, центральный склад держит три комплекта.

2026-11-10 Backend LIVE. Новый заказ депо без собственного резерва
тоже оставляет на Аурионе материал на одну партию для подтверждённой
заявки каравана, если может зарезервировать свою партию у поставщика.
При отсутствии такого источника заказ депо может взять местный материал.
Случай подтверждён на 65911: заказ 196 занял местную сталь, на Аурионе
осталась шина, у металлургии девять свободной стали. 65/65 на точном
кандидате `0a35cee919fd631aed9ca4878ab6f11463b07ac147936aca4674117684839950`.
Действующие резервы не перераспределялись.

2026-11-10 Backend LIVE, 130112 / 65899. Депо 16 приняло два комплекта
194, добытчики 1601 и 1602 начали ремонт, 1600 вышел к месторождению.
Отдельный рейс за одной шиной Volta для Ауриона
`facility-transfer:VoltaCrownElectrometallurgy:ImperialIndustrialShipyard_Aurion:copper_power_bus_material:65897`
вышел к источнику. Центральный склад держит три комплекта из пяти.

2026-11-10 Backend LIVE, 130107 / 65889. Кадровый реестр фиксирует
устойчивый дефицит транспортных пилотов и 22 актуальные заявки на
мощность. Допущенные 002/003 на рейсах. Пилот 004 уже на штатном
курсе клиники до 1794325729, запас клиники выше всех порогов закупки.
Пилоты 005–007 ждут доступного медика. Новое обучение пока не запущено.

2026-11-10 Backend LIVE, 130107 / 65889. Аурион выпустил два
ремкомплекта партии 194. Транспорт депо вышел за грузом, оба комплекта
ещё на верфи. Отдельная заявка на свободную шину Volta ждёт пилота.
Центральный склад сохраняет 3 из 5 ремкомплектов для резерва и экспорта.

2026-11-10 Backend LIVE, 130103 / 65880. Аурион принял шину Volta
для заказа 194 и запустил защищённую партию до 1794321482. Транспорт
Ауриона вышел за двумя единицами стали по отдельному обычному рейсу
`facility-transfer:SolarisBaseMetallurgyComplex:ImperialIndustrialShipyard_Aurion:hull_structural_steel:65879`.
Две свободные шины остаются на Volta, на центральном складе 3 из 5 комплектов.

2026-11-10 Backend LIVE, 130097 / 65868. Volta выпустила четыре медные
шины в 1794320102, две свободны после резерва депо. Защищённый рейс
194 разгружает две единицы стали на Аурионе, второй перевозчик летит
за реголитом. Центральный склад сохраняет 3 ремкомплекта из 5.
Рейс свободной шины на Аурион и выпуск следующей партии ещё не подтверждены.

2026-11-10 Backend LIVE, 130092 / 65858. Центральный склад принял два
комплекта партии 65834, теперь 3 из 5. Volta запустила производство
медных шин до 1794320102. Добытчик 1602 завершил ремонт, 1600 ещё
обслуживается, 1601 ждёт комплект. Доставка на станцию 32 ещё не началась.

2026-11-10 Backend LIVE, 130088 / 65849. Два комплекта партии 65834
выпущены и физически погружены на рейс Аурион → центральный склад
`facility-transfer:ImperialIndustrialShipyard_Aurion:ImperialCentralWarehouse:repair_kit:65844`.
Они числятся в грузе рейса. Центральный склад пока имеет один комплект.

2026-11-10 Backend LIVE, 130081 / 65835. Первый обычный ремкомплект
физически принят центральным складом. Шина Volta также доставлена на
Аурион, стартовала партия `production:pilot.manufacture.repair_kit.v1:65834`
до 1794318782. Центральный склад имеет 1 из 5 комплектов, необходимых
для сохранения резерва 4 и отправки 1 на станцию 32.

2026-11-10 Backend LIVE, 130076 / 65825. После подтверждения разгрузки
сырья диспетчер назначил рейс за одним оставшимся комплектом с Ауриона
на центральный склад в 1794317882. Второй перевозчик зарезервировал
медную шину Volta для следующей партии. Оба груза пока у поставщиков.
Запас центрального склада остаётся нулевым до физической разгрузки.

2026-11-10 Backend LIVE. Подтверждённая заявка каравана получает приоритет
на перевозку уже готовых комплектов с разрешённого склада, даже если
сырьё для новой партии исчерпано. Тест воспроизвёл пропущенный рейс на
предыдущей версии, 65/65 на точном кандидате
`84e1c99d8acafe74e6e09f39a7578eccb9b8dbe27c6149a0866a3141ca1365a6`.
Контейнер запущен. На 130074 два комплекта на Аурионе, оба пилота
везут ранее погруженное сырьё, рейс комплектов пока не подтверждён.

2026-11-10 Backend LIVE, 130073 / 65818. Аурион завершил
`production:pilot.manufacture.repair_kit.v1:65811`: два комплекта
физически на складе верфи. Центральный склад пока пуст, перевозка ждёт
свободного пилота. Подтверждённая заявка станции 32 требует один комплект
сверх защищённого резерва в четыре. Караван ещё ждёт на станции 32.

2026-11-10 Backend LIVE, 130070 / 65812. Рейс шины Volta → Аурион
подтверждён в 1794317042, капитан Илар Кейн по записи рейса. Аурион
запустил обычную партию ремкомплектов `production:pilot.manufacture.repair_kit.v1:65811`
со сроком 1794317402. У станции 32 ещё ноль свободных комплектов.
Добытчики 1600/1601 закончили ремонт и вышли к месторождениям, 1602 в ремонте.

2026-11-10 Backend LIVE, 130065 / 65802. Аурион принял повторные две
единицы стали. После разгрузки четыре единицы доступны на верфи,
заявка депо удовлетворена. Селена Марр назначена на рейс за одной
медной шиной Volta (`facility-transfer:VoltaCrownElectrometallurgy:ImperialIndustrialShipyard_Aurion:copper_power_bus_material:65802`).
Шина зарезервирована у источника. Погрузка и производство ещё не подтверждены.

2026-11-10 Backend LIVE, 130063 / 65798. Два комплекта 192 приняты
депо 16. Добытчик 1602 начал ремонт, один комплект свободен. Повторный
рейс за двумя единицами стали на Аурион назначен в 1794316082 и дошёл
до погрузки (`facility-transfer:SolarisBaseMetallurgyComplex:ImperialIndustrialShipyard_Aurion:hull_structural_steel:65795`).
Сохранение груза для каравана после разгрузки ещё предстоит подтвердить.

2026-11-10 Backend LIVE. Пока подтверждён точный дефицит ремкомплекта
каравана, заказ депо с действующим резервом у поставщика сохраняет свой
маршрут и оставляет на Аурионе материалы на одну партию. Избыточный
местный запас по-прежнему можно принять. Действующие резервы сохранены.
Регрессия одновременного заказа депо и запроса каравана и 65/65 тестов
на точном кандидате
`de897311c20c1784b566e3f3742965bee6d631c787cf814fc0a44ed9d6f68cb4`.
Контейнер запущен. На 130059 рейс за партией 192 в пути к Ауриону,
караванный комплект ещё не выпущен.

2026-11-10 Backend LIVE, 130058 / 65786. Аурион выпустил два комплекта
192, транспорт депо вышел за ними. Отдельный рейс разгрузил две единицы
стали на Аурионе, но заказ депо 193 зарезервировал их на месте и отпустил
свой прежний резерв у поставщика. На Аурионе снова ноль свободной стали,
у Volta одна свободная шина. Для каравана 323608 комплект ещё не выпущен.

2026-11-10 Backend LIVE, 130056 / 65782. Аурион принял шину и запустил
партию 192 в 1794315062, срок 1794315422. Освободившийся транспорт
Ауриона назначен на отдельный рейс стали, две единицы физически
погружены (`facility-transfer:SolarisBaseMetallurgyComplex:ImperialIndustrialShipyard_Aurion:hull_structural_steel:65778`).
Разгрузка ещё впереди. На станции 32 ноль свободных ремкомплектов,
у каравана 323608 прежняя точная заявка на один комплект.

2026-11-10 Backend LIVE, 130052 / 65774. Депо 16 приняло шесть
энергоячеек. Аурион подтвердил приём двух единиц стали для партии 192
в 1794314522, медная шина уже в трюме на обратном рейсе. На отдельную
партию каравана доступны девять стали и одна шина у поставщиков, но
диспетчер фиксирует занятый транспорт Ауриона
(`industrial_transport_hull_unavailable`). Илар после разгрузки вышел
за 23 камня для центрального склада. Начало производства 192 ещё не подтверждено.

2026-11-10 Backend LIVE, 130047 / 65763. Металлургия физически выпустила
8 конструкционной стали в 1794313982. Селена Марр после разгрузки 50 руды
вышла за 2 ранее зарезервированными единицами стали для защищённой
партии 192 депо 16. Илар Кейн уже погрузил 6 энергоячеек и возвращается
в депо. Отдельная партия для каравана 323608 остаётся в очереди.

2026-11-10 Backend LIVE, 130044 / 65757. Станция 32 имеет 21 свободную
единицу воды, 120 аммиачного льда и 3 топлива по реестру физических партий.
Каравану 323608 для обслуживания не хватает ровно одного ремкомплекта.
Станции 36 для восстановления энергосмены не хватает 8 воды, а Сердцу
Мощи — 8 аммиака. Допущенных энергетиков нет. Рейс за 6 энергоячейками
для депо 16 вышел к поставщику, выпуск стали ещё идёт.

2026-11-10 Backend LIVE, 130043 / 65755. Для партии 192 зарезервированы
2 стали и 1 медная шина у поставщиков. Свободной стали осталась 1 единица,
для отдельной партии ремонта каравана нужны 2. Металлургия выпустила
8 железа и запустила выплавку стали до 1794313982. После разгрузки
реголита диспетчер зарезервировал рейс с 6 энергоячейками для депо 16.
Второй перевозчик физически везёт 50 руды. Рейс стали ещё не подтверждён.

2026-11-10 Backend LIVE. Диспетчер снабжения каравана сверяет актуальное
подтверждение дефицита с политикой, сохраняя проверку открытой заявки и
действующего контракта. На 130040 прежнее сравнение со снимком прошлого
цикла пропустило рейс стали, Селена Марр взяла 50 руды. Добытчики 1600
и 1601 начали ремонт партией 191, 1602 ещё ждёт. Регрессия воспроизведена
реальным обновлением моста. 65/65 на точном кандидате
`994ba2cc2e6ab2f85b360fa1bac631ba072857b656abc672e519341621c3f537`.
Контейнер запущен, доставка стали и ремонт 323608 ещё не подтверждены.

2026-11-10 Backend LIVE. Действующая точная заявка каравана на один
ремкомплект получает попытку снабжения перед обычными сырьевыми рейсами
при физически доступном комплекте входов. Приоритеты депо и медицинские
ограничения штатного диспетчера сохранены. 65/65 тестов на кандидате
`9763ef59d18ffbe9083f05da1fe98f6a43aeee96ab8d71aec8824b50e918c3d0`.
На 130039 / 65747 ошибок планировщика нет. Два комплекта партии 191
физически разгружены в депо 16. Караван 323608 остаётся на станции 32
в ожидании собственного комплекта. Второй перевозчик везёт 50 реголита.

2026-11-10 Backend LIVE. На 65738 отдельная заявка станции 32 активна,
но на Аурионе ноль свободных стали, шин и комплектов. У поставщиков
есть 3 свободной стали и 2 свободные шины. Обычный рейс стали на Аурион
ждёт пилота, оба экипажа заняты партией 191 и реголитом.

2026-11-10 Backend LIVE. Mnemos выпустил 40 минерального концентрата
из 50 реголита, семь исходных партий, квитанция
`receipt:primary-processing:4c5bc987a31febe391ad87f1`. На 65738 транспорт
вышел за двумя комплектами 191 для депо 16, следующий рейс реголита
зарезервирован. Караван 323608 ждёт один комплект.

2026-11-10 Backend LIVE. На 130032 / 65731 Аурион выпустил два комплекта
191. Mnemos начал переработку 50 реголита до 1794312422 после
освобождения специалиста. Пилоты ещё везут 50 руды и 38 камня, рейс
за комплектами пока не подтверждён.

2026-11-10 Backend LIVE. На 130030 / 65727 партия 191 производится
до 1794312182. Mnemos принял 50 реголита, квитанция 1794311942, партия
ждёт специалиста. Инженер переработки недоступен, второй подходящий
специалист занят на 191. Сырьё уже физически на Mnemos.

2026-11-10 Backend LIVE. На 130027 / 65721 шина 191 и 50 реголита
физически погружены и летят к получателям. Добытчик 1602 завершил ремонт
партией 190. В депо 6 свободных ячеек, комплектов нет; 1600 ждёт.

2026-11-10 Backend LIVE. На 130024 / 65715 рейс за шиной 191 назначен
после приёмки стали, зарезервирована одна шина из выпуска 65699. Рейс
за 50 реголита грузится. Шина 192 и две свободные ещё на Volta.

2026-11-10 Backend LIVE. На 130021 / 65709 назначен рейс за 2 сталью
для 191, шины 191/192 ещё зарезервированы на Volta, 2 свободны.
Параллельно начат рейс за 50 реголита. Добытчик 1601 закончил ремонт.

2026-11-10 Backend LIVE. На 130019 / 65705 Volta выпустила четыре шины
по `production:receipt:production:material.copper_power_bus_material.v1:65699`.
По одной зарезервировали заказы 191 и 192; две свободны на Volta.
Пилоты разгружают камень и руду, рейс шин ещё не подтверждён.

2026-11-10 Backend LIVE. На 65701 Volta выпустила 7 Cu из доставленного
концентрата и запустила производство четырёх шин до 1794310682. Под него
зарезервированы 5 Cu и 1 Ag. Заказы 191 и 192 ждут фактического выхода.

2026-11-10 Backend LIVE. На 130014 / 65695 Volta подтвердила приёмку
20 концентрата (`delivery_acknowledged`, 1794310082). Выделение Cu
запущено до 1794310322. Десять концентрата в производстве, ещё десять
свободны на Volta. Выпуск Cu и шин впереди.

2026-11-10 Backend LIVE. На 130011 / 65690 пилот 003 после лечения
грузит 20 концентрата для Volta (`...:metal_concentrate:65685`),
размер рейса на две партии Cu подтверждён. Пилот 002 завершил поставку
ячеек в депо 16 и вышел за 40 камня. Приёмка концентрата впереди.

2026-11-10 Backend LIVE. На 130009 / 65685 лазарет выписал пилота 003,
состояние healthy, экспортный допуск снова подтверждён. Рейс ему ещё
не назначен. Пилот 002 погрузил шесть ячеек для депо 16 и везёт их.

2026-11-10 Backend LIVE. На 130004 / 65676 металлургия выпустила ещё
40 концентрата из 50 руды и девяти исходных партий, квитанция
`receipt:primary-processing:170165cf30338802f2b3b2fa`. У металлургии
4813 свободного концентрата, у Volta ноль. Пилот 002 ещё летит за
энергоячейками. Очередь приёмного склада уменьшилась на 46 единиц.

2026-11-10 Backend LIVE. На 130002 / 65672 после рудного рейса пилот 002
получил шесть ячеек для депо 16 по приоритету обслуживания. 1601 и 1602
заняли все шесть ячеек и два комплекта, 1600 ждёт обслуживания. У Volta
ещё нет назначенного рейса концентрата.

2026-11-10 Backend LIVE. На 129999 / 65666 рейс `170165cf30338802f2b3b2fa`
погрузил 50 руды. На приёмном складе сектора 16 освободилось 52 места.
Пилот ещё занят рейсом, заявка Volta ждёт. Пилот 003 проходит лечение.

2026-11-10 Backend LIVE. Уточнение приоритета Volta при ровно 50 местах
выпущено, хеш `aa18a4004746fc85f8e29b1607bf818bca236cd1075dd86d8a462f4e5e35926b`.
65/65 тестов, HTTP 200. На 129997 пилот 002 ещё следует за 50 руды
по прежней заявке. Назначение рейса концентрата после выпуска впереди.

2026-11-10 Backend LIVE/LOCAL. На 129996 / 65658 пилот разгрузил камень
и получил 50 руды: на момент выбора в металлургии было ровно 50 мест,
прежний приоритет Volta включался только при меньшей вместимости.
Локально добавлено граничное условие и проверка перед подготовкой рейсов
сырья. Тест с одним пилотом подтверждает отправку 20 концентрата при
ровно 50 местах. 65/65 тестов с боевой версией промышленного модуля.

2026-11-10 Backend LIVE. Приоритет свежей заявки Volta при заполненной
металлургии выпущен в `imperial-resource-primary-processing.js`, хеш
`37eff845822e703287de6e0e67ac58c7ae859428dfb1825990119c5b6a07673d`.
65/65 тестов с боевой версией промышленного модуля, HTTP 200. На 129994
пилот 002 ещё вёз 38 камня. Рейс концентрата после выпуска не подтверждён.

2026-11-10 Backend LOCAL. Если заполнение металлургии блокирует приёмку
сырья, свежая заявка Volta на концентрат может получить рейс перед
вывозом камня. Используется штатная цепочка Cu и тот же диспетчер.
Угольный приоритет сохранён. На 65651 заявка Volta на 20 концентрата
ожидала пилота. 65/65 локальных тестов, выпуск впереди.

2026-11-10 Backend LIVE. На 65649 металлургия имела 12 свободных мест,
4773 свободного концентрата и 7109 камня. Центральный склад уже имел 315
камня при базовой цели 80. Рейс 38 камня вызван требованием освободить
место для входной партии 50, а не нехваткой камня на центральном складе.
Volta имеет 11989 свободных мест, но её рейс концентрата ждёт пилота.

2026-11-10 Backend LIVE. На 129992 / 65649 депо 16 приняло два
комплекта 190. Добытчик 1601 зарезервировал один комплект и три ячейки,
начал ремонт до 1794310969. Один комплект и три ячейки свободны.
Пилот 002 зарезервировал 38 камня для центрального склада; Volta ждёт рейса.

2026-11-10 Backend LIVE. На 129989 / 65643 оба комплекта партии 190
погружены и летят в депо 16. После ремонта 1602 сдаёт руду: очередь
новых разгрузок руды выросла с 4 до 34, промышленная приёмка впереди.

2026-11-10 Backend LIVE. На 129987 / 65639 металлургия переработала
50 руды из семи партий в 40 концентрата по квитанции
`receipt:primary-processing:177d559f5e0a4eed57aa6226`. Пилот 002 вышел
на Аурион за двумя комплектами 190. Добытчик 1602 завершил ремонт и
вернулся в рейс, 1600 закончил обслуживание, 1601 ещё ждёт комплект.

2026-11-10 Backend LIVE. На 129984 / 65633 погружено 50 руды для
металлургии. Очередь приёмки уменьшилась на 51 (27 камня и 24 руды),
свободных мест осталось 2. Новые квитанции добытчиков после ремонта
ещё в очереди. Рейс партии 190 пока ждёт освобождения пилота.

2026-11-10 Backend LIVE. На 129982 / 65629 Аурион выпустил два
ремкомплекта партии 190. Пилот 002 грузит 50 руды для металлургии,
на приёмном складе пока 3 свободных места. Рейс партии 190 ещё впереди.

2026-11-10 Backend LIVE. На 129979 / 65623 шина 190 принята на Аурионе,
запущена партия до 1794306062. Пилот 002 отправлен за 50 руды сектора 16.
Рейс концентрата на Volta всё ещё ждёт пилота; объём нового рейса не подтверждён.

2026-11-10 Backend LIVE. Выпущено снабжение Volta концентратом на две
партии Cu одним рейсом при наличии физической вместимости и свободного
сырья. Хеш `6761686452dbbfe7a64adde2714032a06b7902f5edf362f984e79bf9158363e4`,
64/64 теста точного кандидата, HTTP 200. На 65615 пилот 002 ещё грузит
шину партии 190. Новый рейс концентрата не подтверждён.

2026-11-10 Backend LOCAL. При дефиците концентрата для выделения Cu
Volta может заказать сырьё на две партии одним рейсом, если груз вмещается
в транспорт и приёмный склад и есть свободный остаток у поставщика.
Иначе сохраняется заказ на одну партию. 64/64 теста. Выпуск ожидается.

2026-11-10 Backend LIVE. На 65613 Аурион подтвердил приёмку двух единиц
стали партии 190 (`delivery_acknowledged`, 1794305162). Пилот 002 вышел
за одной шиной Volta. Активного рейса концентрата на Volta нет.

2026-11-10 Backend LIVE. На 129971 депо 16 приняло шесть ячеек, запас
12, свободно 6. На 129972 / 65607 пилот 002 отправлен за двумя единицами
стали для полностью зарезервированной партии 190. Подвоз концентрата
на Volta для партии 191 ещё ждёт пилота.

2026-11-10 Backend LIVE. На 65601 единственная готовая медная шина
зарезервирована заказом депо 190. Volta имеет 2 Cu и 2 Ag, рецепт шин
требует 5 Cu и 1 Ag. Металлургия имеет 4733 свободного концентрата;
рейс концентрата на Volta для выделения Cu ждёт пилота.

2026-11-10 Backend LIVE. На 65599 у конденсатора Теней в 142 нет
входных и выходных партий, импортный узел 36 пуст, перевозчик 02 стоит
в узле, топливный буфер Сердца равен нулю. Резервный водно-криогенный
рейс требует готовую воду, криолёд, экипаж, энергию и W. Текущая
конфигурация не даёт ему начать снабжение станции 36.

2026-11-10 Backend LIVE. Сверка восьми караванов на 129967: на станции
36 четыре экипажа 323601/03/05/06 ждут только `water_ice`. Три корпуса
323602/04/07 также требуют ремкомплект, мехатронный комплект и топливо.
На станции 32 караван 323608 ждёт только один ремкомплект. Резервная
служба Теней в 36 обслуживает местный маршрут к верфи, не плечо 32–36.

2026-11-10 Backend LIVE. На 129964 / 65591 добытчики 1600 и 1601 снова
достигли порога состояния 80 при 4 единицах энергии. Второй комплект
189 и три ячейки зарезервированы за 1600; 1601 ждёт комплект. Все шесть
ячеек депо заняты ремонтами 1600 и 1602. Рейс за ещё шестью ячейками активен.

2026-11-10 Backend LIVE. На 129963 / 65589 Военный лазарет принял
17 кислорода, свободный запас достиг цели 24, открытых закупок нет.
Пилот 002 назначен за шестью энергоячейками для депо 16. Груз нового
рейса зарезервирован на источнике, погрузка ещё впереди.

2026-11-10 Backend LIVE. На 129960 / 65583 пилот 002 погрузил 17 кислорода
для Военного лазарета. Оплачено 102 SOL, в лазарете 7 свободных единиц
при пороге закупки 8 и цели 24. Других активных закупок лазарета на этом
снимке нет. Приёмка кислорода впереди.

2026-11-10 Backend LIVE. На 129959 / 65581 Военный лазарет принял девять
энергоячеек с резервного шаттла, квитанция
`deliver:clinic-meridian-aid:000166:098d04965b58b2a72087`.
Пилот 002 прибыл к биокамере, началась погрузка 17 кислорода.

2026-11-10 Backend LIVE. На 129957 / 65577 пилот 002 вылетел к биокамере
за 17 кислорода. В лазарете один активный курс: команда Меридиана лечит
003. Штатный медик `npc_industry_coordinator_01` с HP 98 и навыками
72/64 сам в очереди на лечение. Второго доступного состава медиков нет.

2026-11-10 Backend LIVE. Пилот 003 принят Военным лазаретом и проходит
лечение с 1794302280 до 1794309480. Пилоты 001, 004–007 ещё в очереди
из-за нехватки квалифицированного медика. На 65575 рейс 002 за 17 кислорода
назначен, но погрузка ещё не подтверждена.

2026-11-10 Backend LIVE. На 129956 / 65575 депо 16 приняло оба
ремкомплекта партии 189. Добытчик 1602 начал обслуживание до 1794306500,
зарезервированы один комплект партии и три энергоячейки. Свободны один
комплект и три ячейки. Пилот 002 назначен на 17 кислорода для Военного
лазарета, стадия `request`, погрузка ещё не подтверждена.

2026-11-10 Backend LIVE. На 129954 / 65571 два комплекта партии 189
погружены и летят в депо 16. Следующий доступный пилот зарезервирован
на доставку 17 кислорода из биокамеры 12 в Военный лазарет. Запланированные
сырьевые рейсы ждут окончания медицинского приоритета.

2026-11-10 Backend LIVE. На 129951 / 65564 приёмный склад сектора 16
имеет 3 свободных места из 1200. Промышленную приёмку ждут 5079 единиц
физически разгруженного сырья, включая 39 реголита и 34 камня после ремонта
1600 и 1601. Три запланированных рейса к переработчикам ждут пилота.

2026-11-10 Backend LIVE. На 129950 после завершения ремонта подтверждены
шесть новых разгрузок: 1600 сдал 24 реголита, 1601 сдал 20 камня.
Квитанции ожидают приёмки в промышленный учёт (`pendingIndustrialCustody`).

2026-11-10 Backend LIVE. На 129950 / 65563 добытчики 1600 и 1601
после ремонта вернулись с добычи и разгружаются. Пилот 002 направлен
на Аурион за двумя комплектами партии 189 для депо 16. Караван 323608
по-прежнему ждёт один ремкомплект для отдельного ремонта.

2026-11-10 Backend LIVE. На 65557 Аурион выпустил два комплекта партии
189, рейс в депо 16 ещё не назначен. Добытчики 1600 и 1601 закончили
обслуживание и готовы к работе, 1602 ждёт поставку. В депо осталось
шесть свободных энергоячеек. Новый цикл добычи ещё не подтверждён.

2026-11-10 Backend LIVE. На 129944 / 65551 медная шина партии 189 принята
на Аурионе и вместе со сталью привязана к производству. Партия в работе
до 1794301802, выпуск и доставка в депо 16 ещё впереди.

2026-11-10 Backend LIVE. На 129939 сталь партии 189 разгружалась на
Аурионе. На 129940 / 65543 пилот 002 уже вышел за одной зарезервированной
медной шиной Volta. Производство ждёт её приёмки.

2026-11-10 Backend LIVE. На 129936 / 65535 после выгрузки руды пилот 002
получил точный рейс за двумя единицами корпусной стали для партии 189.
Транспорт направлен к металлургии, следующий этап в 1794300554.
Медная шина этой партии остаётся зарезервированной у Volta.

2026-11-10 Backend LIVE. Выпущен приоритет первого недостающего входа
полностью обеспеченной резервами партии ремкомплектов депо 16. Хеш
`303d0422802f7cce209421b3b64ab85aa184a75655763ce7cacb9b2ced358183`,
63/63 теста точного кандидата. После HTTP 502 на инициализации сервер
вернулся к HTTP 200. Тик 129933 / 65529 без ошибок, пилот 002 ещё везёт
50 руды. Назначение рейса за входами 189 пока не подтверждено.

2026-11-10 Backend LIVE. На 129931 / 65524 депо 16 приняло шесть ячеек:
в наличии 12, свободно 6. Пилот 002 ушёл за 50 руды, оба входа заказа 189
оставались на складах поставщиков под точными резервами.

2026-11-10 Backend LOCAL. Пустое депо может получить приоритетный рейс
за первым входом партии, если все недостающие входы уже физически
зарезервированы. Готовые партии по-прежнему имеют приоритет. 63/63 теста.

2026-11-10 Backend LIVE. На 129928 / 65518 Аурион принял два строительных
камня по квитанции `deliver:clinic-meridian-aid:000165:a0922ebb310eb125eaa1`.
На Аурионе 2 свободного камня и 0 ремкомплектов. Шаттл возвращается на
станцию 32. Шесть энергоячеек для депо 16 пока в пути.

2026-11-10 Backend LIVE. На 129926 / 65514 шаттл Меридиана погрузил два
строительных камня в секторе 3 и направился на Аурион. Пилот 002 погрузил
шесть энергоячеек и направился в депо 16. Квитанции приёмки обоих грузов
ещё не сформированы.

2026-11-10 Backend LIVE. На 129923 / 65508 резервный шаттл Меридиана
вышел за двумя строительными камнями для Ауриона по заявке
`clinic-meridian-aid:000165:a0922ebb310eb125eaa1`. Погрузка ещё впереди.
Клиника обеспечена по порогам рейса. Пилот 002 вышел за шестью
энергоячейками для депо 16, добытчики 1600 и 1601 ещё на обслуживании.

2026-11-10 Backend LIVE. Резервный шаттл Меридиана может доставить два
строительных камня с центрального склада на Аурион при нехватке деталей
жилья и недоступности штатной доставки. На снимке 65502 выбран этот груз.
11/11 тестов, включая физическую приёмку и сохранение запаса ремкомплектов.
Хеш политики `325a30f2fb43e1c6db8bf31f985ed82c7326c4b45beaff6a067af6a6d1a1ad52`.
Фактический рейс после выпуска и получение ремкомплекта ещё не подтверждены.

2026-11-10 Backend LIVE. На 65500 активен контракт `housing_maintenance_reserve:22`.
Рецепт Ауриона требует один ремкомплект и два строительных камня на три детали.
На Аурионе обоих входов ноль. На центральном складе 239 свободного камня,
у металлургии 7 свободной корпусной стали, две медные шины Volta уже
зарезервированы. Рейсы стали на Аурион ждут пилота. Академия достигла
текущего лимита 6 пилотов, квалификация и фактический меддопуск учитываются отдельно.

2026-11-10 Backend LIVE. На 65498 пилот 003 исключён из допуска после
снижения HP 100→99 из-за нехватки `housing_maintenance_parts` на 1794297782.
Клиническая операция `imperial-clinical:9c1f417cb88de89d8dadaf653b23c2486893`
в очереди 3→4 с `qualified_clinician_unavailable`. Запас деталей жилья 0,
цель 23,328, заявка открыта, производство ещё не началось. Кадровая
доступность снова ограничивает экспортные рейсы.

2026-11-10 Backend LIVE. Тик 129918 / 65496: депо 16 приняло два комплекта
партии 188. Добытчики 1600 и 1601 начали обслуживание до 1794301779,
каждый зарезервировал один комплект этой партии и три энергоячейки.
Добытчик 1602 ждёт следующую поставку. Возврат в добычу ещё не подтверждён.

2026-11-10 Backend LIVE. На 65490 пилот 002 погрузил оба комплекта партии
188 на Аурионе и летит в депо 16, следующий этап в 1794297943. Пилот 003
везёт 12 единиц еды на станцию 32 рейсом `imperial-hightech-export:food:72`.
В депо ещё ноль комплектов, три добытчика ждут обслуживания.

2026-11-10 Backend LIVE. На тике 129912 / 65484 после выпуска пилот 002
получил точный рейс `:188:output:1` за двумя ремкомплектами с Ауриона для
депо 16. Транспорт летит к источнику, следующий этап в 1794297602.
Загрузка и приёмка ещё впереди. Караван 323608 ждёт отдельный комплект.

2026-11-10 Backend LIVE. Приоритет отправки готовых ремкомплектов депо 16
выпущен отдельной правкой поверх прежнего боевого файла. SHA-256
`e84f74e5e3c42a68fa77cde9d7ecec6a0177d3e57def59bccbf053c0b37e35db`.
На точном кандидате 127/130 тестов: три расхождения обучения присутствовали
и на исходном боевом модуле, регрессия отправки исправлена. HTTP 200,
контейнер работает. Тик 129911 предшествовал выпуску, подтверждение рейса ожидается.

2026-11-10 Backend LOCAL. Готовая защищённая партия ремкомплектов для
депо 16 получает попытку отправки сразу после освобождения пилотов, перед
запросами первичной переработки. Маршрут, состояние транспорта и требования
к экипажу проверяются общим диспетчером. Уже назначенные рейсы сохраняются.

2026-11-10 Backend LIVE. Тик 129907 / 65473: транспорт депо 16 завершил
обслуживание по квитанции `receipt:industrial-transport-maintenance:facility:ImperialResourceMinerServiceDepot16:receiver-transport-01:242:completed`.
Партия 188 по-прежнему готова. Причина задержки изменилась с отсутствия
исправного транспорта на `industrial_transport_pilot_unavailable`.
Пилот 002 в это время грузил 50 руды по рейсу сектора 16.

2026-11-10 Backend LIVE. На 65467 приёмный транспорт депо 16 находился
на обслуживании с износом до 0,64, готовая партия 188 оставалась на Аурионе.
Контракт станции 32 уже активен. У обоих заказов разные получатели.

2026-11-10 Backend LIVE. Тик 129903 / 65465: Аурион выпустил два
ремкомплекта партии 188 для депо 16. Партия `output_ready`, рейс ещё не
назначен. Отдельная заявка станции 32 открыта: дефицит центрального склада
пять комплектов, включая четыре резервных и один для каравана.

2026-11-10 Backend LIVE. На промышленном тике 65459 медная шина принята
на Аурионе, защищённая партия ремкомплектов 188 в производстве до
1794296282. Караван 323608 учёл три топлива и ожидает один ремкомплект.
Партия 188 предназначена депо 16. Для станции 32 действует отдельная
заявка на один комплект сверх защищённого резерва четырёх на центральном складе.

2026-11-10 Backend LIVE. Тик 129898 / 65455: станция 32 приняла три
аммиачного топлива по квитанции `imperial-export:6345e8778bc1f13f2ce4b156a630bc39d887cca8`.
Пилот 003 получил следующий рейс с едой. Заявка 323608 ещё показывает
предыдущий снимок дефицита, ремкомплект отсутствует. Шина 188 физически
погружена и направляется на Аурион.

2026-11-10 Backend LIVE. На 129896 / 65451 после приёмки руды 002 получил
точный рейс шины заказа 188 из Volta на Аурион. На 129897 / 65453 шина
грузится, три аммиачного топлива разгружаются на станции 32. Оба этапа
назначены до 1794295652. Приёмка топлива и запуск партии 188 впереди.

2026-11-10 Backend LIVE. Тик 129893 / 65445: 003 физически погрузил три
аммиачного топлива и идёт на станцию 32, следующий этап в 1794295562.
Mnemos выпустил 40 минерального концентрата из 50 реголита, квитанция
`receipt:primary-processing:8de66c37e39c7225a853fc42` связана с семью партиями.
Поставка топлива ещё не принята.

2026-11-10 Backend LIVE. Пустое депо даёт приоритет последнему
зарезервированному компоненту партии ремкомплектов, когда остальные входы
уже доставлены. Готовые материалы депо и действующие рейсы сохраняют
приоритет. Регрессия подтверждает точную отгрузку медной шины до заявок
переработки. 69/69 тестов. На копии 65457 шина разгружалась на Аурионе,
прежний модуль к 65477 не назначил рейс. Хеш выпуска подтверждён, HTTP 200.
На 65439 пилот 002 направляется за рудой, 003 направляется за топливом.

2026-11-10 Backend LIVE. Тик 129887 / 65433: Mnemos принял 50 реголита,
начата первичная переработка. После приёмки 003 оставлен для снабжения
каравана: обычные рейсы получили `industrial_transport_pilot_reserved_for_caravan_service`.
Пилот 003 назначен на `imperial-hightech-export:ammonia_propellant:70`,
три топлива для станции 32. Рейс в стадии `request`, погрузка впереди.

2026-11-10 Backend LIVE. После выпуска приоритета тики до 129884
завершены без последовательных ошибок. На 65427 пилот 003 везёт 50
реголита, пилот 002 направляется за 50 готового камня. Резерв меди
заказа 188 остаётся №100. Экспорт топлива ждёт освобождения 003.

2026-11-10 Backend LIVE. Для свежей подтверждённой заявки 323608 обычный
промышленный рейс оставляет одного подходящего подменного пилота экспорту,
если физический груз, корпус, энергия и охрана готовы. Медицинские и
аварийные приоритеты выше. 54/54 тестов, включая последующее назначение
003 на три топлива. На 129881 / 65420 пилот 003 ещё занят промышленным
рейсом, 002 везёт 50 руды. На копии 65422 с моделированием освобождения 003
старый модуль назначал его на обычный рейс, новый сохранял для экспорта.
Оба хеша выпуска подтверждены, HTTP 200. Фактический экспорт ещё не начат.

2026-11-10 Backend LIVE. Защита последнего комплекта депо выпущена,
хеш подтверждён, HTTP 200. На копии действующий ремонт транспорта
сохранил исходный резерв и срок. На 129880 / 65417 здоровый пилот 003
получил промышленный рейс раньше экспортного моста. Поставка топлива
для 323608 остаётся без пилота, хотя три единицы сверх резерва доступны.
Приоритет товаров внутри экспортного моста не резервирует экипаж.

2026-11-10 Backend LIVE. На 129879 / 65415 пилот 003 завершил лечение,
прошёл проверку `qualifiedReliefPilot`; экспорт ещё не отправлен. Депо 16
приняло комплект с Ауриона. Его заняло обслуживание транспорта 16 до
1794296702; 1600 и 1602 ждут комплектов. Backend LOCAL: защита последнего
комплекта от планового ремонта летающего транспорта, с исключением для
обездвиженного корпуса. 62/62 профильных тестов. Активный ремонт сохранён.

2026-11-10 Backend LIVE. Два тика после выпуска, 129875 и 129876,
завершились без ошибок. Резерв шины заказа 188 остался №100 на 65405,
65407 и 65409, пока пилот занят. Комплект с Ауриона начал разгрузку
в депо 16. Начало ремонта 1602 пока не подтверждено.

2026-11-10 Backend LIVE. На 65401 медная шина заказа 188 удерживалась
резервом с номером 96 после повторных попыток без свободного пилота.
Снятие точного резерва перенесено за проверки экипажа, корпуса, энергии
и охраны. При отказе сохраняется исходный резерв. 68/68 тестов, включая
повторный отказ и последующий допуск. На копии 65403→65404 старый модуль
сменил резерв 98→99, новый сохранил 98. Оба хеша выпуска подтверждены,
HTTP 200. На боевом 65405 ремкомплект погружен и следует в депо, резерв
шины 100 сохранён в снимке до первого завершённого тика новой версии.

2026-11-10 Backend LIVE. Тик 129871 / 65399: депо подтвердило приёмку
шести ячеек рейса 65381. Всего девять ячеек, шесть свободны. Пилот 002
назначен на перевозку одного готового ремкомплекта с Ауриона, партия
зарезервирована у источника. 1602 ждёт её доставки.

2026-11-10 Backend LIVE. На 129868 / 65394 шесть ячеек физически
погружены, транспорт возвращается в депо. 1600 после повторного ремонта
сдал 6 реголита (`resource-miner-delivery:1600:1933:1794291974`) и добыл
следующие 8 единиц. Доставка ячеек и рейс за новым комплектом ещё впереди.

2026-11-10 Backend LIVE. Тик 129866 / 65390: 1600 завершил второй
проверенный ремонт, квитанция `resource-miner-service:1600:95:completion`.
Израсходованы оставшийся комплект партии 186 и три ячейки, состояние 100,
энергия 24. Транспорт депо начал погрузку шести ячеек. 1602 ждёт
очередного ремонта, 1601 ещё обслуживается.

2026-11-10 Backend LIVE. Тик 129862 / 65382: центральный склад принял
37 единиц камня, на металлургии освободилось 50 мест. После приёмки
пилот 002 получил рейс за шестью энергоячейками (`65381`), что заполняет
дефицит депо по текущей заявке. Транспорт пока идёт к источнику.
На металлургии доступны 9 стали, рейс на Аурион ждёт пилота.

2026-11-10 Backend LIVE. Тик 129860 / 65378: транспорт 002 погрузил
37 единиц готового камня и идёт на центральный склад. Добытчик 1602
продолжает рейсы, разгрузка 1346 добавила 8 руды в приёмный буфер.
Штатные врач и диагност в очереди, внешняя бригада ведёт курс пилота 003.

2026-11-10 Backend LIVE. Тик 129858 / 65374: пилот 002 загружает 37
единиц готового камня. На копии действующего мира после этого рейса
планировщик последовательно отправил ячейки и готовый ремкомплект в депо.
К 65412 на копии шина заказа 188 ещё не отправлена. На боевом сервере
резерв депо свободных материалов пока не содержит.

2026-11-10 Backend LIVE. На тике 129857 / 65372 депо приняло один
ремкомплект с центрального склада. 1601 начал ремонт до 1794294345,
свободных комплектов и ячеек в депо больше нет. Пилот 002 получил вывоз
готового камня, медная шина для заказа 188 остаётся на складе Volta.

2026-11-10 Backend LIVE. На тике 129853 / 65364 добытчик 1602 после
ремонта сдал 8 единиц руды с `ore_alpha`. Квитанция добычи 1333 связана
с физической разгрузкой `resource-miner-delivery:1602:1333:1794290229`.
Партия находится в приёмном буфере и ждёт промышленного зачисления.
Ремкомплект для 1601 ещё на борту по пути в депо.

2026-11-10 Backend LIVE. Тик 129852 / 65363: добытчик 1602 завершил
ремонт по `resource-miner-service:1602:65:completion`, израсходовал один
комплект партии 186 и три ячейки. Состояние 100, энергия 24, летит к узлу.
Комплект для 1601 погружен и возвращается в депо. Заказ 188 держит сталь,
единственная доступная медная шина на Volta ждёт пилота.

2026-11-10 Backend LIVE. Сервисные заявки каравана 323608 на один
ремкомплект и три топлива имеют приоритет перед обычным пополнением
экспорта. Аварийные заявки сохраняют высший приоритет. Приоритет депо 16
соблюдает подписанные экспортные резервы и загружает до дефицита в пределах
физической ёмкости. 68/68 тестов, оба хеша подтверждены, HTTP 200.
На 65354 в центральном складе 6 аммиачного топлива при резерве 3,
ремкомплектов сверх резерва нет. Экспортный пилот всё ещё недоступен.

2026-11-10 Backend LIVE. Тик 129848 / 65354: депо 16 подтвердило
приёмку трёх энергоячеек, 002 вылетел за одним ремкомплектом с центрального
склада. Уточнение по Меридиану: штатный караван 32→36 может привезти воду
на станцию 36 отдельно от W-бартерного заказа. Единственный караван на
стороне 32, 323608, ждёт один ремкомплект и три аммиачного топлива.
Четыре каравана в секторе 36 не стартуют без воды для экипажа, три ждут
снабжения для ремонта. Проверять сначала восстановление рейса 323608.

2026-11-10 Backend LIVE. На тике 129847 / 65352 три энергоячейки физически
выгружены в депо 16. Рейс ещё ждёт подтверждения, пилот 002 закреплён за ним.
Аудит маршрутов Теней: существующий W-бартер не привязанной к rolling order
воды ведёт на гражданский импортный узел, а курс восстановления смены требует
8 воды на складе станции Меридиана 36. Прямого пополнения этого склада по
подтверждённой цепочке пока нет. Отдельно остаётся дефицит 8 аммиачного топлива.

2026-11-10 Backend LIVE. Тик 129843 / 65344: три энергоячейки погружены,
транспорт возвращается в депо 16. Следующий этап рейса в 1794289430.
Backend STAGED. Приоритетный рейс сможет пополнить весь дефицит
депо за один вылет в пределах свободного запаса, ёмкости и груза корпуса.
33/33 тестов. На копии 65344 обе версии подтвердили последующую доставку
одного доступного ремкомплекта на 65374. Изменение не выпущено, действующий
боевой рейс остаётся с исходными тремя ячейками.

2026-11-10 Backend LIVE. На тике 129842 / 65342 транспорт депо 16 начал
погрузку трёх энергоячеек на складе 26. Свободный ремкомплект есть на
Аурионе, рейс ждёт освобождения того же корпуса. На станции 32 есть
21 водяного льда и 110 аммиачного криольда с подтверждённым учётом партий.
Ни одна партия пока не привязана к действующему заказу Теней поколения 3.

2026-11-10 Backend LIVE. На тике 129840 / 65338 металлургия переработала
50 единиц руды в 40 концентрата. Квитанция `receipt:primary-processing:0fe0f548cda830c4ad0b3238`
связана с девятью партиями разгрузки. Концентрат физически находится
на складе SolarisBaseMetallurgyComplex. Рейс за ячейками ещё в пути к источнику.

2026-11-10 Backend LIVE. Тик 129839 / 65336: металлургия приняла 50 единиц
руды. Партия `sector16-primary:metal_ore:9ba71e770b424672efa9485c` в
переработке до 1794288662. Пилот 002 после приёмки получил рейс за тремя
энергоячейками для депо (`65335`), транспорт направляется к поставщику.
Погрузка ячеек и выпуск концентрата пока не подтверждены.

2026-11-10 Backend LIVE. На копии боевого состояния после руды пилот 002
получал вывоз камня, затем снова руду, пока депо оставалось без снабжения.
Добавлен приоритет готовых материалов для одного обслуживания перед
заявками первичной переработки. 33/33 тестов. На копии пилот получил
3 энергоячейки на тике 65338, когда прежний модуль выбирал вывоз камня.
Хеш выпуска подтверждён, HTTP 200. На боевом тике 65334 идёт разгрузка
руды, рейс депо ещё не назначен.
На боевом тике 65332 склад зачислил 43 единицы реголита и 7 камня после
вывоза руды. Первая партия реголита на переработку сформирована и ждёт пилота.

2026-11-10 Backend LIVE. На тике 129835 / 65328 транспорт 002 погрузил
50 единиц руды и следует к металлургии. После 20 рабочих циклов у 1600
и 1601 снова возникла потребность в обслуживании. 1600 занял оставшийся
свободный комплект и энергоячейки, 1601 ждёт пополнения. 1602 ещё в ремонте.

2026-11-10 Backend LIVE. На тике 129832 / 65322 центральный склад принял
28 единиц готового камня, остаток вырос с 94 до 122. Пилот 002 получил
рейс `sector16-primary-transfer:0fe0f548cda830c4ad0b3238:attempt-2`.
Зарезервированы 50 единиц руды и место на металлургии. Руда ещё не погружена.
В транспортном пуле 002 единственный здоровый пилот. 003 лечится,
004–007 ждут освобождения квалифицированной бригады.

2026-11-10 Backend LIVE. На мировом тике 129830 и промышленном 65319
28 единиц готового камня погружены и следуют к центральному складу.
В металлургии 53 единицы свободной ёмкости. Партии камня и руды по 50
единиц прошли проверку ёмкости, текущий барьер — свободный пилот.
Заказ Теней на 120 единиц водяного льда остаётся без отгрузки.

2026-11-10 Backend LIVE. На тике 65317 началась погрузка 28 единиц
готового камня. В Муравейнике назначение смены генератора действительно,
все 24 сотрудника без сознания. Здоровых энергетиков уровня 40+ в реестре
нет. Новый курс восстановления ключевого персонала требует 8 единиц
водяного льда на станции 36 и 8 единиц аммиачного топлива у генератора.

2026-11-10 Backend LIVE. Тик 65313 зарезервировал 28 единиц готового камня
для вывоза из SolarisBaseMetallurgyComplex. На 65315 транспорт направляется
к заводу, партия сырья ещё ждёт освобождения 28 единиц ёмкости. Мировой тик
129828 завершён с 0 последовательных ошибок. Генератор Теней имеет 12 энергии,
0 топлива и смену 0/24. Проект добытчика 01 с назначенными специалистами
остаётся в `awaiting_grid_energy`.

2026-11-10 Backend LIVE. После ремонта добытчики 1600 и 1601 сдали по
6 единиц реголита и камня соответственно. Квитанции разгрузки 1913 и 1614
в буфере приёмки. Приёмный склад заполнен, металлургии не хватает места
под партию в 50 единиц. Выпущен вывоз готового камня при заторе даже при
полном целевом буфере центрального склада. 14/14 тестов, на копии боевого
состояния погружены 28 единиц с резервом завода 160. HTTP 200, боевой
вывоз после выпуска ещё не подтверждён.

2026-11-10 Backend LIVE. На тике 129824 добытчики 1600 и 1601 завершили
физический ремонт. Квитанции `resource-miner-service:1600:94:completion`
и `resource-miner-service:1601:79:completion` подтверждают расход по одному
ремкомплекту и трём энергоячейкам, состояние 100 и энергию 24 у каждого.
Новые квитанции добычи после ремонта ещё не появились. 1602 в ремонте.

2026-11-10 Backend LIVE. На мировом тике 129821 и промышленном 65299
подтверждены приёмка двух ремкомплектов партии 186 и начало ремонта 1602.
Резерв `resource-miner-service:1602:65:inputs` содержит один комплект из
точной производственной партии и три энергоячейки. Второй комплект свободен
в депо. Ремонт длится 3600 игровых секунд, завершение в 1794289955.

2026-11-10 Backend LIVE. На тике мира 129819 экспортный пилот 003
доставлен в госпиталь. Начато лечение длительностью 7200 игровых секунд,
срок 1794293315, без блокеров. На промышленном тике 65295 оба комплекта
партии 186 на борту по пути в депо, приёмка ещё не зафиксирована.

2026-11-10 Backend LIVE. Мировые тики 129816 и 129817 зафиксированы
после выпуска сводки госпиталя с 0 последовательных ошибок. На промышленном
тике 65291 партия 186 (2 ремкомплекта) физически погружена, транспорт 002
идёт в депо сектора 16. Пилот 003 на борту медтранспорта по пути в госпиталь.

2026-11-10 Backend LIVE. На промышленном тике 65285 пилот 002 после
рейса со сталью назначен на физический вывоз двух ремкомплектов партии 186.
Транспорт направляется к поставщику, груз ещё не погружен. Добытчик 1602
ждёт ремонт. Мировой тик 129814 завершился с 0 последовательных ошибок.

2026-11-10 Backend LIVE. Убрана запись промышленного состояния при
обновлении неизменившейся сводки госпиталя. `lastUpdatedAtUnix` теперь
отражает изменение сводки. 3/3 SQL и 43/43 тестов клиники. После тика 129815
выпуск подтверждён по хешу, HTTP 200. Пилот 003 садится в медтранспорт,
на промышленном тике 65287 пилот 002 ещё летит к поставщику ремкомплектов.

2026-11-10 Backend LIVE. Медицинская бригада выехала за экспортным
пилотом 003 по операции `imperial-clinical:9de714676d2a9a9dfbaa108f4263eb4c5387`.
На тике мира 129813 блокеров выезда нет, пациент ещё не доставлен в клинику.
Заказ Теней на 120 единиц водяного льда остаётся открытым, отгрузка 0.
Промышленный тик 65283: партия 186 готова, пилот 002 завершает рейс со сталью.

2026-11-10 Backend LIVE. Перенесена выдача готовой партии ремонтного депо
перед программами, назначающими новые промышленные перевозки. На копии
боевого состояния партия 186 доставлена на тике 65298 вместо 65308.
18/18 целевых тестов, хеш выпуска подтверждён, HTTP 200. На боевом тике
65280 два комплекта ещё ждут окончания действующего рейса со сталью.

2026-11-10 Backend LIVE. Готовая партия ремонтного депо сектора 16 получает
свободного пилота раньше нового рейса за сырьём для другой партии того же
заказа. При занятом транспорте продолжается подготовка производства.
18/18 целевых тестов, сверка выпуска и HTTP 200. На тике 65276 два комплекта
готовы и зарезервированы, пилот выполняет рейс с медной шиной. Доставка ещё
не началась.

2026-11-10 Backend LIVE M12/M13. На 65272 партия 186 сохраняет
точный резерв 2 готовых ремкомплектов. Корпус депо16 исправен и
доступен, отправку блокирует `industrial_transport_pilot_unavailable`:
002 после сдачи стали получил следующую медную поставку.
Проверка 1602 на копии выявила только нехватку комплекта в депо;
доступные энергоячейки есть.

2026-11-10 Backend LIVE M12/M13. Тик 65268 подтвердил выпуск
2 ремкомплектов заказа 186 по квитанции. Статус `output_ready`,
рейс до депо16 пока отсутствует. Пилот 002 занят следующим рейсом
стали; допущенный экспортный пилот 003 ещё в медицинской очереди.

2026-11-10 Backend LIVE M12/M13. Тик 65262: Аурион принял
медный материал. Заказ 186 запущен на 2 ремкомплекта, назначены
`npc_apprentice_materials_01` и `npc_manufacturing_master_01`.
Расчётное завершение 1794284402, готовый выходной лот ожидается.

2026-11-10 M12/M13. На копии боевого тика 65258 → 65267
заказ 186 выпустил 2 комплекта за 360 игровых секунд. Квитанция
связала выход с двумя местными лотами стали и прибывшим лотом
медного материала рейса 65252. На LIVE 65258 медь ещё на борту,
производство и квитанция на боевом сервере не подтверждены.

2026-11-10 Backend LIVE M12/M13. Тик 65256: медный материал
на борту, точная накладная с выделенным лотом, транспорт идёт
на Аурион. На снимке 65254 резервирование специалистов для
ремкомплектов проходило, доступно 288 энергии при расходе 10.
Приёмка меди и запуск производственного заказа ожидаются.

2026-11-10 Backend LIVE M12/M13. Тик 65254: транспорт Ауриона
вылетел за 1 медным материалом по маршруту 11 → 26, погрузка ожидается.
Депо16 держит 2 из целевых 4 комплектов, оба под ремонтом.
Отдельная заявка станции32 требует 1 комплект сверх резерва HUB 4:
в HUB доступен 1 из требуемых 5, экспортный пилот недоступен.

2026-11-10 Backend LIVE M12/M13. На тике 65252 Аурион принял
сталь, заявка 186 зарезервировала две местные единицы из двух
подтверждённых лотов, удалённая бронь снята. Пилот 002 назначен
на рейс за 1 медным материалом с Вольта-Краун, груз в резерве
источника. Выпуск следующего комплекта ещё ожидается.

2026-11-10 Backend LIVE M12/M13. Тик 65250: сталь с металлургии
дошла до Ауриона и разгружается. Накладная указывает отдельную
единицу из выходного лота плавки 65219. Подтверждение приёмки и
переход заявки 186 на местный резерв ожидаются.

2026-11-10 Backend LIVE M12/M13. Выпущен местный приём сырья
защищённой заявкой (`e34d9e090d97b2a481b005b17e8d63dd1374a01a5408ac11f7eb71c730a3348b`).
На копии 65247 кандидат принял обе стали в резерв Ауриона на 65253
и снял дальнюю бронь. Прежняя версия запрашивала второй рейс.
Сохранена резервная копия, HTTP 200. В LIVE сталь начала
погрузку, применение местного резерва ещё ожидается.

2026-11-10 M12/M13. LIVE 65245: после сдачи комплектов 002
получил рейс с 1 сталью на Аурион, где уже была 1. LOCAL:
защищённая заявка теперь может зарезервировать полный местный
комплект сырья и снять избыточную удалённую бронь до начала
перевозки. Активный рейс не переназначается. 17/17 проверок.

2026-11-10 Backend LIVE M12/M13. Тик 65245: депо16 подтвердило
приёмку 2 ремкомплектов лота 183. Добытчики 1600 (реголит) и
1601 (камень) начали физическое обслуживание до 1794286701,
зарезервировав по комплекту и 3 энергоячейки. 1602 (металлическая
руда) ждёт следующего комплекта. Подтверждён старт, ремонт не завершён.

2026-11-10 M12/M13. Копия 65237 → 65327: два рейса по 2
комплекта приняты депо16. Добытчики 1600/1601 завершили сервис
на тике 65306 и получили по 24 энергии после расхода своих лотов.
1602 начал сервис на 65303 после второй поставки, в конце
прогона ещё обслуживался. LIVE 65241: первая партия на борту.

2026-11-10 Backend LIVE M12/M13. Тик 65239: два комплекта
с Ауриона погружены, накладная `loaded`, транспорт возвращается
в депо16. Боевой запуск обслуживания ещё не подтверждён.

2026-11-10 Backend LIVE M12/M13. На тике 65235 транспорт
депо16 идёт за двумя ремкомплектами по маршруту 16 → 24П → 11,
расчётное прибытие 1794282542, накладной погрузки ещё нет.
Каждая из двух следующих партий 186/187 держит отдельный активный
резерв 2 стали на металлургии и 1 меди на Вольта-Краун.

2026-11-10 Backend LIVE M12/M13. Тик 65233 подтвердил вылет
002 на Аурион за 2 готовыми комплектами для депо16. В резерве
рейса точный производственный лот 183, погрузки пока нет.
Для следующих двух партий 186 и 187 на исходных складах
зарезервированы и сталь, и медный шинный материал.

2026-11-10 M12/M13. Копия LIVE 65230 → 65245 доставила
лот 183 в депо16. На том же снимке 1600 и 1601 зарезервировали
по 1 комплекту и 3 энергоячейки для обслуживания. 1602 ждёт
третьего комплекта. LIVE 65230: вода разгружена, закрытие её
рейса и назначение транспорта за ремкомплектами ожидаются.

2026-11-10 Backend LIVE M12/M13. Выпущено повторное использование
готовых ремкомплектов (`c590a01ff274745c01a83b27218611eae70505565b340f37c1deb17c188a3651`).
Копия боевых тиков 65229 → 65244 перевезла точный старый лот 183
с 2 ремкомплектами на депо16 одним рейсом, без нового выпуска.
Сохранена резервная копия, после перезапуска HTTP 200.
Физический рейс после выпуска на LIVE ещё предстоит подтвердить.

2026-11-10 LOCAL M12/M13. Активная заявка депо сектора 16
может повторно использовать свободный готовый лот той же
производственной программы после отмены старой заявки. Источник
подтверждён завершённым заказом, движение идёт обычным рейсом
с точной бронью, параллельный дубль не открывается. 16/16 тестов
поставки, производства и обслуживания. LIVE 65229: в депо всё
ещё 0 ремкомплектов, 12 энергоячеек, три добытчика ждут.

2026-11-10 Backend LIVE M12/M13. Тик 65227: три добытчика
1600–1602 ждут физического обслуживания. В депо 12 доступных
энергоячеек и 0 ремкомплектов. Готовые 2 ремкомплекта Ауриона
происходят из завершённого производства отменённой заявки 183,
а действующая заявка собирает материалы на новую партию.
Пилот 002 возвращается с очищенной водой, отгрузка стали не начата.

2026-11-10 Backend LIVE M12/M13. Тик 65225 подтвердил выпуск
8 корпусной стали `production:receipt:production:material.hull_structural_steel.v1:65219`.
Лот на складе металлургии, происхождение Fe/C/Mn сохранено.
Рейс на Аурион ещё не назначен: свободного пилота нет, 002
продолжает доставку очищенной воды на гражданский склад.

2026-11-10 Backend LIVE M12/M13/M31. Тик 65223: гражданский склад
принял 8 сжатого кислорода, пилот 002 назначен на физический
рейс очищенной воды. Выплавка 65219 ещё выполняется. У каравана
323608 на станции 32 дефицит 1 ремкомплекта и 3 топлива.
Оба патруля Теней ждут материалов обслуживания, энергоузел
сохраняет 12 энергии при нулевом запасе топлива.

2026-11-10 Backend LIVE M13/M31. У Теней отдельная заявка
на 7 льда для расширения добычи W ждёт брокерского расчёта;
кредитного договора под неё нет. Заявки на 10 криолёда и 60
углеродистой породы ждут охраняемого маршрута. Старая заявка
на 26 льда остаётся в дефиците, новый заказ на 120 относится
к топливному контуру. Сталь на тике 65219 ещё выплавляется.

2026-11-10 Backend LIVE M12/M13. Тик 65219: выпуск 8 C
подтверждён. Запущена плавка `production:material.hull_structural_steel.v1:65219`
на 8 стали, срок 1794281882. Активный резерв ссылается на реальные
лоты 8 Fe, 2 C и 1 Mn. Назначены два специалиста. Выход стали ожидается.

2026-11-10 M12/M13. Копия LIVE 65215 → 65254 подтвердила
выпуск стали, две физические накладные на Аурион (2 сталь и
1 медный шинный материал) и завершение защищённой партии
ремкомплектов заявки 186 для добытчиков16. На LIVE 65215
получены 40 концентрата, выделение C ещё в работе.

2026-11-10 Backend LIVE M12/M13. На тике 65215 первичная
переработка углеродистой породы завершена с квитанцией. Запущен
`production:pilot.separate.C.v1:65215` со сроком 1794281522.
На тике 65213 Аурион держит 1 сталь из 2 для ремкомплектов,
Вольта-Краун держит 3 доступного медного материала без рейса.
002 после сдачи породы перевозит кислород на гражданский склад.

2026-11-10 Backend LIVE M12/M13/M31. На тике 65213 металлургия
приняла 50 углеродистой породы из двух исходных партий. Запущен
`production:existing.primary.carbonaceous_rock.v1:65212`, назначен
`npc_apprentice_materials_01`, срок 1794281282. У Теней первый
проект роста добычи ждёт энергии, верфь накапливает физические
компоненты и ждёт энергетического, ритуального и кадрового допуска.

2026-11-10 M12/M13. Копия боевого тика 65209 → 65227 закрыла
переработку породы, выделение C и выпустила 8 корпусной стали
с тремя исходными лотами Fe/C/Mn. На LIVE 65209 порода ещё
на борту, в реальном складе новый стальной лот не подтверждён.

2026-11-10 Backend LIVE M13/M31. Тик 65209 подтвердил заказ Теней
`shadow-power-rolling-order:3:d5baa8eb71dd88c30a52dd0a` на 120
водного льда и связь с экспортной заявкой станции 32. Поставлено 0,
экспорт ждёт пилота. На тике 65205 в HUB было 78 доступного льда
при резерве 40 и партии до 30. Пилот 002 везёт 50 углеродистой
породы из двух исходных лотов, накладная `loaded`.

2026-11-10 Backend LIVE M13/M31. Прогноз топлива Теней и экспорт
переведены на журнал физических партий станции 32. На копии 65205
заказ 120 воды привязан к существующему экспортному спросу, который
сохраняет отдельную цель 240 для провизии; вылет блокирует отсутствие
пилота. Склад на копии не менялся. Проверены синтаксис, резервные
копии и HTTP 200. Боевое открытие заказа ещё ожидается. Пилот 002
начал погрузку 50 углеродистой породы.

2026-11-10 M12/M13/M31. LIVE 65203: HUB подтвердил приёмку
14 камня, пилот 002 вылетел за 50 углеродистой породы. На одном
боевом снимке прежний прогноз Теней счёл сырьё достаточным, а
кандидат открыл заявку на 120 водного льда с физической целью
141 (21 подтверждённая единица плюс 120). Нового криолёда не
запрошено. Прогон без записи, виртуально обновлялся только заказ.
Локальный расчёт и экспортный вызов прошли 66/66; выпуск ожидается.

2026-11-10 M13/M31. LIVE 65201 подтвердил разгрузку 14 камня
на HUB, приёмка планировщиком ожидается. На станции 32 из 494
водного льда только 21 имеет доступную партию в журнале. Из
120 криолёда доступны 110. LOCAL: прогноз топливного заказа
считает свободные партии и активный фрахт вместо общего остатка.
Целевая регрессия и 35 экспортных проверок прошли. Длинный прогон
останавливается на поставке жизнеобеспечения до проверки заказа.

2026-11-10 Backend LIVE M12/M13/M31. На тике 65199 накладная
камня ещё `loaded`, пилот 002 возвращается на HUB. Прогноз Теней
показывает дефицит 93 топлива и потребность в 40 криолёда.
Статус `physical_pipeline_covering_shortage` опирается на суммарный
склад станции 32 (494 водного льда и 120 криолёда), а не на факт
доставки к энергоузлу. Требуется сверка доступных партий и резервов.

2026-11-10 Backend LIVE M12/M13/M19. Тик 65197: 14 камня
физически погружены одним лотом, транспорт возвращается на HUB.
Приёмная ёмкость металлургии выросла с 36 до 50. Рейс породы
ещё не назначен. Пилот 003 ждёт врача: оба специалиста Меридиана
ведут курс члена экипажа дредноута, врач Солариса на медотдыхе.

2026-11-10 M12/M13. На копии LIVE 65193 → 65220 проверено
продолжение после перевозки: первичная переработка углеродистой
породы завершилась, затем выделены 8 C. Из доступных Fe, Mn и C
зарезервированы материалы первого нового заказа корпусной стали.
Готовый лот стали ещё не подтверждён. На боевом тике 65193
14 камня пока зарезервированы на складе, погрузка ожидается.

2026-11-10 Backend LIVE M12/M13. На тике 65193 Аурион принял
1 корпусную сталь, накладная закрыта. Пилот 002 автоматически
назначен на вывоз 14 камня из металлургии, партии зарезервированы
на источнике. Физической погрузки ещё нет, свободная ёмкость 36.
На Вольта-Краун 3 доступных единицы медного шинного материала.

2026-11-10 Backend LIVE M12/M13. Промышленный тик 65191:
рейс 002 с 1 корпусной сталью прибыл на Аурион и начал разгрузку.
Точная накладная существует, приёмка ещё не подтверждена.
У Теней 12 энергии и 0 топлива, три W-контракта остаются
`credit_funded`; записи контрактов и обязательств не менялись.

2026-11-10 Backend LIVE M12/M13. Выпущена разгрузка склада по
физической заявке углеродистой породы
(`d3a40e4d7995b8ec81a0f6e2d64bae69e413e7dd8bd63d2f908081b6a609a968`).
На копии 65187 → 65214 зафиксированы обе накладные: 14 камня
доставлены на центральный склад, 50 породы доставлены на металлургию,
первичная переработка породы началась. Проверены синтаксис и загрузка,
сохранена резервная копия, HTTP 200. Боевые накладные ещё ожидаются.

2026-11-10 LOCAL M12/M13. Свежая физическая заявка на 50 углеродистой
породы при открытой потребности в стали может заказать отгрузку
только недостающего объёма готового камня на центральный склад.
После освобождения места планируется рейс породы; готовый резерв
160 камня и обычные транспортные допуски сохраняются.
14/14 тестов, включая точную заявку на вывоз 14 при свободных 36.
LIVE 65187: рейс 002 начал погрузку стали, накладной пока нет.

2026-11-10 Backend LIVE M12/M13. Тик 65185 подтвердил закрытие
старого назначения 002 и снятие резерва энергии. Новая попытка
рейса за рудой ждёт ёмкости, все 50 единиц доступны в исходных
лотах. Пилот взял физический рейс 1 корпусной стали HUB → Аурион.
Приёмный склад металлургии имеет 36 свободных мест, запас камня
7384 и концентрата 4543; действующая заявка на углеродистую
породу требует 50. В центральном буфере камня уже 80.

2026-11-10 Backend LIVE M12/M13. Выпущены проверка ёмкости до
назначения и освобождение экипажа рейса, заблокированного до вылета.
На точной копии 65182 → 65183 сохранены все 50 руды и исходные
срезы, старый резерв энергии снят, 002 получил другую заявку.
Синтаксис обоих модулей проверен, сохранены резервные копии, HTTP 200.
Первое боевое чтение всё ещё 65182, применение к рейсу 002 ожидается.

2026-11-10 LOCAL M12/M13. Для старого рейса сектора 16, который
заблокирован ёмкостью до вылета, освобождаются назначение пилота и
резерв энергии. Партия и исходные лоты сохраняются, при наличии
места планируется новая попытка с отдельным ID. На LIVE 65178
рейс 002 соответствует исходным условиям: 36/50 места, корпус
на базе, без брони груза и накладной, резерв энергии 2.
13/13 проверок, включая повторную доставку и единственный выпуск.
На боевом сервере правка ещё не активирована.

2026-11-10 M12/M13. LIVE 65178 подтвердил, что новый рейс руды
занял пилота 002, но стоит в `request/blocked/destination_capacity`
без накладной. На Вольта-Краун есть свободный склад и исправный
приёмный корпус, проверка энергии маршрута прошла. LOCAL: новые
рейсы сектора 16 теперь сверяют свободную ёмкость с учётом входящих
резервов до назначения пилота. Сырьё ждёт на исходном складе.
Сохраняется существующая разгрузка резерва готового камня. 12/12
проверок. Уже назначенный рейс 002 требует отдельной обработки.

2026-11-10 M12/M13. На LIVE 65176 в приёмном складе металлургии
свободно 36 из 12000, а первичная переработка углеродистой породы
требует физического подвоза партии 50. Склад уже держит 4543
доступного металлического концентрата. На копии следующих четырёх
тиков после сдачи лекарств пилот 002 получает ещё один рейс руды,
занимая тот же приёмный корпус. Следующая проверка — физически
освободить ёмкость и согласовать приём сырья с потребностью в стали.

2026-11-10 Backend LIVE M12/M13/M19. Тик 65176 завершил заказ
`production:pilot.separate.Mn.v1:65172`; складской лот и квитанция
подтверждают выпуск 5 Mn из 8 концентрата. Рейс 002 с лекарствами
дошёл до разгрузки. Заявка на углеродистую породу ещё без рейса.
После обновления проверки каталога общий промышленный и смежный
набор прошёл 95/95.

2026-11-10 Backend LIVE M12/M13. На промышленном тике 65174
Соларисский металлургический комплекс выполняет `pilot.separate.Mn.v1`:
доступный концентрат уменьшился на 8, срок заказа 1794278942.
Углерод по-прежнему отсутствует, выход Mn ещё не зарегистрирован.
Локальная проверка каталога теперь сверяет точные ID всех ресурсов
и их классификацию, покрывая текущие 186 позиций. Целевой прогон 2/2.

2026-11-10 Backend LIVE M12/M13. Выпущен выбор локально выполнимой
соседней позиции рецепта (`bc0b7af28f6275094d3e221bf9bd185caedbdd305e8bee0f1a2492dfb46a02f0`).
На одном снимке 65169 прежняя версия остановилась на доставке
углеродистой породы, кандидат запустил `pilot.separate.Mn.v1` с двумя
специалистами. Обе версии классифицируют 186 позиций при ожидании
185 в одном старом тесте. Полный локальный набор 67/68, смежный
27/27. Синтаксис проверен, резервная копия сохранена, HTTP 200.
Запуск заказа Mn в живой симуляции ещё предстоит подтвердить.

2026-11-10 LOCAL M12/M13. Когда первая недостающая позиция рецепта
заблокирована, планировщик может начать следующий компонент, если
его рецепт и всё сырьё есть на том же комплексе. Лимит операций,
допуски, запасы и энергия проверяются обычным путём. Для стали
это позволяет выделить Mn при заблокированном подвозе углерода.
Регрессия и 27 смежных проверок прошли. Полный прогон повторяется;
в раннем прогоне отдельно выявлено расхождение 185/186 в тесте каталога.

2026-11-10 Backend LIVE M12/M13/M19. На тике 65165 заказ
`primary-processing:78ecffce44f311ca79015850` завершён. Квитанция
и выходной лот подтверждают выпуск 40 металлического концентрата.
После завершения два специалиста могут открыть заказ Mn: прогон
на копии запустил `pilot.separate.Mn.v1`. LIVE заказ Mn пока не подтверждён.
Пилот 002 после сдачи руды получил рейс за лекарственным концентратом
для лазарета. Поставка углеродистой породы ждёт свободного пилота.

2026-11-10 M12/M13. На тике 65163 новая партия концентрата
в работе. Для 8 корпусной стали фактически имеется 8 Fe, нет
2 C и 1 Mn. На копии боевого состояния поставка углеродистой
породы из HUB упирается в отсутствие свободного пилота, а
выделение Mn — в отсутствие свободного переработчика уровня 55.
На комплексе есть кадровая заявка с целью 55. Специалист этого
уровня занят первичной переработкой, инженер 76 недоступен.

2026-11-10 Backend LIVE M12/M13/M19. Промышленный тик 65163
подтвердил приёмку накладной рейса 002 и запуск заказа
`primary-processing:78ecffce44f311ca79015850` на 40 концентрата.
Назначен `npc_apprentice_materials_01`, срок заказа 1794278222.
Выходного лота пока нет. Сменный пилот 003 ожидает квалифицированного
врача (`qualified_clinician_unavailable`).

2026-11-10 Backend LIVE M12/M13. Накладная тика 65160 подтверждает
разгрузку всех 50 единиц руды на Соларисском металлургическом комплексе.
После разгрузки выпущена кадровая правка
(`d0d1e8b2218e94d7e1233bede9c7f88cd79e26dbe560736bd2fb1b43aa64b6a5`).
Сохранена резервная копия, после перезапуска HTTP 200 и накладная на месте.
Подтверждение приёмки планировщиком и запуск переработки ещё ожидаются.

2026-11-10 M12/M13. Кадровая правка подготовлена в отдельном
файле боевого контейнера, контрольная сумма совпала с локальным
кандидатом, проверены синтаксис и загрузка. Активный модуль прежний.
На копии боевого состояния партия `sector16-primary:metal_ore:f6a8ba306256c60479ef2845`
прошла физическую разгрузку, назначение специалиста и выпуск лота
40 концентрата на тике 65166. LIVE на тике 65157 груз ещё на борту.

2026-11-10 LOCAL M12/M13. Для заблокированной по профессии первичной
переработки сектора 16 кадровая заявка теперь указывает комплекс
получателя партии вместо центрального склада. Существующий кадровый
планировщик использует этот ID для привязки развития к месту работы.
12/12 проверок, включая реальный ID комплекса и сохранение накладной
при ожидании специалистов. Выпуск ожидает завершения текущей доставки.

2026-11-10 Backend LIVE M12/M13. Мировой тик 129752 и промышленный
65155 подтвердили `returning_loaded` для рейса пилота 002. В накладной
50 единиц металлической руды из семи партий добытчика 1602, включая
одну выделенную часть лота. На Соларисском металлургическом комплексе
зарегистрирована связанная партия переработки 50 руды → 40 концентрата.
Разгрузка и запуск переработки ещё не подтверждены.

2026-11-10 Backend LIVE M12/M13/M19. Тик 65153 показал
42 заявки на транспортную ёмкость в ожидании. В общем пуле
6 из 6 пилотов, здоровый 002 назначен на рейс за рудой, остальные
пять без медицинского допуска. Активного обучения нет. Действующий
клинический приоритет на копии боевого состояния выбирает пилота 003
по физической заявке пополнения запаса еды в секторе 3.
Транспорт 4002 ещё возвращает члена экипажа дредноута в лазарет;
назначение рейса за 003 пока не подтверждено.

2026-11-10 Backend LIVE M12/M13/M19. На промышленном тике 65151
выписанный пилот 002 назначен на реальный рейс
`sector16-primary-transfer:78ecffce44f311ca79015850`: приёмный
транспорт металлургии направился за 50 единицами руды на склад сектора 16.
Накладной погрузки ещё нет. На копии этого состояния заявка меди
Вольта-Краун → Аурион блокируется отсутствием свободного пилота,
а заявка углеродистой породы для выпуска стали — занятым корпусом
Соларисского металлургического комплекса. Прогон копии без записи.

2026-11-10 Backend LIVE M19/M31. Выпущена точечная синхронизация
допуска при выписке (`9b20611a57ce3950bb43a9dd313818b15059b27800814fb85adbfed1dab81641`).
Проверки синтаксиса и загрузки модуля, 14/14 локальных клинических
проверок и HTTP 200 после перезапуска. Сохранён исходный модуль.
После выпуска шесть пилотов экспорта ждут санитарный транспорт 4002,
который физически направляется из сектора 3 за членом экипажа
дредноута. Выписка по новой версии на LIVE ещё не наблюдалась.

2026-11-10 Backend M19/M31. LIVE: лечение пилота 002 завершилось,
медицинский журнал выставил допуск раньше кадрового реестра.
Последующая фоновая сверка подтвердила `healthy` / `fitForDuty`
в обоих реестрах. LOCAL: выписка сразу применяет существующую
проекцию из медицинского журнала в той же транзакции.
14/14 проверок выписки, очереди и передачи лечения прошли.
Кандидат совместим с боевой версией функции проекции, выпуск ожидается.

2026-11-10 Backend LIVE M12/M13/M19/M31. На тиках 129746/65143
экспортный рейс HUB → станция 32 удерживает `export_pilot_unavailable`:
штатный пилот 001 и допущенные сменщики 003–007 травмированы.
Курс пилота общего пула 002 ещё `treating` после расчётного срока.
У Ауриона нет входных материалов на новый ремкомплект. В HUB лежит
1 сталь из 2 на рецепт, в Вольта-Краун — партии медного шинного
материала на 1 и 4 единицы. Активных рейсов с этими материалами
и открытых производственных заказов в журнале на момент чтения нет.

2026-11-10 Backend LIVE M12/M13/M19/M31. Мировой тик 129745,
промышленный 65141. Шаттл 000152 разгрузил вторую партию аммиачного
топлива заказа 65122 на центральном складе и начал обратный рейс.
В наличии 6 единиц топлива. Караван 323608 ждёт физические поставки
3 топлива и 1 ремкомплекта на станцию 32. Из 5 ремкомплектов по
заявке центрального склада (включая резерв 4) в наличии 1. На
Аурионе лежат 2 ремкомплекта по защищённой заявке сектора 16.
На верфи нет стали и медного шинного материала для следующей партии.

2026-11-10 Backend LIVE M12/M13/M19/M31. Ограниченное наблюдение
подтвердило коммит мирового тика 129742. Шаттл 000152 начал
погрузку второй партии аммиака в секторе 11. Накладная ещё
без лотов на борту. Курс 002 сохраняет статус `treating`.

2026-11-10 Backend LIVE M12/M13/M19/M31. Тик 65133 подтвердил
прохождение шаттла 000152 через сектор 11 к точке погрузки.
Пилот 002 по-прежнему лечится; на момент сверки до окончания
курса оставалось 478 секунд по серверному времени. Пилот 001
и штатный врач стоят в очереди без свободного квалифицированного
медика. Запись об отмене старой гарантии ожидает подтверждения.

2026-11-10 Backend M12/M13/M35. Пробная транзакция в боевой БД
дождалась блокировки мирового тика за 26,682 секунды. Четыре строки
прочитаны под блокировкой; хеши договора и лота совпали с аудитом.
Сформирована пробная квитанция отмены 1 W с нулевой доставкой,
возвратом и созданием запасов. Транзакция откатилась, записи нет.
Постоянная отмена неисполненной гарантии требует отдельного решения.

2026-11-10 Backend LIVE M12/M13/M35. Пробная транзакция отмены
восемь раз корректно уступила занявшему блокировку тика процессу,
в БД изменений нет. После этого тик 129740 зафиксирован, следующий
обновлял промышленное состояние без зарегистрированных ошибок.
Тик промышленности 65131 подтвердил прохождение шаттла 000152
через 24П. Три единицы заказа 65122 ещё под резервом на заводе.

2026-11-10 Backend LIVE M12/M13/M31/M35. Выпущен планировщик,
распознающий проверенную квитанцию отмены неисполненной гарантии.
Хеш `6d946097b046d0fd43c1f4bc1e0b626cff21da5ca063ea4228d96fd55f3f97f9`.
HTTP и БД проверены в 02:04:37 UTC. Копия предыдущего файла
`/app/services/.shadow-claim-FF1rMo/original.js`. Квитанция отмены
не записывалась. На тике 65128 рейс 000152 вылетел за 3 единицами
топлива заказа 65122. Точный лот зарезервирован на «Эфирионе».

2026-11-10 Backend M12/M13/M31/M35. Тик 65126 подтвердил
второй выпуск: на «Эфирионе» 3 топлива, 0 льда и 46 криольда.
Подготовлена транзакция отмены старой гарантии с проверкой двух
хешей, блокировкой тика и условной записью одной строки договора.
Пять сценариев прошли на актуальном снимке с подставным SQL-клиентом.
В боевой БД выполнялось только чтение. Перед применением записи
требуется выпуск совместимого планировщика.

2026-11-10 Backend LOCAL M12/M13/M35. На точном боевом
планировщике собран кандидат обработки отмены гарантии
(`6d946097b046d0fd43c1f4bc1e0b626cff21da5ca063ea4228d96fd55f3f97f9`).
55/55 тестов прошли. На копии боевых данных прежняя заявка
стала superseded, сформирована новая заявка на 7 льда из лота
`fm32-lot:05880dcc7f93d21c542444d1cb79f72ae0b4`, ожидает брокера.
Новых резервов в пробе нет. Боевой договор и модуль не менялись.
Тик 65124: шаттл достиг 32 на обратном пути, второй заказ топлива
ещё в работе.

2026-11-10 Backend LOCAL M12/M13/M35. Планировщик сверяет
контрольную сумму квитанции отмены и хеш исходного договора,
восстановленного с исходным статусом и размером гарантии.
Изменение поля квитанции без совпадающего хеша отклоняется.
Прошли 55 тестов планировщика и кредита. Записи боевого договора
не изменялись. На последнем боевом тике 65123 второй заказ 65122
в работе, квитанции выпуска ещё нет.

2026-11-10 Backend M12/M13/M31/M35. На боевом тике 65123 запущен
второй заказ аммиачного топлива 65122. На «Эфирионе» до завершения
работы 6 льда и 48 криольда, на Центральном складе 78 льда.
Для старой гарантии подготовлена функция формирования квитанции
отмены без записи. Проверка на копии боевого состояния сохранила
исходные данные и отклонила четыре изменения доказательств:
неисчерпанный лот, перечисление SOL, накладную на исходный лот
и назначенный возврат долга. Боевая квитанция не записана.

2026-11-10 Backend M12/M13/M35. Тик 65121 подтвердил разгрузку
второго лота льда на «Эфирионе», накладная рейса 000151 `delivered`.
Локальный планировщик распознаёт отдельную отмену неисполненной
гарантии только с совпадающей квитанцией, нулевой доставкой, нулевым
возвратом и сохранённой идентичностью заявки. Следующая заявка
получает новый порядковый номер и собственный лот. 43 теста прошли.
Выпуск и формирование боевой квитанции отмены ещё не выполнены.

2026-11-10 Backend LIVE M12/M13/M35. Проверка старого водного договора
`fmrc:d9e32f06cbf13dfc6bf75894177a7beda385750c` подтвердила связь с
заявкой и лотом. Из исходных 30 льда 15 ушли через рынок, 15
израсходованы внутри станции. Нет резерва, накладной, перевозки,
квитанций расчёта или перечислений SOL. Остаток отсроченной гарантии
1 W. Предыдущее исправление идентичности имеет аудиторский хеш
`a9e14925dc721f38b4667aaea11057dad9a13fcc525d4a6e02f4e6067f120fe9`.
Основание для отдельной записи об отмене неисполненной гарантии
проверено чтением. Договор не изменялся. Тик 65119: рейс 000151
начал разгрузку льда на «Эфирионе».

2026-11-10 Backend LIVE M12/M13/M31/M35. На тике 65117 рейс
000151 погрузил лот льда и направился к «Эфириону». На станции 36
числится 21 еда, воды и аммиака нет. Заявка на 7 льда относится
к расширению производства и ждёт брокера. Заявка на 26 льда
привязана к исчерпанному лоту. Заявка на аммиак ждёт физического
запаса на станции 32. Из восьми караванов четыре ждут снабжения
экипажа в секторе 36, три ждут обслуживания там же, один ждёт
обслуживания на станции 32. Подтверждённого свободного каравана
для этих грузов пока нет.

2026-11-10 Backend LIVE M12/M13/M19/M35. На станции 32 подтверждены
0 ремкомплектов и 1 свободный мехатронный комплект. На Центральном
складе 1 ремкомплект и 2 мехатронных. Экспорт ждёт допуска пилота.
Для третьего курса восстановления медика и хранителя Теней
боевой реестр требует ещё 8 воды в секторе 36 и 8 аммиака
в «Сердце». Еда покрыта, отдельного дефицита энергии рейсов
в этом расчёте нет. Старый аварийный контракт на 5 ячеек завершён.
Рейс 000151 на тике 65115 ещё находится на погрузке.

2026-11-10 Backend LIVE M12/M13/M35. Рейс 000151 на тике 65115
начал погрузку в секторе 3. Для обычных кредитных грузов охрана
требуется от Теней. Эскорты Меридиана допускаются для специального
аварийного энергоконтракта. Оба штатных патруля Теней в секторе 36
ждут обслуживания. Каждый требует 1 ремкомплект, 1 мехатронный
комплект, 7200 секунд работ и затем экипаж из четырёх. Энергия
каждого равна резерву 4. Грузы породы и криольда остаются под резервом.

2026-11-10 Backend LIVE M12/M13/M35. Из трёх профинансированных
заявок Теней две сохраняют физический резерв (60 породы, 10 криольда)
и ждут подтверждённого эскорта, без накладных. Третья, на 26 льда,
привязана к исчерпанной старой партии и не имеет резерва или накладной.
Это прежний случай `physical_claimed_source_exhausted`, описанный
в решении KDN от 2026-10-25. История долга и идентичность партии
сохраняются. Тик 65113: шаттл 000151 достиг сектора 11 по пути к месту
погрузки в секторе 3.

2026-11-10 Backend LIVE M12/M13/M31/M35. Тик 65111: шаттл 000151
прошёл 24П к месту погрузки. Караван 323608 на станции 32 ждёт
сервисных припасов, энергия 6, состояние 85. Четыре его штатных
эскорта в секторе 32 с энергией 100. У Теней 12 энергии и 0 топлива
в «Сердце», статус нехватки персонала. Заявки на руду и реголит для
роста добычи ждут брокерского расчёта, ремкомплекта для слота 003 нет.
Три действующих кредитных договора по породе, льду и криольду
зафиксированы как профинансированные, факт доставки не подтверждён.

2026-11-10 Backend M12/M13. Подготовлен кандидат на точной боевой
логистике для торгового склада сектора 7. Склад не порождает корпус;
допуск требует квитанцию ввода корпуса и его прибытие к причалу.
На кандидате прошли 66/66 тестов. Боевой склад сектора 7 пока
отсутствует, корпусов у него нет. Кандидат ещё не выпущен.
Рейс 000151 на тике 65108 ещё идёт к месту погрузки; пилот 002
остаётся на лечении до 1794277013 и входит в общий грузовой пул.

2026-11-10 Backend LIVE M12/M13/M31. Выпущено сохранение
груза при переполненном приёмнике и повтор только этапа разгрузки.
Хеш `67608e937a8d3d2adf943f45371178c7e4184cce0a09a210d8709c3ad675d7ac`,
HTTP и БД ответили в 01:44:11 UTC. Копия предыдущего модуля
`/app/services/.unload-retry-h5uXcd/original.js`. Фактический случай
переполнения после выпуска ещё не наблюдался. Тик мира 129729
подтвердил вылет рейса 000151 со станции 32. Зарезервировано 6 льда
из экспедиции 62850 с Центрального склада для «Эфириона».

2026-11-10 Backend M12/M13/M35. На тике 65106 шаттл завершил
возврат рейса 000150, новый груз ещё не назначен. В Империи
400 еды и 84 льда на Центральном складе, обе цели снабжения
экспорта выполнены, отправка ждёт пилота. Активный топливный
контракт запрашивает ещё 3. На точном боевом модуле логистики
подготовлена защита переполненной разгрузки: сохраняет борт,
партию и резерв места, повторяет только разгрузку. Кандидат
прошёл 65/66 тестов против 64/66. Оставшийся тест сектора 7
падает и на боевой версии. Кандидат ещё не выпущен.

2026-11-10 Backend LIVE M12/M13/M19/M31. Тик 65105 подтвердил
возврат рейса 000150 через сектор 16. Второй рейс за льдом пока
не открыт. Штатный врач `npc_industry_coordinator_01` имеет
каноническую запись восстановления в секторе 4 и уже стоит
в очереди клиники. Как и экспортные пилоты, он ждёт освобождения
квалифицированной команды, которая лечит 002. Обход медицинских
допусков или назначение второго курса той же команде не требуются.

2026-11-10 Backend LIVE M12/M13/M19/M31. На тике промышленности
65103 шаттл 000150 возвращался через 24П. Следующий рейс за льдом
ещё не назначен. Штатный экспортный пилот 001 и подменные 004–007
в очереди клиники с блокировкой `qualified_clinician_unavailable`.
Санитарный корабль доступен в секторе 4. Врач и биотехнолог
Меридиана заняты лечением 002 до 1794277013. Штатный врач числится
на медицинском отдыхе, доступность false, зеркало здоровья 0,98.
Физический остаток лазарета: 4 лекарства, 16 воды, 11 кислорода,
4,664 гигиены и 7 ячеек.

2026-11-10 Backend LIVE M12/M13/M19/M31. На промышленном тике 65099
Центральный склад держит 3 топлива из заказа 65077 и 84 льда.
«Эфирион» держит 48 криольда. Боевой селектор предлагает следующий
рейс за 6 льда; фактическое назначение ещё не подтверждено.
Экспортный корпус доступен, штатный пилот 001 и все подменные 003–007
без допуска. Лечение 002 восстанавливает общий транспортный пул:
002 не входит в список экспортной подмены. Для внешнего рейса остаётся
необходимым восстановление штатного или допущенного подменного пилота.

2026-11-10 Backend LIVE M12/M13/M35. Тик мира 129725 подтвердил
разгрузку трёх единиц аммиачного топлива рейсом 000150 в Центральный
склад. Накладная `delivered`, лот заказа 65077, квитанция
`deliver:clinic-meridian-aid:000150:f6cb6592af2045106023`.
Выпущены сериализация отправки рейсов на одном корпусе и приоритет
подтверждённого аварийного экспорта. 76 профильных тестов комплекта
прошли. Боевые хеши логистики `f1f6e426b4af365d26cbc79b72bc169b2031613045262957f190a79fa9f352b8`
и экспорта `ee8cdade01faaf32e3dffba7040c8683a51ae69a35131e0bda440f4bf7a7f246`.
HTTP и БД ответили в 01:36:09 UTC. Резервные копии в
`/app/services/.serial-export-OsWKrP`. Фактическая конкуренция рейсов
после выпуска и экспорт топлива на станцию 32 ещё не подтверждены.

2026-11-10 Backend LOCAL M12/M13/M35. Для сериализации рейсов
собран кандидат на точном боевом модуле логистики. В общей серии
кандидат прошёл 64/66, исходный модуль 63/66. Кандидат исправляет
проверку отправки уже поставленных в очередь рейсов. Два расхождения
объектов обмена и переполненного приёмника воспроизводятся на обеих
версиях. На снимке боевой промышленной логистики активных рейсов
этого контура и противоречивых назначений не обнаружено. Шаттл
отдельного контура 000150 продолжает разгрузку. Выпуска пока нет.

2026-11-10 Backend LOCAL M12/M13/M35. Проверка общей очереди обнаружила,
что два рейса с резервом могли присвоить один корпус на одном тике.
Теперь рейс ждёт свободный корпус, сохраняя свой резерв. В очереди
отправки подтверждённый аварийный экспорт рассматривается первым.
66 тестов прошли. Проверка доставки всего ассортимента теперь выделяет
тики на последовательные рейсы одного корпуса. Выпуска пока нет.
На боевом тике 65097 шаттл 000150 начал разгрузку в секторе 3.

2026-11-10 Backend LIVE M12/M13/M35. Тик мира 129723 подтвердил
заявки станции 32 по физическим остаткам: 1/120 еды и 21/240 льда.
Центральному складу выставлены цели 44 еды и 70 льда с резервами.
На промышленном тике 65096 рейс 000150 погрузил точный лот
заказа 65077 и летит к Центральному складу. Накладная `loaded`.
Локальная поправка рассматривает подтверждённый аварийный груз
первым и не ставит обычные заявки на занятый этим рейсом корпус.
44 теста прошли. Поправка приоритета пока не выпущена.

2026-11-10 Backend LIVE M12/M13/M19/M35. Выпущен учёт подтверждённых
физических запасов для экспортных заявок станции 32 вместе с проверкой
открытого лечения обоих типов экспортных пилотов. Прошли 90 тестов.
Хеш боевого модуля
`8d8298191eff6e0955d47eda7262b4020548c5ed69e4849a33addc5af4e2f291`.
HTTP и БД ответили после перезапуска в 01:29:14 UTC. Резервная копия
`/app/services/.export-physical-6tFTl9/original.js`. Новые боевые
заявки после выпуска ещё не зафиксированы. Последняя запись рейса
000150 подтверждает начало погрузки, лот пока на «Эфирионе».

2026-11-10 Backend M12/M13/M35. На станции 32 числятся 350 еды
и 494 льда, но подтверждённые свободные лоты дают 1 еду и 21 лёд.
Старый боевой экспорт на копии снимка счёл обе цели закрытыми.
Локальная версия открыла пополнение с физическим дефицитом 119 еды
и 219 льда, сохранив лимит одной партии на запрос к Центральному складу.
Прошли все 33 экспортных теста. Выпуск учёта пока не выполнен.
На боевом тике 65093 шаттл 000150 начал погрузку на «Эфирионе».

2026-11-10 Backend M12/M13/M19. Сравнение на всей серии экспортных
тестов: точная боевая версия 29/33, кандидат клинической защиты 30/33.
Тест допуска исправлен. Три расхождения учёта запасов и целевых объёмов
воспроизводятся на обеих версиях. Кандидат пока не выпущен. Тик мира
129721 завершился без ошибок, шаттл 000150 достиг сектора 11 на
промышленном тике 65091. Заводской лот ещё под резервом, погрузки нет.

2026-11-10 Backend M12/M13/M19. Для защиты экспортного допуска собран
кандидат из точного боевого файла. Изменены только две проверки
клинической операции, у штатного и подменного пилота. Прошли 6
профильных тестов кандидата, SHA-256
`6baffad75e158bf6a3606f0f330d3cf38e6ca5f9906e42aaeef8a07d64accf58`.
Выпуск ожидается после текущего наблюдения рейса. На боевом тике
65089 шаттл 000150 достиг сектора 16, лот 65077 на заводе под резервом.

2026-11-10 Backend LOCAL M12/M13/M19. Допуск экспортного рейса
теперь тоже проверяет активную клиническую операцию у штатного
и подменного пилота. Проверка воспроизводит случай, когда состояние
здоровья уже разрешает работу, а лечение ещё открыто. 48 тестов прошли.
На боевом снимке рейс 000150 ещё направляется к заводу; лечение 002
продолжается до 1794277013. Поправка экспортного допуска пока локальна.

2026-11-10 Backend LIVE M12/M13/M31. Тик мира 129719 завершился без
зафиксированных ошибок. На промышленном тике 65087 шаттл 000150
вылетел со станции 32 за 3 единицами топлива. Зарезервирован точный
лот заказа 65077. Лот пока на «Эфирионе», Центральный склад его
ещё не получил. Боевой ID рейса `clinic-meridian-aid:000150:f6cb6592af2045106023`.

2026-11-10 Backend LIVE M12/M13/M31. Выпущена защита от дублирования
погрузки топлива: резервный шаттл уступает штатному рейсу с назначенным
пилотом до появления резерва лота. Прошли 73 локальных теста. Боевой
хеш `d1d4a095c964f768909677584e063b646ce20561ade4852440857d61217e44ad`.
HTTP и БД ответили в 01:20:20 UTC. Резервная копия
`/app/services/.aetherion-admission-sOl3XB/original.js`.
Тик мира 129719 в обработке, рейс 000150 в боевой БД ещё не зафиксирован.

2026-11-10 Backend M12/M13/M31. Боевой шаттл закончил рейс 000149.
На тике 65084 новый рейс ещё не создан, топливо заказа 65077 на заводе.
На копии боевого состояния следующий рейс 000150 выбрал точный лот
3 топлива. Локальный регрессионный тест выявил окно между допуском
штатного пилота и резервированием груза в следующем тике. Шаттл теперь
уступает штатной заявке с уже назначенным пилотом и совпадающим
маршрутом. Прошли 73 теста. Эта дополнительная защита пока локальна.

2026-11-10 Backend LIVE M12/M13/M31. Тик 65080 подтвердил выпуск
3 единиц аммиачного топлива заказом 65077. Кандидат маршрута на
боевом снимке выбрал точный лот этого выпуска с «Эфириона» на
Центральный склад. Выпущен только модуль маршрута, контрольная сумма
`6f3811882da4c615d6223672864419d3df614ecefb5d3621ef4d718b8ab425f7`.
Боевой контейнер работает, HTTP и БД проверены в 01:17:13 UTC.
Копия предыдущего модуля: `/app/services/.aetherion-output-g3wPA7/original.js`.
Фактическая отправка нового рейса и разгрузка ещё не подтверждены.

2026-11-10 Backend LOCAL M12/M13/M31. При подтверждённом запросе
обслуживания каравана и недоступности штатного перевозчика шаттл
Меридиана может перевезти до одной партии готового топлива с «Эфириона»
на Центральный склад. Проверяются производственная квитанция, точные
лоты, отсутствие параллельной доставки и вместимость склада.
На копии боевого заказа 65077 выпуск даёт 3 топлива, обычный рейс
блокируется отсутствием пилота. Локальный прогон провёл обе партии
до Центрального склада шаттлом без штатных пилотов. Экспорт проверен
с отдельно допущенным пилотом. Прошли 73 теста. Боевого выпуска пока нет.

2026-11-10 Backend LIVE M12/M13/M31. «Эфирион» запустил боевой
заказ `production:pilot.refine.ammonia_propellant.v1:65077`.
На тике 65078 заказ закрепил точные 6 единиц льда рейса 000149
и 2 единицы криольда экспедиции 51020. Назначен
`npc_apprentice_materials_01`. Квитанции выпуска на этом тике нет.
Мировой планировщик продолжил обработку после наблюдения длительного
тика; счётчик ошибок на проверенном снимке был 0.

2026-11-10 Backend LIVE M12/M13/M31. Рейс 000149 разгрузил на
«Эфирионе» точный лот из 6 единиц водяного льда. Накладная
`delivered`, квитанция `deliver:clinic-meridian-aid:000149:3ca85c3aeb741a806af9`.
На промышленном тике 65076 на заводе было 6 водяного льда и 50 криольда.
На копии боевого состояния штатный рецепт запустился с существующим
учеником, без блокировок. Это пробный запуск в памяти. На том же боевом
снимке производственный заказ и выпуск топлива ещё не зафиксированы.

2026-11-10 Backend M12/M13/M31. Боевой рейс 000149 достиг «Эфириона»
в секторе 11 и перешёл в фазу разгрузки на промышленном тике 65074.
Накладная пока `loaded`, квитанция разгрузки отсутствует, блокировок
шаттл не записал. Локальный сквозной тест сверяет происхождение обеих
партий топлива с точными лотами льда двух разных рейсов и прошёл.

2026-11-10 Backend M12/M13/M31. На боевом тике 65072 накладная
рейса 000149 перешла в `loaded`. На шаттле 6 водяного льда в одном
лоте, остаток центрального склада 84. «Эфирион» ожидает разгрузку.
Локальный сценарий отдельно проверяет, что первые 3 единицы топлива
целиком образуют имперский резерв и не открывают экспорт. После
второй произведённой партии экспорт физически разгружается на станции 32.
Прошли 10 тестов.

2026-11-10 Backend M12/M13/M31. На боевом тике 65070 шаттл 000149
начал погрузку льда в секторе 3. «Эфирион» имел 50 криольда и 0
водяного льда, переработка ещё не началась. Локальный интеграционный
тест теперь начинает с нулевого запаса топлива: два подвоза льда,
два выпуска по таймеру и две перевозки на центральный склад
формируют резерв 3 топлива и экспорт 3 на станцию 32. Учёт сверяет
две квитанции выпуска и сохраняет 40 льда. Допуск пилота для внутренних
рейсов задан в фикстуре. Прошли 10 тестов, боевое топливо ещё не подтверждено.

2026-11-10 Backend LIVE M12/M13/M19. На боевую версию пула грузовых
пилотов наложена только проверка активного `clinicalOperationId`.
На точном кандидате прошли 34 применимые проверки. Тест накопления
дефицита относится к отдельной локальной поправке и в выпуск не вошёл.
Хеш в контейнере
`8da399bb21fca6d9ecf93c62eeb30fafc2a7b0384959828a7e4e81b8af0adb20`,
`/health` и БД ответили после перезапуска в 01:05:45 UTC.
Резервная копия: `/app/services/.crew-clinical-mNNstP/original.js`.

2026-11-10 Backend LOCAL M12/M13/M19. Грузовой допуск именного
пилота закрыт на всё время активной клинической операции, даже
если другая проекция уже показывает допуск по здоровью. Выписка
снимает идентификатор операции, после чего применяются обычные
условия допуска. Прошли 35 тестов. Боевого выпуска пока нет.
На боевом тике 65066 все шесть пилотов без допуска. Пилот 002
занимает койку, расход пяти видов припасов подтверждён, окончание
курса назначено на 1794277013. Шаттл 000149 идёт через сектор 11
за партией из 6 единиц водяного льда для «Эфириона».

2026-11-10 Backend LIVE M12/M13/M31. На промышленном тике 65064
шаттл 000149 вышел за водяным льдом. Боевой селектор подтвердил
доступность аварийного маршрута на «Эфирион» при отсутствии допущенного
штатного пилота. Разгрузка и выпуск топлива пока не подтверждены.
Грузовой пул достиг лимита в 6 именных пилотов. На том же снимке
планировщик зафиксировал 14 актуальных запросов при устойчивом дефиците.
Карточки числятся доступными, но назначение штатного пилота отклоняется.
Три выпускника академии отмечены как раненые. Подготовка сверх лимита
не является способом восстановления этой действующей группы.

2026-11-10 Backend LOCAL M12/M13/M19. Повторяющаяся нехватка грузовых
пилотов сохраняет часть накопленного сигнала после короткого перерыва.
В тики без актуальных заявок счётчик убывает. Без актуальной заявки
обучение не запускается, а порог, лимит пилотов и физические требования
академии сохранены. Прошли 20 тестов экипажей и грузовых корпусов.
Запущен повторный сквозной прогон до станции 32. Боевого выпуска пока нет.

2026-11-10 Backend LIVE M12/M13. На промышленном тике 65060
квитанция `consume:population:65060:hygiene_supply` подтвердила
списание 0,216 гигиены из первой произведённой партии 64896. Её
остаток 0,76. Вторая партия 65034 пока хранится целиком (4 единицы).
На «Эфирионе» подтверждены 50 криольда, 0 водяного льда и доступный
корпус без рейса. Заявка каравана 323608 на 3 топлива активна.

2026-11-10 Backend LOCAL M12/M13/M19. После разграничения занятости
и дефицита квалификаций прогон на 1200 тиков дошёл до состояния без
активного ученичества и кадровых блокировок в конце прогона. Станция 32
и центральный склад остались без ячеек. Среди последних блокировок
нет пилота для подвоза медных шин на завод энергоячеек, а металлургия
ждёт корпуса для подвоза руды и камня. Оба контура расширения транспорта
в состоянии наблюдения дефицита.

2026-11-10 Backend LOCAL M08/M09/M13/M19. Если здоровый действующий штат
может составить требуемую бригаду, а свободные сотрудники сейчас не могут,
производство фиксирует занятость квалифицированных работников. Такой
сигнал не создаёт заявки на обучение. Повторяющийся реальный дефицит
квалификаций по-прежнему учитывается. Восемь профильных тестов прошли.
Запущен сквозной прогон поставки ячеек на станцию 32. Боевой выпуск
этой поправки пока не выполнен.

2026-11-10 Backend LOCAL M12/M13. Планирование дополнительных грузовых
корпусов учитывает свежесть каждой заявки, а не только общий сигнал
дефицита. Объект, достигший лимита корпусов, не задерживает расширение
другого объекта с актуальной заявкой. Проверки бюджета, материалов,
энергии, персонала и времени строительства сохранены. 24 теста прошли.
Прогон станции 32 до этой поправки подтвердил завершённый уровень
производства 48→49 у ученика и второй курс той же профессии. Переработка
оставалась ограничена отдельным назначением специалиста уровня 55.
Доставка энергоячеек на станцию 32 и эффект изменения в бою не подтверждены.

2026-11-10 Backend LOCAL M12/M13/M19. Прогон после изменения очереди
ученичества снова достиг 1200 тиков с нулевым остатком ячеек на складе
и на станции 32. Доставки на обслуживание добытчиков прошли. Отчёт
симуляции теперь включает навыки всех промышленных работников, завершённое
ученичество, текущий маршрут ученика и его блокировки. Изменение очереди
остаётся локальным. На боевом тике промышленности 65056 партия гигиены
65034 целиком лежит на складе, её списание пока не подтверждено.
Отдельный прогон кадрового сигнала до 2000 тиков также не доставил
ячейки на станцию 32. К этому сроку обучение завершилось, две машины
сектора 16 ждали обслуживания, третья обслуживалась. Последняя заявка
на отправку ремкомплекта ждала транспортный корпус, а партия ячеек
разгружалась в сервисном депо. Дефицит сохраняется после обучения.

2026-11-10 Backend LIVE M12/M13. Второй цикл гигиены дошёл до физической
разгрузки. Шаттл 000148 доставил 4 единицы из Центрального переработчика
в `imperial_civic_hygiene_bay_3`. В боевом реестре накладная имеет статус
`delivered` и ссылается на точный производственный лот квитанции 65034.
Шаттл возвращается на станцию 32. Выдача партии потребителям ещё не проверена.

2026-11-10 Backend LOCAL, M08/M09/M13/M19. Повторяющийся конфликт при
распределении разных специалистов между ролями создаёт заявку на ученичество.
Заявка без подходящего кандидата больше не блокирует остальные. Перед
назначением проверяются личность NPC, здоровье, маршрут и энергия перелёта.
Семь целевых тестов прошли, включая платное обучение на объекте и возвращение
того же NPC. В предыдущем прогоне на 1200 тиков ячейки производились и уходили
на обслуживание добытчиков, а экспорт на станцию 32 остался незамкнутым.
Изменение ещё не выпущено на сервер.

2026-11-10 Backend LIVE M32. Казармы могут открыть заявки на учебные
материалы до доставки комплекта корпуса, если есть запись об открытии
одобренного Советом проекта с совпадающими projectId, lineId и мандатом.
Проекты с доставленными деталями сохраняют приоритет. Курс по-прежнему
требует своих материалов, нужд, энергии и времени. 12 тестов прошли.
Повтор на прочитанном боевом снимке: слот 003 открывает одну группу на
7 мест с потребностью в 2 медконцентратах, 2 ремкомплектах и 4 ячейках.
Повтор через 60 с не меняет результат. Реестр состава пуст, обучение не
началось. Сравнение с боевым файлом показало единственный изменённый блок
отбора проекта. Модуль выпущен в текущий `game_backend`, /health отвечает,
хеш 058e6233f9629839208308df400070c93d4b857e8789ea14746676e5c8c41b3a.
Старый файл: `/home/deploy/dlw-barracks-backup.CnS8ph/original.js`.
Тик 129660 завершился без сбоев, создана одна группа слота 003 на 7 мест.
Реестр состава пуст; получено 0/2 ремкомплектов, 0/4 ячеек и 0/2
медконцентратов. Курс ещё не начался.
Тик 129661 без сбоев передал три заявки в торговый планировщик.
Медконцентрат 2 привязан к товару на станции 32 и ждёт брокерского расчёта;
ремкомплекты 2 и энергоячейки 4 имеют статус дефицита на станции 32.
Образ `game-backend:runtime-parity-training-candidate-20261110`
(`sha256:99f5d314bf70f71e9a97e0ec8e21dacab162692aec59436cb6d7087a5249e675`)
содержит этот выпуск и совпадает с работающим контейнером по всем 19
изменённым JS/JSON. Синтаксис модуля проверен при сборке. Рабочий
контейнер не пересоздавался. Обновлённый образ на том же отдельном снимке
прошёл мировой тик 114023 → 114024 за 44,829 с, failures=0.

2026-11-10 LIVE M32. Совет Теней одобрил автономный заказ на «Костегрыза»
в слоте 003. Проект `shadow-fleet-expansion:bonegnawer_miner:slot-003:g001`
ждёт пять видов физических компонентов, получено 0, корпус не создан.
Химический двигатель 1 на станции 32 ждёт брокерского расчёта. Сталь,
мехатроника, энергоячейки и ремкомплект имеют дефицит по заявкам станции 32.

2026-11-10 LIVE M17/M31/M35. Восстановление штата Теней завершило поколение 2
и выставило заявку следующего курса на 8 воды в секторе 36 и 8 аммиачного
топлива в буфере энергосети. Заявка хранится в модуле восстановления.
Тендер читает запас гражданского депо и не отправляется при нулевом запасе.
Физический маршрут от закупки топлива до этой заявки пока не подтверждён.
Криолёд 10 на направлении 32 → 36 ожидает подтверждённый эскорт
(`exact_finite_escort_reservation_required`); оба штатных патруля Теней
на обслуживании. Заявка на воду 7 ждёт расчёта брокера, у заявки на воду 26
исчерпан физический лот. Караван 323608 в секторе 32 ждёт ремкомплект
и аммиачное топливо. Раздельные блокировки требуют раздельного восстановления.
Сверка договоров показала, что именно криолёд 10 и отдельная вода 26 уже
профинансированы кредитом Меридиана (долг 1 W по каждому). Смена лота для
воды должна сохранить или штатно закрыть обязательство; повторная оплата
не нужна. Вода 7 и двигатель к этим договорам не относятся. Повторный
аудит 2026-11-10 подтвердил: исходный водный лот 30 исчерпан списаниями
15 через рынок и 15 на внутренние нужды, резерва и накладной на него нет.
Это известный договор LIVE194 с сохранённым долгом, не груз в пути.
2026-11-10, аудит стыка W-кредита и склада. Обычный W-бартер имеет точный
складской hold и снимает его по квитанции грузового резерва или физического
возврата оплаты. Кредит защищает идентификаторы плана, но не количество
от рыночного и внутреннего расхода. Ожидающие кредиты на породу 60 и
криолёд 10 пока имеют целые партии, без складского hold. 34 действующих
проверки обычного hold, брокера и закрепления кредитного плана прошли;
интеграция кредитного hold и восстановление исчерпанной воды ещё открыты.

2026-11-10 Backend LIVE M12/M13/M35. Планировщик повторно проверяет
кредитные заявки в `awaiting_guarded_route` по исходной квитанции договора
и доступному остатку той же физической партии. Возвращение эскорта позволяет
зарезервировать одну перевозку по уже выданному кредиту. Повторная выдача
кредита не требуется. Проверено 75 профильными тестами. Контрольная
сумма файла в работающем контейнере совпала, healthcheck базы прошёл.
Физический рейс по этому изменению ещё не наблюдался. Отдельный складской
резерв при выдаче кредита остаётся открытым.

2026-11-10 Backend LIVE M12/M13/M35. При выдаче нового W-кредита
`eternal-shadows-industrial-procurement` закрепляет количество на физическом
лоте станции 32 в той же операции. `eternal-shadows-mainline-demand-planner`
снимает резерв по квитанции накладной. Склад может расходовать свободный
остаток партии, пока зарезервированная часть ждёт эскорт. Погашение W-долга
до отправки сохраняет обязательство доставить товар. Проверки выдачи,
повтора, расхода свободного остатка и перехода в накладную прошли в составе
103 тестов. Выпущен отдельный патч поверх боевых версий закупок и
планировщика. Оба хеша совпали с проверенным кандидатом, healthcheck базы
прошёл. Первый снимок capital-01 после выпуска показывает 0 новых
резервов и две старые заявки в ожидании эскорта: порода 60 и криолёд 10.
Ретроактивный резерв старых контрактов этим выпуском не создаётся.

2026-11-10 Backend LIVE M12/M13/M35. Планировщик распространяет складской
резерв на старые профинансированные заявки, ожидающие эскорт. Требуются
полный остаток исходной физической партии и совпадение хеша квитанции.
Запись привязки в договоре и складской резерв сохраняются в одной
транзакции мирового тика. Повторная обработка сохраняет исходную квитанцию
и один резерв. Партия воды 26 исчерпана и под правило не подпадает.
В `capital-01` мировой тик 129672 завершился без ошибки. Складской
журнал подтвердил два резерва в состоянии `reserved`: порода 60 и криолёд 10.

2026-11-10 Backend LIVE M11/M12/M13/M31. На обоих штатных патрулях Теней
ремонт остановлен из-за отсутствия ремкомплекта и мехатроники в запасе
обслуживания. На станции 32 ремкомплектов 0, мехатроники 1. Имперский
экспорт фиксировал `export_pilot_unavailable` на деталях и расходниках.
`imperial-hightech-export` теперь передаёт в систему подготовки пилотов
заявку на физически обеспеченную партию при недоступном экипаже и исправном
закреплённом транспорте. Дополнительный выпускник допущен к смене по
совпадающей квитанции академии и штатным проверкам здоровья и занятости.
Локально прошли 44 теста, изолированный боевой патч прошёл 16 проверок.
Выпуск подтверждён контрольной суммой и healthcheck.

2026-11-10 Backend LIVE M12/M13/M35. После выписки пилота 003 журнал
зафиксировал новый урон от дефицита гигиены. В момент сверки единственная
квалифицированная бригада Меридиана уже лечила пациента, другие ожидали.
Порог раннего пополнения гражданской гигиены увеличен с одного до двух часов
потребления. Отдельный защищённый остаток донорских запасов сохраняет часовой
порог. На живом снимке с остатком 2,272 новая политика выбрала две единицы
технической воды для физического рейса 3 → 11. Прошли 50 тестов.
Тик 129677 подтвердил рейс `clinic-meridian-aid:000146:108c5b8b6be33f38e4e3`.
Резерв двух единиц воды активен. Шаттл вышел из 32 к складу сектора 3
по маршруту 32 → 16 → 24П → 11 → 3. На центральном складе есть 24 волокна,
а на входе переработчика обоих ингредиентов ещё нет.
На тике 129678 шаттл прошёл первое ребро маршрута и находился в секторе 16
на пути к погрузке. Погрузка и разгрузка пока не подтверждены.
Тик 129681 перевёл рейс 000146 в `loading_at_source` на складе сектора 3.
Тик 129682 подтвердил погрузку двух единиц воды. Складская накладная
`meridian-emergency-shipment:clinic-meridian-aid:000146:108c5b8b6be33f38e4e3`
имеет статус `loaded`, шаттл отправлен к переработчику сектора 11.
Тик 129683 перевёл шаттл в `unloading_at_destination` в секторе 11.
На этом тике груз ещё учтён на борту, квитанция приёмки не создана.
Тик 129684 закрыл доставку рейса 000146 квитанцией
`deliver:clinic-meridian-aid:000146:108c5b8b6be33f38e4e3`. Все две
единицы воды находятся в трёх лотах склада переработчика. Шаттл
возвращается на станцию 32. Следующий выбранный груз — одна единица
волокна 3 → 11. Инженер экспедиции выписан с 100 HP и допуском к работе.
Амбуланс вылетел за транспортным пилотом 002, лечение ещё не началось.

2026-11-10 Backend LIVE, аудит M31/M35 на тике 129685. Все 24 назначенных
энергетика Муравейника без сознания. В «Сердце» 12 энергии, 0 топлива.
Курс восстановления поколения 3 ждёт 8 воды на станции 36 и 8 аммиачного
топлива в энергосети. У станции 32 есть 494 воды, у станции 36 — 0.
Караван 323608 на станции 32 ждёт 1 ремкомплект и 3 топлива.
Семь караванов у станции 36 ждут провизию или обслуживание. Вода на
складе 32 сама по себе не закрывает требование в секторе 36.

2026-11-10 Backend LIVE M12/M31/M35. Аварийный расчёт за перевозку
энергоячеек передаёт курьеру связанный ID плана и сумму W из подтверждённой
квитанции сбора. Формат хранимой квитанции сохраняется. До исправления
сценарии аварийной перевозки падали на `bound-atomic-w-settlement-required`;
после него прошли 30 тестов перевозки и физического восстановления штата.
Боевой файл и healthcheck подтверждены. Новый аварийный рейс не наблюдался.

2026-11-10 LIVE M12/M13/M31/M35. Восстановление каравана 323608 зависит
от выпуска аммиачного топлива. «Эфирион» имеет 50 аммиачного криольда
и 0 воды на входе. Для первой партии нужны 6 водяного льда и 2 криольда,
выход — 3 топлива. В центральном складе есть 90 водяного льда.
Внутренний маршрут 3 → «Эфирион» зарегистрировал
`industrial_transport_pilot_unavailable`. Готового аммиачного топлива
на имперских складах при проверке нет. На тике 129687 пилота 002 приняли
на борт медицинского шаттла, он в пути в лазарет.

2026-11-10 Backend LIVE M12/M13/M31. Существующий шаттл Меридиана
может довезти недостающую воду для одной партии топлива на «Эфирионе»
при подтверждённом запросе обслуживания каравана на станции 32.
Проверяются доступность штатного перевозчика, остальные физические
ингредиенты, отсутствие уже идущей поставки и защищённый остаток
40 единиц льда на центральном складе. Гражданское снабжение сохраняет
приоритет. Испытание подтвердило физическую доставку 6 воды с остатком
40 и без создания топлива самой перевозкой. Прошёл 51 тест.
Хеш боевого файла и healthcheck подтверждены. В живом мире рейс
000147 вышел за волокном, новый рейс на «Эфирион» ещё не наблюдался.
Отдельная сквозная локальная проверка продолжила этот рейс штатным
рецептом «Эфириона»: из 6 воды и 2 криольда после полного таймера
выпущено 3 топлива. Транспорт от завода к складу и станции 32 этой
проверкой не покрыт. На боевом тике 129689 рейс 000147 достиг сектора 16
по пути за волокном, а пилот 002 ещё ехал в лазарет.
Расширенная локальная проверка довела тот же произведённый лот до склада 32
двумя штатными перевозками с подтверждённой квитанцией выпуска. В фикстуре
восстановлен допуск одного пилота и предусмотрен исходный резерв 3 топлива
на центральном складе. Экспорт зачислил 3 топлива на станцию 32 и оставил
этот резерв в центральном складе. Прошли 64 профильные проверки.
В бою лечение пилота 002 началось, на тике 129691 рейс 000147
начал погрузку волокна в секторе 3.
Тик 129692 подтвердил завершение погрузки и отправку волокна на переработку.

2026-11-10 Backend LIVE M12/M13. Перед обслуживанием и отправкой
караванов станция 32 считает свободный физический остаток через
`availableLots`. Ранее сумма включала складские резервы и могла запустить
рейс, чьё списание затем отклонялось. Тест подтвердил ожидание у причала
при полностью зарезервированной воде без изменения резерва. Прошли 65
локальных тестов и 5 проверок изолированного патча на боевой версии.
Хеш модуля и healthcheck подтверждены.

2026-11-10 Backend LIVE M12/M13. Заявка обслуживания каравана на станции
32 теперь вычисляет точный дефицит из свободной физической части партии.
Уже зарезервированный ремкомплект остаётся за исходным договором, а
экспорт видит недостающую единицу. Неоплаченная разгрузка в том же тике
по-прежнему ждёт завершения расчёта. Прошли 87 локальных тестов и 6
проверок изолированного боевого файла, хеш и healthcheck подтверждены.
Тик 129693 перевёл рейс 000147 в разгрузку волокна у переработчика.
Тик 129694 подтвердил приёмку волокна квитанцией
`deliver:clinic-meridian-aid:000147:1892cc85ce49663ab71d`. Шаттл возвращается,
новый производственный заказ на момент этой сверки ещё не запущен.
Тик 129695 запустил партию гигиены 65034. Журнал производства подтвердил
резерв физического сырья и 5 единиц энергии. Выпуск ещё не подтверждён.
Совместная проверка 73 тестов подтвердила приоритет готовой гигиены
при одновременной заявке на лёд для «Эфириона».
Тик 129696 подтвердил выпуск 4 единиц гигиены по квитанции
`receipt:production:pilot.civic.hygiene_supply.v1:65034`. Весь лот
находится на складе Центрального переработчика, физическая отгрузка
на момент этого снимка не подтверждена.
Тик 129697 отправил шаттл за всем лотом 65034. Рейс
`clinic-meridian-aid:000148:1610c3b7f75890306a13` держит резерв четырёх
единиц готовой гигиены; погрузка ещё не зарегистрирована.

2026-11-10 LOCAL M12/M13/M32/M35. Длительный прогон станции 32 и обмена
аммиаком завершился результатом 33/39. Подтверждены доставка физического
аммиачного топлива, исходного криольда и руды с выпуском T0 двигателя.
Шесть сценариев достигли лимитов 1200–1800 тиков, в том числе энергоячейки,
криогенные насосы, детали оружия и снабжение обучения. Запущено отдельное
воспроизведение энергоячеек с сохранением полного отчёта о блокировках.

2026-11-10 Backend LIVE M12/M13/M32/M35. При конкуренции за один товар
планировщик Теней распределяет свободные лоты сначала на ремонт,
восстановление и обучение уже набранного резерва, затем на расширение
флота и образцы исследований T5/T6. Закреплённые договоры учитываются
до распределения. Проверка 9 ячеек отдала 4 учебной группе и 5 корпусу
вместо двух исследовательских заявок. Прошёл 61 тест, боевой хеш и
healthcheck подтверждены. Новая заявка в боевой БД ещё не проверена.
На тике 129700 в боевой БД подтверждены заявки на 4 ячейки для обучения,
3 для корпуса, 2 для T5 и 0 для T6. Платёж и физическая доставка ожидаются.
Отдельный upstream-прогон снова достиг 1200 тиков: ячейки физически
производились, но шли на обслуживание добытчиков; к концу не хватало
свободных специалистов переработки уровня 55 для компонентов.

2026-11-10 Backend LOCAL M11/M12. Три последовательных конфликта
назначения разных ролей теперь учитываются как кадровый дефицит.
Повтор в том же тике не повышает счётчик. Исчезновение конфликта прекращает
действие такого сигнала, новый конфликт начинает новый ряд наблюдений.
Прежние требования к живому ученику, сырью, энергии и таймеру сохраняются.
Прошли 9 профильных тестов; сквозное воспроизведение энергоячеек запущено.

2026-11-10 Backend LIVE M12/M13. Экспорт в сектор 32 выбирает на
центральном складе партии с квитанцией происхождения, закрепляет точные
лоты в заявке и проверяет защищённый остаток при погрузке. Приёмка
выбирает только доставленные лоты данной накладной, даже если на доке
есть тот же товар от другого рейса. До выпуска активных экспортных
накладных не было. Прошли 42 локальные проверки и 9 проверок
изолированного боевого патча, хеш и healthcheck подтверждены.

2026-11-10 Backend LIVE M35. Клиника использует один заблокированный
снимок промышленного состояния после пополнения запасов для отбора
нового пациента и сортировки очереди. Снимок очереди после обработки
активных операций по-прежнему загружается отдельно. Измеренный размер
полного JSON до патча — 136 510 049 байт. Прошли 42 клинических теста,
боевой файл и healthcheck подтверждены. Влияние на длительность тика
ещё не измерено.

2026-11-10 Backend LIVE M35. Если закупка не меняет логистику и состав
экипажей, клиника записывает только `clinicalProcurement`, `clinicalCare`
и ревизию, а уже загруженный снимок передаёт в отбор пациентов. Попытки
назначить транспорт сохраняют полное состояние, включая заявки на
экипаж при блокировке рейса. Прошли 43 теста, включая проверку частичной
записи в PGlite. Хеш боевого модуля и healthcheck подтверждены.
Дополнительно прошли 20 проверок SQL-очереди, передачи пациентов и проекции
здоровья. После выпуска завершился мировой тик 129683 без ошибки.
Разница в 126 секунд между отметками запуска соседних тиков
не является замером вклада клиники в длительность тика.
Тик 129679 подтвердил проход шаттла через сектор 11 на пути к источнику.
Промышленный тик 64999 подтвердил независимый блок экспорта: на «Аурионе»
есть 2 ремкомплекта, внутренние рейсы к складу и доку 32 ждут пилота.
На центральном складе свободный запас не превышает защищённый порог ни
по ремкомплектам (1 из 4), ни по мехатронике (2 из 2), ни по расходникам
жизнеобеспечения (4 из 4). Новая заявка экспортного рейса на пилота
пока не должна формироваться для этих партий.
Резервный перевозчик Теней 3602 имеет 20 энергии и 100% состояния корпуса,
но экипаж 0/4. Штатная проверка вернула `fallback_carrier_crew_missing`;
припасы депо также нулевые. Доступный резервный режим привязан к заявкам
восстановления флота и не подменяет оплату обычной заявки на воду.

2026-11-10 Backend LIVE M12/M13/M35. Рейс Меридиана 000144 физически
разгрузил 1 волокно у Центрального имперского переработчика. На тике 129633
партия 64896 зарезервировала это волокно и 2 воды из рейса 000143 для выпуска
4 гигиены. Тик 129634 подтвердил выпуск всех 4 единиц в лот
`production:receipt:production:pilot.civic.hygiene_supply.v1:64896`
на складе переработчика. На тике 129638 Меридиан начал погрузку всей партии
для Гражданского узла гигиены сектора 3, рейс `000145`. Это отдельный
получатель. Военный лазарет имеет 5,164 свободной гигиены при пороге 4.
Тик 129641 подтвердил зачисление всех 4 единиц того же лота на склад
`imperial_civic_hygiene_bay_3`, квитанция
`deliver:clinic-meridian-aid:000145:ddd5086693724a7bfdbf`. Шаттл возвращается
в сектор 32. Промышленный тик 64920 списал 0,216 из этого лота на
потребности населения, квитанция `consume:population:64920:hygiene_supply`.
На 64921 остаток 3,784. Физический цикл этой партии подтверждён на бою
от двух рейсов сырья до потребления.

2026-11-10 Backend LIVE M12/M31/M35. На промышленном тике 64921 заявки
каравана 323608 открыты при нормальном гражданском резерве. Для целевых
остатков в центральном складе недостаёт 4 ремкомплектов и 6 топлива.
Реестр зафиксировал `industrial_transport_pilot_unavailable` для перевозки
ремкомплекта «Аурион» → экспортный док 32 и для подвоза стали к «Ауриону».
На 64923 Илар Кейн ждёт квалифицированного медика. Единственный местный
специалист с медициной 60+ и диагностикой 50+, Селена Вард, в медицинском
отдыхе при 98 HP. Рен Таллис и Аэла Корн физически находятся на клиническом
назначении инженера экспедиции. Переброски или снятия назначения не было.

2026-11-10 Backend LIVE. Новые попытки захвата тика пропускают занятую строку
планировщика через `FOR UPDATE SKIP LOCKED`. Рабочий тик удерживает свой
прежний lock до commit. 7 профильных проверок. Сравнение с текущим боевым
файлом подтвердило, что единственное изменение находится в захвате тика.
На контрольном замере тик 129637 был в работе 31 секунду, ожидающих
блокировки соединений не было. Изолированный PostgreSQL 15, два соединения:
захват с истёкшим lease пропустил занятую строку за 4 мс, первый тик
завершился штатно, после commit второе соединение захватило тик 2.
Один файл выпущен в текущий контейнер `game_backend`, SHA-256 проверен.
После рестарта HTTP восстановился, планировщик взял тик 129638, failures=0.
Тик 129638 после выпуска завершился, взят 129639, failures=0. На двух
замерах было 0 соединений, ожидающих блокировку строки планировщика.
Для пересоздания контейнера
из образа правку нужно включить в следующий образ. Исходный файл сохранён
на сервере в `/home/deploy/dlw-scheduler-backup.uUTQhw/original.js`.
2026-11-10 IMAGE CANDIDATE. Образ `game-backend:scheduler-skip-locked-candidate-20261110`
(`sha256:ad2137bdf4825ddf82418a0f912587b85809772e29be79ad3c6e0dbba68a3df5`)
собран на базовом образе текущего контейнера. Синтаксис и SHA-256 модуля
сверены. Замена контейнера этим кандидатом не допускается до переноса
остальных боевых правок из слоя текущего контейнера и сверки полного набора.
2026-11-10 IMAGE CANDIDATE. `game-backend:runtime-parity-candidate-20261110`
(`sha256:38e0c934924c20feda11c32e76aeae2695c28fdd5922030fe017fb3d7db422b9`)
включает 18 изменённых боевых JS/JSON-файлов, включая планировщик.
Хеши совпали с активным контейнером до и после сборки; синтаксис JS и JSON
проверен. Временные копии и тестовые файлы из writable layer исключены.
Один мировой тик на отдельном клоне полного изолированного снимка 204:
114022 → 114023, 41,944 с, failures=0, рейс 000085 продвинулся 32 → 16.
Первая попытка на базе 206_capacity остановилась до тика из-за отсутствия
строки планировщика. Полный снимок 204 проверен без изменения оригинала.
Повторная сверка подтвердила 18 совпадающих хешей с работающим контейнером.
Сухая проверка Compose принимает замену только поля `image`; исходный Compose
совпадает с боем по значениям окружения, базовому образу, сети проекта, числу
подключений томов и политике перезапуска. Переключение ещё не выполнялось.

2026-11-12 LIVE M13. При запуске первичной переработки кадровый допуск
учитывает сектор комплекса и время назначения. Если подходящий гражданин
находится в другом секторе, доставленная партия ждёт местного работника.
[Решение и проверки](../../../symbiosis-backend/docs/kdn/library/decisions/solaris-primary-processing-local-workforce-2026-11-12.md).

2026-11-12 LIVE. Уже прибывший выпускник использует квитанцию своего
размещения при новой записи о нехватке по той же вакансии. Если гражданин
покинул сектор, новый дефицит может запустить новый физический рейс.

2026-11-12 LIVE, 17:36:12 UTC. При пополнении из физического лота промышленный планировщик
передаёт в очередь пилотов назначенный приоритет и выдавшую его службу.

2026-11-12 LIVE, 17:45:51 UTC. При обслуживании каравана бронь резервного пилота
доступна для готовой партии мехатронных комплектов сверх защищённого
остатка. Действуют штатные проверки исправности корпуса и энергии.

2026-11-12 LIVE, 17:45:51 UTC. Точная заявка каравана на один мехатронный комплект
повышает приоритет его физического снабжения перед обычным экспортом.
Действующий рейс завершает перевозку по ранее принятой заявке.

2026-11-12 LIVE, 18:06:17 UTC. При устойчивом дефиците транспортных корпусов и нехватке
денег на подтверждённом счёте действующая заявка на неодим использует
приоритет проекта расширения. Сохраняются рыночный спрос, физический
маршрут, защищённые остатки и расчёт по фактической сделке.

2026-11-12 LIVE, 18:15:36 UTC. Экспортный буфер центрального склада не выбирает
встречный рейс за тем же товаром, пока этому источнику уже идёт поставка
со склада. Проверка опирается на фактически зарезервированные или
выполняемые перевозки. Другие источники остаются доступны.

2026-11-12 LOCAL. При оплаченной закупке караваном станции 32 реестр
переводит выручку за новые маркированные экспортные лоты Соларису.
Перевод привязан к фактической погрузке и цене покупки. Квитанция
предотвращает повторный расчёт.

2026-11-12 LIVE, 17:19:07 UTC. Обеспеченный ремонт экспортного транспорта станции 32
получает приоритет при дефиците медицинских грузов и наличии партии сверх
защищённого запаса Солариса. Готовый к рейсу тендер может занять свободную
смену перед началом новой стадии криоархива.
[Условия допуска](../../../symbiosis-backend/docs/systems/imperial-population-growth.md).

2026-11-09 LIVE M13. Первичная переработка сектора 16 проверяет вместимость
по итоговому объёму после списания входной партии. Рецепт 50 → 40 может
освободить место на почти полном складе. 11 проверок, после выпуска API отвечает.
Тик 129498 подтвердил переход ожидавшей партии камня в `processing`.
LIVE: в пределах одного прохода первичной переработки проверенные
квитанции переиспользуются при догоняющих тиках. Доступность и положение
лотов по-прежнему проверяются при формировании партии.
2026-11-09 LIVE M12/M13. Если входной рейс металлургии ждёт места,
штатный транспорт может перевезти готовый камень в центральный резерв.
Цель центрального склада 80, минимум на складе производителя 160.
18 проверок добычи и первичной переработки. Первый боевой рейс ещё не подтверждён.
Тик 129500 подтвердил запрос рейса. Назначение ждёт свободного пилота.
Промышленное время на момент замера отставало от серверного на 17 ч 24 мин.
2026-11-09 LIVE. Рейс за камнем запрашивается после обработки логистики
на каждом промышленном тике. Новый запрос использует промышленное время,
поэтому может исполняться во время наверстывания. 18 тестов, API отвечает.
2026-11-09 LIVE M13/M17. Заправка, расследования флота и первичная
переработка переиспользуют подтверждённое состояние промышленности в
одной транзакции. Промежуточные несохранённые изменения не передаются.
38 проверок, включая один SQL-запрос на чтение реестра для трёх этапов.
API после выпуска отвечает, планировщик взял тик 129502.
2026-11-09 LIVE. Первичная переработка использует рабочую копию
промышленного тика. Подготовка заправки копирует только данные тендера
перед общей обработкой. 28 проверок прошли, замера на боевом сервере пока нет.
Три файла сверены с боевыми исходниками и выпущены. API после выпуска отвечает.
Тик 129503: промышленное время продвинулось на 96 минут. Два свободных
пилота из завершённой программы реабилитации снова непригодны к вылету.
2026-11-09 LIVE M35. При устойчивом дефиците клиника учитывает всех
сертифицированных пилотов, включая выпускников академии, в приоритете
равной медицинской срочности. Каноническая очередь и история лечения
сохраняются. 48 профильных тестов, API после выпуска отвечает.

2026-11-09 LIVE M12/M13. Приёмка сектора 16 сохраняет порядок
накладных внутри каждого вида сырья. Если партия одного вида
не помещается, может быть принята целая партия другого вида.
При пустой очереди проверяются метаданные склада без чтения журнала лотов.

2026-11-09 M05/M22. На сервере просмотр услуг таверны и Сот читает запас
без блокировки склада. Транзакция списания сохраняет блокировку для пайка
или воды. В локальном Unity поварской допуск перенесён во вкладку «Кухня».
[Сектор 12](../sectors/12-residential-zone.md).

2026-11-09 LIVE. Панель «Живая цивилизация» выбирает только поля,
нужные для сводки. Счётчик жителей рассчитывается в PostgreSQL.
В сводке мира видны номера завершённого и текущего тиков и число сбоев.

2026-11-09 Unity LOCAL M29. Автопилот капсулы проверяет путь по габаритам
коллизий, строит обход препятствий через промежуточные точки и пересчитывает
участок при появлении препятствия. Скорость, ручное управление и серверные
проверки движения используют прежний контур.

2026-11-09 LIVE M12/M17. Размер межскладской партии ограничен остатком
сверх резерва. При резервировании остаток проверяется повторно.
Производство для других экспортных заказов учитывает
обязательства по уже подтверждённым точным заказам.

2026-11-09 LOCAL M32. Совет Теней может повторить отклонённое
голосование о реинвестировании после паузы с отдельной квитанцией.
Занятые слоты и активная демобилизация проверяются до открытия голосования.
Перед голосованием Совет исключает из доступного W плату, которую курьер
уже начал грузить. После погрузки расчёт использует остаток склада.
Сводка Синклита показывает склад, погрузку для бартера, резерв и
доступный W из того же серверного расчёта.
2026-11-09 LOCAL M12/M32. При оплате W квитанция загрузки в трюме
должна совпадать с квитанцией загрузки, указанной в акте разгрузки.
Одна погрузка оплачивает один бартер. Индекс использованных погрузок
восстанавливается из квитанций расчёта при загрузке старого состояния.
Трюм очищается только при совпадении заказа и полного объёма оплаты W.
Резервный перевозчик фиксирует котировку до вылета, чтобы расчёт не
останавливался при изменении цены в пути.

2026-11-09 LOCAL M05/M06: активное место Battle Mahjong связывается с
припаркованной пешкой. Пауза потребностей опирается на серверное место
и отсутствие космического присутствия. Ручной и автоматический уход
проверяют то же место. При выходе часы потребностей возобновляются без
начисления за время в арене. [Сектор 14](../sectors/14-imperial-arena.md).

2026-11-09 LOCAL M05. На Имперской орбитальной арене вход доступен с любой
стороны. Окно ангара содержит Battle Mahjong, чат и диалог распорядителя.
Крестик завершает стыковку, сворачивание сохраняет её.
[Сектор 14](../sectors/14-imperial-arena.md).

2026-11-09 LOCAL M05/M06. SymbiGrid открывается во вкладке пристыкованной
таверны, работает в landscape и удерживает серверное место персонажа.
Потребности и автоуход приостановлены до выхода или истечения места.
[Сектор 12](../sectors/12-residential-zone.md).

2026-11-09 LOCAL M16: параллельные опросы Wasteland используют один запрос
к PostgreSQL и одну сериализацию снимка с серверным окном 80 мс.
Обновление боя и публичный формат снимка прежние.

2026-11-09 — M13/M17/M32: при атомарном выпуске партии вместимость проверяется
после списания входов из того же склада; истинное переполнение откатывает весь
ledger draft. LIVE204 воспроизведён на копии; LIVE206 724/724, native129453
и Fe8 после точного списания. Независимые LOCAL guards сохраняют товар/груз
при истинной заполненности. M12: проект сбыта излишков в7/36 защищает
обязательные резервы и требует физической выдачи; не включён.
LOCAL: proof витрины привязывает точные lot IDs к штатным load/unload
receipts и подтверждению приёмника. Недоставленные и повторно обещанные
лоты не выдаются. Сектора7/36 ещё не имеют нового торгового runtime.
2026-11-09 LOCAL M12/M32: логистика поддерживает склад без выдачи стартового
корпуса; для нового рейса проверяются поля commissioning и положение у
домашнего дока. Тестовый рейс в7 разгружает ровно одну партию. Правило
ещё не включено в активной конфигурации.
2026-11-11 LOCAL M12/M32: добавлена выдача излишка металлоруды у источника, в «Ковчеге Сплава»
сектора 16. Она использует окно стыковки и транзакцию покупки M12, а также физический
ledger склада, защищённый минимум и активные обязательства M32. Маршрут биржи 7 сохраняется.
Проверки включают конкурирующие котировки, повтор покупки, остаток склада и балансы SOL.
[Квитанции и статус](../../../symbiosis-backend/docs/kdn/library/decisions/physical-trade-chain-live-trace-2026-11-11.md).

2026-11-09 LOCAL M12: подготовка списания выданных излишков использует
точные доставленные лоты и идемпотентную квитанцию. 43/43 связанных тестов.
Коммит разрешён только вместе с оплатой и зачислением груза; API не подключён.
2026-11-09 LOCAL M12/M32: внутренний SQL settlement сектора7 связывает эти
записи с кошельком и SOL-казной. 44/44; проверка присутствия и котировки
в тесте заменены, route и боевые данные не затронуты.
2026-11-09 LOCAL M12: адаптер сектора7 проверяет уже настоящую SQL-котировку
и свежую позицию у биржи; закрытие котировки атомарно с выдачей и оплатой.
Публичный маршрут не включён.
2026-11-09 LOCAL M12/M32: очистка истории рейсов сохраняет доказательство
приёмки для физических остатков биржи. Продажа после очистки и повтор
оплаченной выдачи после исчерпания партии проверены в SQL.
2026-11-09 LOCAL M12/M32: имперский тик может заказать биржевой рейс после
промышленных заявок через штатное назначение пилота и резерва энергии.
Нужны явная политика источников и введённый в строй перевозчик сектора 7.
2026-11-09 LOCAL M12/M32: устойчивая заявка на перевозчик биржи проходит
штатную оплату и постройку. Новый корпус ожидает перегонки на верфи в 4.
Без квитанции прибытия он недоступен складу сектора 7.
2026-11-09 LOCAL M12/M32: перегонка корпуса резервирует пилота, энергию
и требуемый маршрутом эскорт. Прибытие открывает допуск к грузовым рейсам.
2026-11-09 LOCAL M12/M32: после подтверждённой потери биржевой перевозчик
заменяется следующим поколением через расследование, новую оплату,
строительство на верфи и перегонку в сектор 7.
2026-11-09 LOCAL M12: добавлены серверные маршруты каталога, котировки и
атомарной покупки. Unity-вкладка запрашивает котировку перед покупкой и
сохраняет идентификатор заказа для повторной проверки ответа. Серверный
флаг по умолчанию выключен.
2026-11-09 LOCAL M12/M32: отдельный флаг рейсов добавляет пустой
склад в секторе 7 при создании или обновлении мира. Корпус и запасы
поступают через штатные постройку, перегонку и доставку.
[Инцидент и границы](../../../symbiosis-backend/docs/kdn/library/decisions/metallurgy-capacity-and-faction-surplus-2026-11-09.md).

2026-10-25 LIVE204 — M13/M17/M35: one-source emergency clinic input scheduling,
finite Meridian fiber1/fragmented water2→canonical processor hygiene4→clinical
delivery. Exact reservations, weighted capacity and incoming/running job gates;
684/684 + full retained113995→114022 timed7200s pilot004 care98→100. Released
09:56:58Z with fresh actual114037/backup/exactimage/8flags/HTTP/restarts0. NEW
actual114040/failures0: fiber1 outbound, exact grid288→284/no blocker. No
live cure or Shadow203 deployment claim; Unity/APK unchanged.
[Implementation, impact and evidence](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-clinic-hygiene-input-relief-2026-10-25.md).

2026-10-25 LOCAL203 — M17/M31/M35 with M09/M13: sealed exact-operation power
intents/readiness, FIFO held lots, immutable v2 claim receipts and JSONB-stable
activation history anchor.72/72 local (including pure600s future-window planner)
and actual113933 copy-only parity; NOT deployed/activated. Atomic physical
generation commit, archive and all essential consumer adapters remain required.
Actual LIVE202113991: pilot004 admitted but awaiting hygiene
0.488<0.5; separate physical logistics candidate204 is under test, no free refill.
[Implementation, dependencies and next gates](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-operation-power-foundation-2026-10-25.md).

2026-10-25 LIVE202 — M13/M17/M35: viable fresh clinical supply + zero qualified
pool pilots → priority for one existing licensed resident's real clinical course.
Actual operations/eligible health rows bind both intake and queued dispatch;
active cases/severity/physical supplies/time unchanged. Trainee reinjury requires
new health revision.679/679 and FULL retained native113259 timed care→same pilot
17.184-water unload; exact-image/backup/flags/HTTP/running/restarts0 at08:39:05Z.
NEW actual113927/failures0: pilot004 waits for existing inpatient's external
team until1792918312; no preemption or new live recovery claim. Unity/APK unchanged.
Actual LIVE201113303: old1W loan returned, next v2 M/C30W in transit, failures0.
[Implementation, impact and limits](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-critical-medical-pilot-recovery-2026-10-25.md).

2026-10-25 actual LIVE201113265/failures0: exclusive carrier02 old1W loan
autonomously outbound_storage, real grid17→16/no blocker;3603 service unchanged.
No live paid unload/newv2/cell-care proof yet; bounded release remains active.
[Actual observation](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-clinical-legacy-recovery-2026-10-25.md).

2026-10-25 LIVE201 — M17/M31/M35 with M09/M13:198/200 clinical cell custody,
timed bus/care, priced v2 payload and exclusive payment/recharge now released
with explicit oldv1 due1W compatibility.615/615,42 SQL fault points, fresh full
native113247 legacy payment/return→next recharged M4/C3 departure PASS. Exact
image/8flags/backup/HTTP/syntax/running/restarts0 at01:37:47Z; first read113263
is PRE-release commit, no new live trip/fuel closure yet. Unity unchanged.
[Release, one-way readers and remaining dependencies](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-clinical-legacy-recovery-2026-10-25.md).

2026-10-25 LOCAL201 — M17/M31/M35 with M09/M13: explicit signed oldv1 medical
payment adapter preserves1W/quote/due hash, same physical loan/custody; parent
blocks competing3603. Extra-cell debit refreshes derived station totals in the
same call.615/615 plus42 SQL rollback/retry points; actual-copy legacy1W→real
cell recharge→M4/C3 full invoice30W arrival. Fresh full private201113241 has1W
onboard/failures0; final autonomous departure/release still pending. LIVE199
unchanged. No full energy/renewable economy gate claimed.
[Protocol, actual evidence and impact](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-clinical-legacy-recovery-2026-10-25.md).

2026-10-25 LOCAL200 — M17/M31/M35 (M09/M13 dependencies): provenance-bound
additional cell→600s→4energy for existing qualified caravan, no repair; exclusive
carrier02 invoice loan after owner/ration tasks, physical W pickup/cargo/unload/
return and row-incarnation identity. Early lot preflight/readiness/lifecycle
respect custody.607/607 + actual30W/15 SQL write rollback checks; retained
native113048 real30W repayment/second cell course. NOT live: actual oldv1 due1W
needs explicit201 adapter. No new resources/HP, full ammonia/grid or Unity claim.
Impact: lot holds/source lineage, owner precedence, native3603 mutual exclusion,
inventory conservation, flag0 drain, loss/replay, G+1 old-mission clearing.
[Contracts, implementation and limits](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-clinical-recovery-transport-2026-10-25.md).

2026-10-25 LIVE199 — M13/M17/M32/M35: industry incident no-op reads a locked
boolean projection instead of full JSON/clone; same industry→ship lock order,
unchanged destruction/replacement fallback including malformed data.551/551 exact
image and11 PG temporary-table parity/rollback cases PASS, actual113156/failures0.
No resource/receipt/Unity changes; not a client FPS or full-tick speedup proof.
[Release](../../../symbiosis-backend/docs/kdn/library/decisions/industrial-incident-sparse-probe-live-2026-10-25.md).

2026-10-25 LOCAL198 — M17/M31/M35: physical clinical v2 invoice, market prices,
full W settlement reader, existing guarded route, import/local custody and typed
clinic bus integration542/542 PASS. Native private113018/failures0 has real M4/C3
cargo in transit for30W; no completed cell treatment/payment/fuel recovery proof.
No198 live release; PowerHeart old receipts unchanged. W-courier service and
Meridian recharge/output allocation are separate unresolved dependencies.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-clinical-payload-integration-2026-10-25.md).

2026-10-25 LOCAL197 — M17/M31/M35: explicit clinical medicine+cell lot/import
custody and zero-opening clinic-only power bus, physical600s/cell→4energy,
12cell/48energy capacity, exact persisted depot/courier provenance.525/525 on
isolated exact196 image PASS. NOT wired/deployed; v2 W invoice/finite route/local
haul/typed clinical consumers and native bootstrap runway remain. Existing
PowerHeart/tender, clinic runtime, broker and live DB unchanged.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-clinical-cell-foundation-2026-10-25.md).

2026-10-25 LIVE195/196 — M17/M31/M35: exact essential receipt-bound qualified
pairs and union gates in recovery queue, strict core milestones unchanged. Real
paid9-unit food/water-only trip may clear Power Heart with zero fuel withdrawal;
positive floor4/energy/physical timing/custody unchanged.508/508, copiedactual19
and TEMP SQL two rollback/retry + full native112999/113000 failures0 PASS.
Released23:08:21Z; actual113034 same paid9-unit cargo outbound_food after exact
zero withdrawal2→2, no early delivery/HP. Useful pairs/production remain pending.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-qualified-civic-recovery-2026-10-25.md).

2026-10-25 LIVE194 — M17/M31/M35: LIVE193 stopped112996 on recovery credit claim
identity drift.194 sends updated credit state into nested procurement
planner and fills two installed custody-renewal exports;498/498 PASS plus3 extra
maintenance guards. Fresh copied-world RED/rollback/replay/two native ticks PASS;
released22:45:27Z with verified identity-only shortage correction. Actual112997/
1792881956/failures0: normal scheduler recovered, power4fuel/12stored/1staff,
medicine order2 unloading. Old contract/debt/lot preserved; no original full-plan
hash claim or exhausted-order replacement. Qualified civic pairs/inputs remain.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-rolling-authority-compatibility-2026-10-25.md).

2026-10-25 — M17/M31/M35 LIVE193: separate nutrition-only living assigned
cohort24/6, sick/unconscious may eat but labour still requires unchanged health/
profession gates. Forward current-period paid windows/no overlaps; physical
all-cohort reorder. Recovery-credit W metadata writer fixed after native192
tick16 reproduction (W168→167, cached248 versus247), no financial mutation.
487/487 + active191trip/privatePG/corrected112932 and isolated111948 PASS.
Released2026-10-24T22:14:30Z, actual112983 two physical unloads and6-person paid
coverage, no healing/production. Factory stock top-up/qualified pairs remain;
same private192 full-world history continues on193, not convergence PASS.
Later private continuation exited1 at1792882596: installed rolling-order renewal
caller/authority export mismatch. Retained checkpoint;194 compatibility repair
is next, live112987 has no failure yet. No whole-world stability claim.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-forward-workplace-nutrition-2026-10-25.md).

2026-10-25 — M17/M31/M35 LIVE191: two earned local ration providers (FoodWorks36,
nutrient collector3601), exact existing carrier02 physical loan AFTER owner raw
work, real W/market/fuel/energy/cargo/unload, one combined civic/health assessment.
Fresh native-offset windows end at period+7200; no backdated coverage/immunity,
new HP/NPC/hull or clinical recipient/receipt reinterpretation.472/472, actual18
negative gate, privatePG custody/owner priority/two atomic rollback/retries,
isolated111946 PASS. Released2026-10-24T21:32:04Z; first112917 pre-release state,
native0149/0173 treatment underway but not completed, actual new ration trip not
yet observed.191 readers required; flag0 drains only, no190 downgrade/DB restore.
Actual112923/failures0: medicine order1 paid/completed, autonomous order2 on
existing323604/escort1 with2medicine in16; new ration trip still waits for energy.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-earned-workplace-rations-2026-10-25.md).

2026-10-24 — M17/M31/M35 LIVE190: qualified partial civic collectors, sealed
source FIFO reserve→pickup→onboard→timed route→unload→return, source consumer
guards/native typed delivery lineage. All six canonical crew remain in global
needs; no extra upfront debit/depot-floor deadlock.451/451, actual17-row negative
gate + synthetic nativePG production/transport rollback + isolated111945 PASS.
Released20:56:44Z; first112862 is pre-release state, no actual new trip or delivery
claim. Persistent190 reader required; flag0 only forbids new starts. Actual
qualified staff/raw inputs/medicine and sustainable named nutrition remain open.
Actual112864/failures0 confirms all3 new partial-crew gates, positions/cargo0
unchanged, no trip or output; medicine2 in137/clinic0, not actual closure.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-physical-civic-collectors-2026-10-24.md).

2026-10-24 — M17/M31/M35 LIVE189: one primary job per civic factory with >=2
actual qualified fit assigned NPCs; exact integer recipes/native input+energy,
no staffing catch-up, health pause, once-only output.430/430 + actual17-row gate/
privatePG atomicity + isolated111944 PASS. Released20:28:21Z; actual112819 has
no qualified pairs/inputs/output/jobs, correct blocker; medical2 in106, clinic0.
Persisted child remains189-only compatible, flag0 forbids new starts. Physical
partial output collectors separate next task; no renewable/full-world claim.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-partial-civic-production-2026-10-24.md).

2026-10-24 — M17/M31/M35 verification188, runtime remains LIVE187: actual food8
unloaded32, existing323602/escort1 medicine2 voyage started after food1/water1/
energy2 debits.112793/failures0 in_transit, clinic0. Copied actual57-row domain
transport→W1 settlement→last-mile→two1800s courses→fuel1/energy5 PASS; not live
recovery/full-world convergence. Next: canonical qualified partial factory jobs
and timed partial collectors, no legacy same-call output→depot physical claim.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-medical-route-closure-verification-2026-10-24.md).

2026-10-24 — M17/M31/M35 LIVE187: exact repaired available export
hull + canonical unfit captain + existing pool/no relief pilot → existing Nira
physical route-food fallback after clinic/civic priority. Old grounded path intact;
missing roster/binding, real mission/lease or recovered pilot suppresses new branch.
Canonical clinical hold also permits independent Nira route after matching
person/fleet operation and duty mirrors; never releases held hull or patient.
413/413, two copied actual8food/840s/4energy + privatePG atomicity + isolated111943 PASS.
Released19:40:59Z, HTTP/syntax/running/restarts0; actual food dispatch/unload pending.
Actual112746 confirms native77/food8/solar4 and Nira outbound at16, original
captain/hull still medically held. Station food credit/medicine voyage pending.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/meridian-route-provision-pilot-continuity-2026-10-24.md).

2026-10-24 — M17/M31/M35 LIVE186 atop184/185: existing paid clinical transport
→ separate power/clinic workplace warehouses → named7200s ration coverage → sealed
global rational offsets → proportional uncovered-time deprivation damage. No HP
increase, profession bypass, free cargo or blanket immunity.344/344, actual13row
native route/private PG parity/rollback, full isolated111941 PASS. Future local
civic/input-logistics code excluded; old184 binary unsafe after first new plan.
Released19:13:05Z, HTTP/syntax/running/restarts0; actual new mission/unload pending.
Followup112701/failures0 confirms real order6/planned6W and carrier outbound;
warehouses/coverage still absent before load/unload, not instant supply.
Actual112729 proves both separate2/2/2 unloads and named7200s windows,6W paid,
4fuel physically moved. HP88 unchanged, no medicine or workforce recovery claim.
[Contracts/evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-critical-workplace-needs-2026-10-24.md).

2026-10-24 — M17/M31/M35 LIVE184 atop185: actual fit power staff + physical
fuel/time → FIFO stored energy → exact ready-service consumer request. Legacy
quotas/claims remain immutable; full staffing retains its old path.315/315,
copied actual12 rows/11 old receipts, private PG retry/rollback and isolated111940
PASS. Released18:19:12Z, HTTP/running/restarts0; actual activation awaits first
new committed step. Followup112614 confirms actual v2 activation at1792865959,
opening0/fuel21/staff1, next generation1792866559; no early energy. After v2 state
keep compatible reader, not185 rollback.
Actual112646 confirms cycle4163/1792866559:1 real fuel→5 stored energy, no fixed
allocations, failures0. Full civic supply/army/native Play remain open.
[Evidence/boundary](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-demand-power-ledger-2026-10-24.md).

2026-10-24 — M17/M25 LIVE185: Imperial clinic retains exact row lock and uses
a conservative no-reservation probe before its first full industry read. Actual
whole-advance/all258 copied table parity,21 TEMP edges,297/297 and isolated111939
PASS; released18:01:29Z, HTTP/running/restarts0. No domain/energy-ledger/schema change. Separate184 has
fresh human authorization at that point; later LIVE184 above supersedes that status.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/clinical-reconciliation-probe-2026-10-24.md).

2026-10-24 — M01/M17/M25 Unity LOCAL: dedicated Shadow fleet BuildShip now registers
its sprite+caption with the existing viewport scheduler; only Graphic.enabled is
culled, root/online state/interpolation remain active. Server visibility and unique
renderer ownership are unchanged; dynamic hulls use the same path. Original RED →
fixed wiring/scheduler/budget PASS; full C# compile0 errors/3 unrelated warnings.
No Play/FPS/APK proof. Backend183 unchanged.
[Evidence/limits](../../../symbiosis-backend/docs/kdn/library/decisions/unity-shadow-fleet-viewport-culling-2026-10-24.md).

2026-10-24 — M17/M31/M35 LIVE183: physical clinical
warehouse → per-clinician prepaid worker-time receipts/credits → timed treatment;
each free lane recomputes critical intake without early HP/fitness/energy. First
publication uses updated canonical roster; legacy courses/receipts unchanged.
287/287 + copied actual/PG + isolated111937 PASS. Full182 rollback unsafe once v2
ledger exists. Actual112484/failures0 preserves old courses, v2 receipts0;
continued civic deficit lowered critical NPCs to76HP. No Unity/full recovery claim.
[Contract/evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-clinical-worker-time-metering-2026-10-24.md).
Actual112519: operator0149 is now100HP/fit, powerstaff1; scheduler admitted three
v2 courses through1792864208, raw1/1/1 spent once, medicine0. Full food/fuel loop
still open. At that observation184 was unapproved; later fresh human approval
and LIVE184 above supersede that boundary.

2026-10-24 — M17/M31/M35 LIVE182: verified finite assignments + deficits → pinned
critical clinical triage → timed recovery → canonical power workforce → real fuel
generation. No active-course cancellation or free HP/resources. JSONB-semantic
comparison prevents same-clock six-row revision churn.278/278 + actual-copy operator
recovery/PG rollback + isolated111936 PASS. Actual112437:0149 next, old0174 course
still active; no completed operator/Unity/full-world readiness claim.
[Dependencies/evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-bootstrap-clinical-triage-2026-10-24.md).

2026-10-24 — M17/M31/M32/M35 LIVE181: existing finite merchant medicine stock +
actual market price → same paid clinical carrier → separate medicine cargo/unload
→ medical warehouse → timed care; old debt not forgiven. Legacy180 flights retain
their signed custody; new medicine mission forbids unsafe old180 image rollback.
272/272, copied actual25 HP recovery + PostgreSQL rollback and isolated111935 PASS.
Actual112390 read model exposes moving carrier01/cargo16 in36, not Unity Play proof;
medicine still0 pending next trip. [Release/limits](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-clinical-local-medicine-2026-10-24.md).
Actual112401: physical supply unload → same hull return → autonomous new6-medicine/
24 W mission. No simultaneous use, instant medicine or HP; treatment remains pending.

2026-10-24 — M17/M31/M32/M35 LIVE180: actual market quotes/finite W → existing
carrier01 owned round trip → clinic-only typed food/water/ammonia warehouse →
receipt-bound timed clinical admission, with legacy civic fallback only on shortage.
Power allocation and fuel floors remain finite; no new hull/NPC/medicine/HP grants.
267/267, actual11-row PostgreSQL proof and isolated111934 PASS. Actual112368:
8 W purchase flight started, medicalenergy2 spent; no actual unload/healing yet.
[Implementation, dependencies and limits](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-clinical-supplies-2026-10-24.md).

2026-10-24 — M17/M31/M32/M35 LIVE179: service-bound crew demand → existing Imperial
physical relief → paid crew provisions → finite guarded medicine voyage across28
sectors → import/clinic reserve12 → signed W invoice → metered recharge and physical
payment by3603. Old medicine debt is deferred, not erased.255/255, actual-state
PostgreSQL retry/rollback and conditional full route/payment; isolated111933 PASS.
Actual112308: real Nira/G1 water8 pickup mission/energy4 spent; medicine0 remains.
[Runtime/dependencies/evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-medical-physical-purchase-2026-10-24.md).

2026-10-24 — M17/M31/M32/M35 LOCAL: receipt-bound medical arrival → combined
clinic/import reserve12 → only excess repays bootstrap principal. Debt and full
W payment preserved; old receipt hashes unchanged.40/40 + exact LIVE178 parity/replay.
Not deployed; broker remainsOFF until physical route/payment gates are closed.
[Decision](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-medical-care-before-debt-2026-10-24.md).

2026-10-24 — M17/M31/M32/M35 LIVE178: actual station stock → exact service shortage
demand → existing fuel procurement; paid provenance still gates service. Power
allocation ledger → medical fallback courier debit → timed depot/hold/clinic custody.
174/174, actual-snapshot PostgreSQL parity/retry/rollback and isolated111931 PASS.
Actual112222: seven correct shortage demands, medicine0; upstream medical supply
and Unity-visible verification remain open. No mint, flags, free service or spawn.
[Implementation/evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-medical-logistics-restart-2026-10-24.md).

2026-10-24 — M31/M35 LIVE177: canonical population assignment → final locked
Power Heart staff projection after all world writers. Only five derived fields;
no HP, resources, energy, timers or flags change. Actual staff1/24 and degraded
generation confirmed, medicine supply still blocked.834/834 + PostgreSQL parity/
retry/rollback + isolated111930; Unity/whole-civilization readiness unproven.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-power-workforce-projection-2026-10-24.md).

2026-10-24 — M33/M17 LIVE176: finite Inquisition hulls → locked fleetReserveTraining
projection → unchanged academy demand/qualification workflow. Scheduler uses explicit
partial-state API; public full-state API retained. No NPC, hull, skill or timer grants.
780/780, actual-snapshot full-state/revision parity/rollback and post-start112128
failures0. Service cost reduced; no whole-world/FPS or populated-patrol claim.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/inquisition-personnel-projection-2026-10-24.md).

2026-10-24 — M17/M13 Unity LOCAL: authoritative miner snapshot → retained model
pose/visibility. Missing or invalid online state cannot fall back to local mining
animation. Backend175/physical economy unchanged; method/culling tests, linked15/15
and full runtime compilation PASS. No Play Mode/APK or FPS claim.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/unity-miner-snapshot-safety-2026-10-24.md).

2026-10-24 — M31/M35 LIVE175: physical staff recovery receipt →
canonical HP projection → population consciousness/fitness/staffing. Old receipt
repair cannot change HP or override newer damage, death, assignment or active care.
768/768 exact-image/private PostgreSQL parity/retry/rollback; live112052/failures0
confirms repaired consciousness with unchanged100/50HP. No Unity runtime changes.
[Evidence/status](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-health-projection-2026-10-24.md).

2026-10-24 — M12/M31 LIVE174: Shadow industrial procurement owns the physical
yard/grid/depot service transaction; last-mile DB movement must not complete its
job or overwrite its shortage. Existing one station-safe handoff remains available.
No resource/crew/health grant or Unity runtime changes.761/761 exact-image and
actual-snapshot/private PostgreSQL state parity except the corrected blocker passed.
[Evidence/status](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-mainline-service-ownership-2026-10-24.md).

2026-10-24 — M17/M35 LIVE173: physical clinical handback -> finite worker
availability -> paid maintenance completion -> exact grounded local-kit probe ->
field-tender dispatch -> generic fallback. Materials/professions/health/energy/time
remain mandatory. Five actual industry-tick regressions;747/747 exact-image gate,
actual held-roster snapshot/private PostgreSQL parity/retry/rollback PASS.
[Current release status](../../../symbiosis-backend/docs/kdn/library/decisions/maintenance-dispatch-arbitration-2026-10-24.md).
Actual LIVE171 depot service1601/1602 -> consumed generation8 kits/cells -> new
stone7/ore8 deliveries verified at111964. Not a full-world/Unity proof.
Local writer172 is not enabled: measured CPU/storage tradeoff remains unresolved.

2026-10-24 — M17 LIVE reader171: economic ledger → bounded receipt archive decoder
→ original idempotency evidence. Legacy flat/plain and encoded history can be read;
append stays plain and stages all changes before commit. No compressed writer,
resource grants, timer or Unity changes.742/742 exact-image and fresh26,048-receipt
full-state parity, TEMP PostgreSQL JSONB/append/retry/rollback passed. HTTP/running0;
post-start111923/failures0,256 plain/0 encoded buckets.171 is future encoded-writer rollback floor.
[Contract/status](../../../symbiosis-backend/docs/kdn/library/decisions/industrial-receipt-reader-compatibility-2026-10-24.md).

2026-10-24 — M17 LIVE170: exact existing G1 hull proof + home/no mission + dock or
maintenance status → distinct storage berth → authoritative Unity world x/y.
Developer prop transforms feed both transport and escort timed route endpoints.
No repair, cargo, crew or spawn authority added.719/719, actual-snapshot PostgreSQL
parity and live111835/8 distinct berths; Play Mode not verified.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/logistics-dock-projection-2026-10-24.md).

2026-10-24 — M35 LIVE169: industrial identity people → unchanged source hash/revision
→ personal health ledger; full economic JSON no longer crosses this read boundary.
No free heal/spawn or treatment/crew dependency changes.709/709 and real PostgreSQL
full-state/result parity. Unity/APK unchanged; full recovery still pending.
[Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/health-source-projection-cost-2026-10-24.md).

2026-10-24 — M35 LIVE168: clinical observation reads only clinicalCare + population
registry + workers + revision, persists dashboard/revision under same transaction.
Physical medical cargo/crew/bed/treatment dependencies unchanged.707/707 and complete
clinical-pass PostgreSQL table parity; Unity unchanged. Actual Ilara treating, not
yet recovered. [Evidence](../../../symbiosis-backend/docs/kdn/library/decisions/clinical-dashboard-projection-cost-2026-10-24.md).

2026-10-24 — M17/M35 LIVE167: finite Meridian medical/civic/route relief keeps
physical reservation → flight → load → delivery → return; only real cargo/energy
mutations rewrite industry. Transit/health hold preserves cargo and full detached
result.704/704 +12-step PostgreSQL parity, writes12→2; Unity unchanged.
[Evidence/limits](../../../symbiosis-backend/docs/kdn/library/decisions/clinic-haul-write-cost-2026-10-24.md).

2026-10-24 — M17/M33/M34 LIVE166: Solar Vector command state + possible loss
preflight avoids industry reads only when idle. Actual loss → existing Imperial
physical replacement pipeline retains locking, BOM, finite crew and route receipts.
700/700 and same-snapshot PostgreSQL verification; Unity unchanged.
[Contract and benchmark](../../../symbiosis-backend/docs/kdn/library/decisions/solar-vector-idle-read-cost-2026-10-24.md).

2026-10-24 — M11/M17 LIVE165: existing civic source store → transactional receipt
credit → industrial lot remains unchanged. Two bridge services now track successful
ledger mutation explicitly; deficit metadata alone cannot rewrite industry history.
688/688 + actual-snapshot parity + isolated PostgreSQL rollback/retry PASS.
Unity unchanged. [Performance scope/limits](../../../symbiosis-backend/docs/kdn/library/decisions/civic-bridge-write-cost-2026-10-24.md).

2026-10-24 — M17/M30 LIVE164: paid emergency mission → canonical nested
receipt identity → JSONB persistence → same physical load/travel/unload.
Legacy signatures verified without recharging/resealing.679/679 + actual-state
TEMP PostgreSQL rollback/retry PASS; actual111627/failures0, water30 delivered.
Unity unchanged. [Live status](../../../symbiosis-backend/docs/kdn/library/decisions/emergency-custody-jsonb-2026-10-24.md).

2026-10-24 — M11/M17/M30 LIVE163: local target + exact reserved/loaded inbound,
or accessible uncommitted ledger production, determines future supply. Other
destinations/protected output/unloaded cargo cannot cover it. Actual food relief
released six caravans into114; Unity unchanged. [Evidence/status](../../../symbiosis-backend/docs/kdn/library/decisions/pending-supply-custody-2026-10-24.md).

2026-10-24 — M11/M17 LIVE162: recipe input shortage → absolute target at
the consuming factory → local availability/reservations → physical upstream
procurement or timed production. Unrelated HUB stock cannot satisfy/subtract that
target. No Unity runtime changes. [Checks/live status](../../../symbiosis-backend/docs/kdn/library/decisions/recipe-input-locality-2026-10-24.md).

2026-10-24 — M11/M17/M30 LIVE161: emergency clinic floor + canonical refill target
→ protected surplus / bounded old emergency gap → multi-lot single-source haul
→ actual clinical stock buffer → opportunity for route food while consumption
continues. Same health/skills/energy/time, no Unity runtime change.
[Scope/checks/deployment](../../../symbiosis-backend/docs/kdn/library/decisions/clinic-refill-batching-2026-10-24.md).

2026-10-24 — M11/M17/M30 LIVE160: actual blocked crews minus spendable food/packaged
rations → shared provision whitelist → HUB food reserve32 → same finite Nira haul
→ exact item-bound lot retirement / atomic Station32 title. No client changes;
ordinary inbound and medical/civic priority retained. [Checks/live status](../../../symbiosis-backend/docs/kdn/library/decisions/meridian-route-food-relief-2026-10-24.md).

2026-10-24 — M11/M17/M30 LIVE159: actual arrived paid cells → exact caravan
lease → physical W courier fee → ordinary timed dock unload/free capacity → local
haul → timed discharge → return/release. Normal line/market share the same hull
ownership; generation/crew and station capacity remain authoritative. No Unity
runtime changes. [Checks/deployment status](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-rescue-caravan-lease-2026-10-24.md).

2026-10-24 — M11/M17/M30 LIVE158: known waiting caravans + physical Station32
deficit + grounded4199 → existing finite Nira shuttle → HUB3 source reservation
with reserve40 → timed pickup/return → exact dock-lot retirement and atomic
Meridian stock/title ingress. Clinic/civic priority, health/skills, finite energy,
capacity and wreck custody retained; no Unity/client changes.597/597 and snapshot/
PostgreSQL rollback verified. [Deployment status/limits](../../../symbiosis-backend/docs/kdn/library/decisions/meridian-route-provision-relief-2026-10-24.md).

2026-10-24 — M11/M16/M32 LIVE157 (569/569 PASS): existing canonical Aurion housing
job → production receipt → finite Meridian output freight → housing bay3.
No input fallback: normal kit/stone transport already started actual LIVE156
480s production. Mining-kit and Genome growth custody retained. Unity unchanged.
[Evidence/status](../../../symbiosis-backend/docs/kdn/library/decisions/civic-housing-output-relief-2026-10-24.md).

2026-10-24 — M11/M16/M32 LIVE fix156: canonical civic deficit/ordinary crew-hull
unavailability → finite input shipments → existing recipe/workforce/energy/time
→ proven output pickup → typed civic bay. Configurable recipe/source whitelist,
one-hour civic water reserve, inbound/replay/wreck/capacity guards.563/563 and7/7
expanded tests, actual snapshot4 hygiene cycle PASS; natural live hygiene pending.
Actual155 medicine24 delivered/0.108 consumed. Unity runtime unchanged.
[Implementation/status](../../../symbiosis-backend/docs/kdn/library/decisions/civic-manufacturing-relief-2026-10-24.md).

2026-10-24 — M11/M16/M32 LIVE fix155 (557/557 PASS): ordinary hull availability also
depends on canonical eligible pilot availability. Read-only crew-pool admission
feeds Meridian civic relief; missing roster does not fabricate shortage or NPCs.
Actual inbound and recovered pilots retain priority. Snapshot medicine24 unload
verified, natural live medicine24 dispatch confirmed, delivery pending; Unity runtime unchanged.
[Evidence/dependencies](../../../symbiosis-backend/docs/kdn/library/decisions/civic-pilot-shortage-relief-2026-10-24.md).

2026-10-24 — M11/M16/M32 LIVE fix154 (552/552 PASS): clinic coverage → existing Meridian
shuttle → finite HUB lots → grounded typed civic bay. Actual capacity24, timed local
maneuver, full-bay wait and ledger-only wreck; ordinary supply suppresses duplicate
relief. Natural food24 delivery→population0.54 consumption verified (bay23.46,
assessment40810); remaining civic shortages not closed.
[Implementation, checks and release status](../../../symbiosis-backend/docs/kdn/library/decisions/meridian-civic-relief-2026-10-24.md).

2026-10-24 — M16/M32 LIVE fix153 (537/537 PASS): external clinical support change
detection is bounded to its two owned workers. Same-input full result parity and
detached outputs; no change to timing, health, admission, route or supply mechanics.
Pure service1912→316ms is not a Unity FPS/world recovery claim.
[Evidence/status](../../../symbiosis-backend/docs/kdn/library/decisions/external-clinical-state-comparison-cost-2026-10-24.md).

2026-10-24 — M11/M17/M30 LIVE fix152 (533/533 PASS): Station32 finite caravan provisions depend on
spendable provenance, not aggregate stock. Exact water7 demand retains40 Imperial
reserve, known hulls and timed export; no claim release or mint.
[Evidence/status](../../../symbiosis-backend/docs/kdn/library/decisions/meridian-route-provisions-live-water-2026-10-24.md).

2026-10-24 — M17/M30/M32/M35 LIVE fix151: exact emergency W haul fee may defer only
the healthy courier's unstarted/unreserved service, with signed history and no free
energy/repair. Completed charge is historical; real subsequent staff recovery spends
its energy without a global rollback. Local56/56, exact-image528/528 PASS; live water/transport gap remains.
[Evidence/status](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-rescue-service-deferral-2026-10-24.md).

2026-10-24 — M11/M16 LIVE fix150: current civic shortages plus available
physical HUB lots prioritize repair of the corresponding grounded receiver.
Typed bay/route/capacity/alternate-hull guards apply; all normal tender and freight
costs/timers remain. New6/6, linked31/31, exact-image472/472 PASS.
[Evidence/deployment status](../../../symbiosis-backend/docs/kdn/library/decisions/civic-receiver-repair-priority-2026-10-24.md).

2026-10-24 — M16/M32 LIVE fix149 (466/466 PASS): queue-only lazy state reuse after active
clinical transitions preserves patient health/custody/cancellation and all game
timers. Isolated clinical pass4.36x faster, no Unity runtime/APK change.
[Evidence/status](../../../symbiosis-backend/docs/kdn/library/decisions/clinical-queue-read-cost-2026-10-24.md).

2026-10-24 — M16/M32 LIVE fix148 (462/462 PASS): inpatient care depends on canonical health of
its assigned team; injury preserves patient/bed/supplies and freezes unverified time.
Replacement requires physical clinic presence and finite review; physician recovery
uses ordinary treatment. [Evidence/status](../../../symbiosis-backend/docs/kdn/library/decisions/clinical-practitioner-handover-2026-10-24.md).

2026-10-24 — M16/M32 LIVE fix147 (450/450 PASS): new native clinical assignments require canonical
resident health readiness, not merely half HP. Finite external support remains;
active-procedure handover is still open. No Unity runtime/APK change.
[Scope and checks](../../../symbiosis-backend/docs/kdn/library/decisions/clinical-dispatch-health-2026-10-24.md).

2026-10-24 — M11/M16/M32 LIVE fix146 (443/443 PASS): grounded repair → missing recipe input →
same finite tender physical pickup/unload → ordinary timed kit production → on-site
repair. Medical return, energy, cargo custody and exact wreck remain dependencies.
Live145 Cu/bus production and two normal pilot-led pickups are already confirmed.
[Evidence and release status](../../../symbiosis-backend/docs/kdn/library/decisions/maintenance-bootstrap-freight-2026-10-24.md).

2026-10-24 — M11/M16 LIVE fix145 (434/434 PASS): recipe-local dependency planning preserves
full-input physical deliveries and ordinary partial replenishment, but no longer
strands local Cu processing behind unrelated partial HUB freight. Timed production,
finite stock/worker/energy and actual bus26→Aurion11 delivery remain mandatory.
[Evidence and actual release status](../../../symbiosis-backend/docs/kdn/library/decisions/recipe-local-dependency-priority-2026-10-24.md).

2026-10-24 — M11/M16/M32 LIVE fix144 (431/431 PASS): idle tender crew gains physical clinic return,
exact stationary hull/crew hold and finite ambulance/energy dependency. Recovery at
hospital is not remote workforce readiness; no phantom repair job or free kit.
[Checks and release status](../../../symbiosis-backend/docs/kdn/library/decisions/standby-tender-clinical-return-2026-10-24.md).

2026-10-24 — M11/M16/M32 LIVE fix142 (364/364 exact image PASS): several real HUB lots may
fill one medical shuttle trip. Persisted selections drive both reservation/loading;
split lineage, other holds and wreck custody remain exact. Active fix141 trip unchanged.
[Deployment evidence](../../../symbiosis-backend/docs/kdn/library/decisions/clinic-hub-medicine-physical-replenishment-2026-10-24.md).

2026-10-24 — M11/M16/M32 LIVE fix141 (361/361 exact image PASS): emergency medicine fallback
connects existing HUB3 stock to clinic4 through the finite Meridian shuttle32;
actual reservations/inbound shipments prevent duplicates, unload/wreck preserve custody.
No free stock, pilot, energy or healing. Unity runtime/APK unchanged.
[Actual release and remaining recovery](../../../symbiosis-backend/docs/kdn/library/decisions/clinic-hub-medicine-physical-replenishment-2026-10-24.md).

2026-10-24 — M11/M16/M32 LIVE fix140 (355/355 exact image PASS): raw critical medical/Shadow demand
separated from last-pilot reservation; grounded receiver cannot stall repair supply,
while real active multi-batch freight keeps priority. No free crew/hull/stock/energy.
[Arbitration and release evidence](../../../symbiosis-backend/docs/kdn/library/decisions/critical-pilot-receiver-recovery-2026-10-24.md).

2026-10-24 — M11/M16/M32 LIVE fix139 (321/321 exact image PASS): aggregate cohort health no longer
overwrites individual worker projections before production. Physical shortages,
personal ledger damage and treatment gates remain; no stock/health grant.
[Authority regression and actual deployment status](../../../symbiosis-backend/docs/kdn/library/decisions/population-personal-health-authority-2026-10-24.md).

2026-10-24 — M11/M16/M32 LIVE fix138 (312/312 exact image PASS): held tender → clinical transport → timed
treatment → same ambulance return → exact hull handoff. Energy receipts обязательны;
remote job не восстанавливается в госпитале. Lost target не подменяет hull/person.
6/6 new persisted/pose checks; final deployment status по ссылке:
[Maintenance clinical transfer](../../../symbiosis-backend/docs/kdn/library/decisions/maintenance-crew-clinical-recovery-2026-10-24.md).

2026-10-24 — M11/M16/M32 LIVE fix137 (306/306 exact image PASS): grounded receiver связывается с лечением
существующего qualified tender roster при равной тяжести; canonical health и job
binding блокируют ремонт больным/отсутствующим экипажем. Cargo/energy не возвращаются
и не создаются. Active crew evacuation/physical return остаётся открытым.
[Проверки и release status](../../../symbiosis-backend/docs/kdn/library/decisions/maintenance-crew-clinical-recovery-2026-10-24.md).

2026-10-24 LIVE evidence M11/M16/M32: real mandate29 доставил hygiene3.5 из12 в4;
pilots002/003 начали7200s treatment с5 receipts каждый. Source≈4/clinic2.5/consumed1.
Supply→treatment подтверждено; pilot recovery→ordinary freight ещё не подтверждено.

2026-10-24 — M11/M16/M32 LIVE fix136, image297/297 PASS: лечение принятого пациента не
сбрасывает чужой ambulance mission; Meridian clinical haul сохраняет полётные
координаты/сектор вместе и стоп-позу при medical hold. Existing mission сохраняет
lot/energy. Play Mode визуально не проверен; клиент/APK unchanged.
[Deployment status](../../../symbiosis-backend/docs/kdn/library/decisions/clinic-meridian-physical-supply-2026-10-24.md).

2026-10-24 — M11/M16/M32 Backend LIVE fix135 (292/292 PASS): клиническая помощь
использует существующий Meridian shuttle/Nira, mutual route graph до sector12,
finite grid precharge, owned lots и exact generation/health/profession guards.
Combat wreck не создаёт duplicate Nd; груз остаётся в industrial ledger.
Unity/APK unchanged; запуск рейса не означает завершённое лечение пилотов.
[Статус и coverage](../../../symbiosis-backend/docs/kdn/library/decisions/clinic-meridian-physical-supply-2026-10-24.md).

2026-10-24 — M11/M16/M32 Backend LIVE fix134: grounded receiver получает
постоянный repair supply demand независимо от action budget; kit производится и
доставляется обычным физическим циклом, tender не берёт terminal reserve добытчиков.
Совместный дефицит hull/pilot учитывается двумя заявками, medical priority сохранён.
Exact image175/175 PASS без skip, HTTP200/restart0/scheduler failures0.
Read-only live audit отдельно выявил clinical deadlock: pilots injured, hygiene0,
свободный ambulance4002; его supply-route recovery ещё требуется.
[Контракт и evidence](../../../symbiosis-backend/docs/kdn/library/decisions/grounded-logistics-recovery-2026-10-24.md).

2026-10-24 — M01/M17/M25 Backend LIVE fix133 + Unity LOCAL: presentation feed
больше не содержит вложенные серверные реестры/историю; текущий сектор36 entity
payload12353526→35936 bytes, exact118/118 PASS. Общий viewport budget учитывает
zoom/размеры/запас границ, лениво создаёт удалённые аватары/транспорт и сохраняет
серверную жизнь объектов. Station Graphics culling не выключает коллизии/логику.
Unity0 errors, профильные tests PASS; FPS/массовый load test ещё не измерены.
[Контракт и границы](world-presentation-performance-2026-10-24.md).

2026-10-24 — M01/M02/M17/M21 ЗАМОРОЖЕНО: по последнему решению пользователя
Кочевники Предела не включаются в live. `RIMWARD_NOMADS_ENABLED=false` отключает
seed/tick/combat; исходники и PNG сохраняются для будущего возвращения к задаче.
Приоритет — уже интегрированные цивилизации и их снабжение.

2026-10-24 — M01/M02/M17/M21 Backend/Unity LOCAL DRAFT: первый состав Кочевников
Предела ограничен одной мобильной базой-городом и одним оборонительным кораблём.
Внутренние районы не создаются как отдельные сущности. Сервер владеет маршрутом,
конечной энергией, HP и боезапасом; Unity только отображает две серверные сущности.
Основание G1 явно отделено от будущего физического производства G2.
[Контракт](rimward-nomads-2026-10-24.md); backend `rimward-nomads.js`,
`dynasty-world.js`; Unity `DLWRimwardNomadsRuntime.cs`, `DLWOnlineWorldRuntime.cs`.
Статус live и боевой проверки фиксируется в KDN Memory после проверки выпуска.

2026-10-24 — M12/M13/M30 Backend LOCAL: Imperial export учитывает физические
station32 lots вместо неподтверждённых числовых остатков. Заблокированные караваны
создают ограниченный запрос на доступные food/water, включая exact-scoped orders;
чужие зарезервированные партии не считаются припасами. Обычный запрос не получает
authority чрезвычайного мандата Теней. Профильный набор 93/93 PASS.

2026-10-16 — M09/M17/M25 Backend LIVE fix106: видимая тело-капсула ученика больше
не движется на скрытой бесплатной тяге. Backend резервирует конечную энергию на каждое
ребро outbound/return route до старта, списывает её только при arrival и отдаёт Unity
amount/reservation/receipt/consumed. Нехватка энергии оставляет NPC в исходном секторе.
Живой legacy рейс сам мигрировал: tick93842 reserve1, tick93843 arrival3→11,
grid288→287; spawn/teleport false. Local168/168, exact image106/106 PASS.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-workforce-transit-energy-live-2026-10-16.md).

2026-10-16 — M09/M17/M25 Backend LIVE fix88: глобальный
observer теперь показывает persisted имперские mobile entities с сектором, статусом,
стадией, грузом, энергией и condition. Heartbeat принимает authoritative
`state.locationId`, пока денормализованный row location догоняет смену route edge.
Сектор16 по-прежнему рисует miners1600–1602 единственным resource-belt renderer;
generic renderer их исключает, поэтому дублей/spawn нет. Linked135/135 и exact
image13/13 PASS. Production smoke видит miners1600–1602 и cargo1603 с exact live
state; HTTP200/restart0/scheduler93144→93146/failures0. Observer ничего не создаёт.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/live-imperial-mobile-visibility-2026-10-16.md).

2026-10-16 — M09/M10/M16/M17/M25/M30 Backend LIVE fix87:
`covenant_water_hauler` построен в одном мире от нулевых ordinary lots через
физическую добычу сектора16, custody/processing, exact Imperial export, добытый W,
охраняемую магистраль, десять last-mile выгрузок, grid recharge и три timed стадии
верфи. `exact_scoped` demand не раздувается до standing buffer; promised HUB lots
нельзя забрать на ремонт добытчиков; maintenance cargo не считается торговым лишь
из-за того, что прибыло к export dock. Full1/1, adjacent3/3, concurrent1/1,
linked92/92, exact image50/50+15/15+4/4 PASS. HTTP200/restart0,
scheduler93119→93122/failures0; miner1602 после physical service вернулся на маршрут.
Stock/W/NPC/transport/hull не добавлялись вручную.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/exact-export-custody-water-hauler-full-chain-2026-10-16.md).

2026-10-15 — M09/M10/M16/M17/M25/M30 Backend LIVE fix86: protected miner-repair
procurement exposes a durable exact waiting reason through the developer civilization
observer. Live hold1 has both physical input lots at Aurion and waits for two distinct
qualified material workers; the one ambulance treats those finite NPCs sequentially.
The observer does not change HP, professions, time, stock or production gates.
Local56/56; exact image49 pass/0 fail/7 optional PGlite skips; HTTP200/restart0/
scheduler failures0.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/sector16-procurement-workforce-observability-live-2026-10-15.md).

2026-10-15 — M09/M17 Backend LIVE fix85: Station32 records Free Meridian title after
an exact Imperial physical unload while preserving Solaris producer provenance.
Shadow fleet procurement accepts that lot only through physical W barter and bound
manifest/caravan/last-mile evidence. Protected Sector-16 repair output retries are
reservation-idempotent; no stock or transport is minted.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/station32-broker-title-retry-live-2026-10-15.md).

2026-10-15 — M09/M10/M16/M17/M25/M30 Backend LIVE fix80: критический ремонт
добытчиков получил durable exact procurement holds. Две партии заранее связывают
4 steel+2 copper с контрактом priority179, физическими mission/lot IDs, двумя timed
360s production jobs и выходными kits до доставки depot16. Конкурирующий экспорт
больше не забирает частичный BOM; loaded loss не возвращается бесплатно. Local106,
exact image105 PASS/0 FAIL/1 optional skip; live создал два collecting holds.
На tick92389 первый receiver-owned steel mission уже летел к exact source, медь была
зарезервирована тем же hold; failures0. На tick92410 steel lot1478 уже выгружен,
acknowledged и exact-reserved, а copper mission отправлен физически.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/sector16-miner-protected-procurement-live-2026-10-15.md).

2026-10-15 — M09/M10/M16/M17/M25/M30 Backend LIVE fix79: custody от добытчиков
сектора16 больше не заканчивается на сырьевом складе. Exact партии по50 перевозятся
транспортом принимающего комплекса, требуют processing40+, 5 energy и180s, затем
дают40 construction stone/metal concentrate/mineral concentrate с полной lineage.
Shadow recovery shortage теперь создаёт физический supply demand и не роняет общий
tick. Exact image `120 PASS/0 FAIL/4 optional skip`; HTTP200/restart0/failures0.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/sector16-primary-processing-live-2026-10-15.md).

2026-10-15 — M09/M10/M16/M17 Backend LIVE observation: miners1600–1602 после20
рейсов штатно достигли condition80 и запросили service. Priority179 procurement
доставил steel и отправил copper на Aurion; новый regression доказывает zero kits →
две timed партии → шесть физических доставок → три service3600 → возврат в маршрут.
Linked `35/35 PASS`; seed/mint/teleport отсутствуют.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/sector16-miner-natural-service-recovery-live-2026-10-15.md).

2026-10-15 — M09/M10/M16/M17/M25/M30 Backend LIVE fix78: miner1600–1602
дебетуют физические узлы, несут cargo и при unload создают durable custody. Новый
atomic bridge до legacy belt списывает world aggregate и создаёт один typed lot на
складе сектора16; дальше работают только receiver-owned transports. Capacity,
tamper, replay, restart и rollback не создают ресурс. Growth inventory защищён от
чужих заявок, consumed manifest закрывается. Zero-stock raw→все8 supplies→growth
start PASS; linked `110/110`. Production HTTP200/restart0/scheduler failures0;
исторический aggregate raw не переносится без доказанного provenance.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/sector16-miner-industrial-custody-bridge-live-2026-10-15.md).

2026-10-15 — M10/M16/M25/M30 Backend LIVE fix77: medical triage теперь связывает
новый blocker `growth_specialists_under_treatment` с exact persistent наставниками
genome growth. Между пациентами одинаковой тяжести сначала восстанавливаются NPC,
которые разблокируют выращивание клинической команды; более тяжёлый пациент всегда
остаётся первым. `56/56 PASS`; HTTP200/restart0/scheduler failures0.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-growth-mentor-clinical-triage-live-2026-10-15.md).

2026-10-15 — M10/M16/M25/M30 Backend VERIFIED LOCAL: полный cross-module proof
связывает genome growth Миры Эстель с реальной пропускной способностью госпиталя.
Одна скорая последовательно доставляет двух пациентов; затем два distinct healthy
dual-skill practitioner занимают две койки, используют отдельные physical supplies
и одновременно лечат. `56/56 PASS`; runtime уже поддерживал это, deploy не нужен.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-clinical-parallel-throughput-proof-2026-10-15.md).

2026-10-15 — M10/M16/M17/M25/M30 Backend LIVE fix76: Империя может
утвердить clinical growth и заранее собирать физический склад, пока наставники
лечатся. Один finite receiver выполняет один грузовой рейс; здоровье остаётся
execution gate, поэтому materials не списываются и dormant NPC не активируется до
возвращения персонала. `61/61 PASS`; HTTP200/restart0/scheduler failures0.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-clinical-growth-parallel-procurement-2026-10-15.md).

2026-10-15 — M10/M15/M16/M25/M30 Backend LIVE fix75: медицинская очередь
Империи теперь создаёт кадровую потребность в полноценной клинической команде, а не
free NPC. Dormant genome slot Миры Эстель требует мандат, жильё, физические припасы и
транспорт, энергию, койку, здорового наставника и пять timed stages; итоговые навыки
`medicine60+diagnostics50`. Backlog0 не запускает программу. Только verified healthy
resident с committed post даёт bounded `clinicalTeamCapacity=1`. Live backlog40,
teams0, required2, shortage2/actionable; наставники уже queued на физическое лечение,
поэтому mandate не обходит здоровье и поставки. Local57/57, exact image41 PASS +16
PGlite-only skipped, HTTP200/restart0, scheduler92007/failures0.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-clinical-team-genome-growth-2026-10-15.md).

2026-10-15 — M09/M10/M16/M17/M30/M31 Backend LIVE: физический сервис трёх
добытчиков сектора16 действительно начался и зарезервировал по3 энергоклетки и1
ремкомплект на корпус. Gross12/3 не является свободным запасом: после reservations
доступно3/0. Fix70 устранил межтиковую подмену `servicing` на `awaiting_service`;
корпуса теперь честно видны как `servicing_at_physical_depot` и не могут начать
добычу до истечения часового сервиса. Scheduler91779, failures0, HTTP200; локально
145/145 PASS, exact image143 PASS и2 optional PGlite skipped.
[LIVE-решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-miner-service-visibility-live-2026-10-15.md).

2026-10-15 — M09/M10/M17/M30/M31/M32/M33/M35 Backend LIVE: Совет Теней
авторизует аварийную физическую закупку ровно5 стандартных энергоклеток при
энергетико-кадровом тупике. Лот должен быть реально произведён, попасть на станцию32,
оплачен W-курьером и перевезён конечным охраняемым караваном; местный рейс отдельно
расходует1 W. Четыре клетки заряжают главный carrier с4 до20, пятая — платёжный
курьер с4 до8. Исправляющий live-образ fix69 восстановил мировой scheduler:
тики91750→91755, failures0, HTTP200. Мандат и заявка на5 открыты; текущий честный
blocker — `station_32_stock_shortage`, без выдачи ресурсов из воздуха. 174/174 PASS.
[LIVE-решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-emergency-energy-rescue-live-2026-10-15.md).

2026-10-15 — M09/M10/M16/M17/M30/M31/M32 Backend LIVE: опубликовано конечное
содержание физических добытчиков сектора16. Типизированное depot48 принимает только
energy cells/repair kits и держит demand12/3 с аварийным приоритетом180/179, который
выше обычного контракта даже после maximum aging; его existing receiver-owned hull с
foundation receipt выполняет реальный mutual-route mission. Persistent капитаны имеют
профессии piloting/ore-mining/mechanics, каждый completed haul расходует energy1 и
condition1. При energy≤3 или condition≤80 корпус ждёт 3600s service. Входы резервируются
в canonical ledger депо, а на completion3 cells дают24 energy и1 kit возвращает
condition100; destroyed освобождает reservation, повтор тика идемпотентен.86/86
linked PASS с PGlite atomic proof. Production fix66 поднял persisted контракты
с108/109 до180/179. После завершения предыдущего кислородного рейса finite пилот004
выбрал physical mission на12 energy cells из dispatch26 в depot16; добытчики1600–1602
ждут service при energy4/condition80. Доставка12 cells уже получила acknowledged
receipt; следующий physical рейс забирает1 repair kit из Central Processor. Полный
timed service ещё идёт в живом времени.
[LIVE-решение](../../../symbiosis-backend/docs/kdn/library/decisions/sector16-miner-sustainment-live-2026-10-15.md).

2026-10-15 — M09/M10/M30/M31/M32 Backend LIVE: устранена вторая параллельная
экономика сырья сектора16. Canonical industrial civilization больше не может
запустить старую abstract expedition и вызвать `ledger.creditExtraction` для
`stone`, `metal_ore` или `mineral_regolith`; demand остаётся с явным blocker
`physical_resource_miner_receipt_required` до поступления физической квитанции.
Legacy active expedition в outbound/mining завершается fail-closed без нового lot,
а уже находящийся на возврате груз не уничтожается. Exact image60/60 PASS,
production `game-backend:sector16-exclusive-physical-source-fix63-20261015`,
HTTP200, запрещённых active expeditions0. Последующий LOCAL слой finite
crew/energy/wear/depot/service описан выше и ещё не опубликован.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/sector16-exclusive-physical-source-live-2026-10-15.md).

2026-10-15 — M09/M10/M30/M31/M32 Backend LIVE / Unity LOCAL: автоматическая
добыча `stone`, `metal_ore` и `mineral_regolith` в секторе16 больше не начисляет
сырьё по таймеру. Три persistent корпуса1600–1602 проходят server-authoritative
маршрут `Ковчег Сплава → конкретный finite resource_node → extraction → возврат →
5s unload`; узел уменьшается в той же транзакции, а склад растёт только при
физической разгрузке. Каждый корабль хранит bounded ledger последних64 extraction/
delivery receipts; replay и rollback не удваивают груз. Первый live-рейс доставил
точно8 regolith,7 stone и8 ore, одновременно уменьшив соответствующие узлы на те же
величины. Exact backend image125/125 PASS +1 optional PGlite skip; локальная связанная
регрессия153/153, отдельный PGlite rollback6/6 PASS. Production
`game-backend:sector16-physical-miners-fix62-20261015`, HTTP200, ошибок scheduler
не найдено. Unity source принимает authoritative координаты, но новая APK ещё не
выпущена. Следующий обязательный слой — finite crew, energy, wear/service.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/sector16-physical-miners-live-2026-10-15.md).

2026-10-15 — M09/M16/M31/M32 Unity LOCAL: общий визуализатор живого транспорта
больше не ограничен вручную перечисленными14 сценами. Установка runtime и проверка
текущей локации используют единый `DynastyOrbitCatalog.TryResolveOnlineNode`, включая
составные ARGUS-входы, Муравейник и внешние сектора. Визуал по-прежнему создаётся
только для полученной через heartbeat server identity с `visible=true` и совпадающим
`locationId`; клиент не создаёт миссию, груз, корабль или состояние мира. Это закрывает
отсутствие уже существующих имперских transport projections в секторах, не входивших
в прежний whitelist. Новая APK и Play Mode ещё не проверены; следующий слой —
отдельный whitelist/registry теневых кораблей с их собственными semantics.

2026-10-15 — M10/M12/M17/M30/M31/M32 Backend LIVE: legacy-запасы Империи введены
в canonical industrial ledger через четыре атомарных title-transfer receipt без mint:
24 water, 24 oxygen, 12 energy cells и 24 plant fiber остаются в физических секторах
3/26. Medical inventory теперь запрещён как source для обычных civic/export/fleet
demands — доставленные лекарства нельзя увезти обратно. Все четыре имперских
transport pilot медицински непригодны, поэтому здоровая Нира Касс на существующем
челноке Свободного Меридиана получила bounded mutual-aid mandate. Live начат маршрут
`32→16→24П→11→3→4` за первой партией воды; остальные ресурсы следуют по очереди.
Hygiene не создаётся бесплатно: челнок сначала подаёт воду в processor11, canonical
recipe `2 water + 1 plant_fiber → 4 hygiene_supply` длится180с. Пациент пока не лечится
и HP не менялся до полного physically delivered BOM. Fix53 exact27/27 PASS,
restart0, HTTP200; Unity/APK не изменены.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-legacy-civic-clinic-multisupply-live-2026-10-15.md).

2026-10-12 — M17/M21/M31/M32 Backend LIVE: Синод Теней получил loss-epoch-safe
решение по дефициту охраны маршрута. Exact incident/outcome/wreck/generation связывается
с физическим route-capacity alert. Сначала фиксируется reuse существующего patrol или
Guardian; active same-slot rebuild/service/deployment/project/vote блокирует второй slot.
Только доказанный сохраняющийся дефицит открывает один bounded `shadow_stinger +1`
Council vote; W/BOM/профессии/нужды/energy/crew/build остаются физическими. Две разные
G1-потери не конфликтуют, replay не создаёт vote/W/hull. Focused18/18, linked128/128,
world regression143/143, exact-image18/18 PASS. Production
`game-backend:shadow-coverage-recovery-fix24-20261012`, restart0, HTTP200, scheduler
failures0. Live incident0 и `coverageRecoveryDecisions={}`: синтетический vote/W/hull
не создавались; прежний miner-003 physical BOM сохранён. Unity/APK не изменены.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-loss-epoch-coverage-recovery-2026-10-12.md).

2026-10-12 — M10/M17/M30/M31/M32 Backend LIVE: лечение штатного капитана больше
не обязано блокировать всю экспортную линию станции32. Империя выдаёт отдельную
receipt-backed temporary lease одному существующему квалифицированному резервисту
в порядке003→004. Base assignment Марена сохраняется для медицины; один корпус не
получает вторую lease; completed/cancelled закрывает population assignment и возвращает
exact прежний duty status. Mint/spawn/teleport=0, replay/tamper fail closed. Linked
47/47 local и exact-image PASS; production
`game-backend:imperial-export-relief-fix23-20261012`, restart0, HTTP200. Live lease
не создана: оба конечных кандидата свободны, но имеют0 HP/unconscious, поэтому16
pilot blockers сохранены без бесплатного лечения. Unity/APK не изменены.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-station32-export-relief-pilot-2026-10-12.md).

2026-10-12 — M17/M21/M31/M32 Backend LIVE: `coverage_lost_reassess` теперь не
остаётся журналом. World tick сначала отправляет существующий commissioned reserve hull
с конечным экипажем, provenance, энергией и mutual-route hops. Если резерва нет, создаётся
ровно один bounded fleet-slot demand соответствующего blueprint; дальше действуют обычные
казна/escrow, BOM, профессии, timed shipyard, commissioning и stationing. Energy/route
shortage не вызывает лишнюю стройку. Loss-epoch marker запрещает повторному recall той же
эпохи раздувать target; cap=3. Focused5/5, linked83/83, exact image7/7 PASS;
production `game-backend:imperial-route-security-growth-fix22-20261012`, restart0,
HTTP200, scheduler failures0. Live synthetic demand не создавался; Unity/APK не изменены.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-route-security-coverage-growth-2026-10-12.md).

2026-10-12 — M17/M21/M31/M32 Backend LIVE: terminal имперский reinforcement patrol
теперь порождает отдельное фракционное решение. `completed_no_contact` сохраняет
`maintain_escort_monitoring` без снижения threat/escort window; `recalled` сохраняет
`coverage_lost_reassess`; loss остаётся `awaiting_investigation` до exact wreck evidence.
Deterministic first-write receipt связывает patrol/command/hull/sector/source и запрещает
free spawn/teleport. Решения видны в developer-only Control Center projection, но клиент
не получает authority. Linked61/61, focused3/3, exact image5/5 PASS; production
`game-backend:imperial-route-security-decision-fix21-20261012`, restart0, HTTP200,
scheduler failures0. Live patrol/decision0/0 — искусственное событие не создавалось;
предыдущий medical triage receipt сохранён. Unity/APK не изменены.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-route-security-post-patrol-decision-2026-10-12.md).

2026-10-12 — M10/M17/M30/M31/M32 Backend LIVE: экстренная медицина Империи получила
одноразовую сортировку `critical-export-route-v1`. Уже активный инженер завершает все
оставшиеся курсы; затем четыре обычных курса по1800с получает физически admitted пилот
критического station32 export transport. Completed/active timestamps, число курсов,
энергия, лекарства и HP не подменяются; instant healing и skipped treatment запрещены.
Live immutable receipt подтверждает порядок, replay не создаёт второй receipt. Это снимает
кадровую задержку узла, от которого зависят Империя, закупка Чёрной Орбиты и 63 shortage
плана Теней, но не создаёт cargo/hull/NPC. Local63/63, exact image16/16; production
`game-backend:imperial-medical-triage-fix20-20261012`, restart0, HTTP200, scheduler failures0.
Unity/APK не изменены.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-export-pilot-medical-triage-2026-10-12.md).

2026-10-12 — M17/M21/M31/M32 Backend LIVE: Империя получила автономный ответ на
подтверждённую потерю маршрута. World tick принимает только investigation-bound
`authorityOutcomeReceiptId`, active escort window и новый loss epoch, после чего
вызывает существующий Control Center reinforcement contract. Выбирается один уже
построенный commissioned reserve hull с пригодным конечным экипажем, provenance,
энергией и mutual route; движение остаётся hop-wise. Replay не назначает второй
корабль, активное покрытие сектора блокирует дубликат, shortage становится blocker.
Новых hull/NPC/energy и teleport нет. Local новые3/3, linked40/40, exact image3/3;
production `game-backend:imperial-autonomous-reinforcement-fix19-20261012`, restart0,
HTTP200, scheduler tick75343/pending0/failures0. На deploy активной подтверждённой
угрозы не было, поэтому искусственный приказ не создавался; Unity/APK не изменены.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-autonomous-route-reinforcement-2026-10-12.md).

2026-10-12 — M09/M12/M17/M30/M31/M32/M34 Backend LIVE + Unity LOCAL: один конечный procurement
carrier Чёрной Орбиты замкнул captured loot → физическая barter-оплата → provenanced
station32 lot → маршрут `32→16→114→101→102` → exact union stash → rearm. Семь союзов
могут совместно финансировать заказ, но каждый exact loot lot списывается из своего
тайника; общего виртуального баланса и SOL mint нет. Цена товара использует базовую
sale quote рынка, руды/льда — procurement quote. При отсутствии station lot перевозчик
ждёт в32 с физическим грузом, не меняя склад. Legacy29 руды/20 льда приняты только
после exact match с шестью immutable unload events. Local47/47 и exact image20/20 PASS.
Production `game-backend:black-orbit-procurement-fix18-20261012`: restart0, HTTP200,
scheduler failures0; carrier `Сборщик Долгов` с капитаном Нерисом Вольтом сохранил
5 руды+8 льда, прибыл в32, имеет `visible=true` и ждёт provenanced repair kit.
Unity LOCAL распознаёт новый entity type как корабль Чёрной Орбиты; APK не изменён.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/black-orbit-physical-procurement-2026-10-12.md).

2026-10-12 — M17/M21/M31/M32/M34 Backend LIVE: Чёрная Орбита получила
bounded physical rearm одного конкретного рейдера. Тайник собственного союза принимает
только provenance-bound load/unload receipts, затем десятиминутный job расходует
до `2 standard_energy_cell + 3 basic_defensive_ammunition + 1 repair_kit` по
фактическому дефициту корпуса. Completion возвращает ровно один sortie budget и не
более10 condition; legacy live hull с полным боезапасом и condition1 получает только
repair job без повторного списания боезапаса; обычный hull с condition1
может пройти `1→11→raid→1`, а не бесплатно восстановиться до100. Receipt replay,
чужой союз/hull, Solar Vector и неподтверждённые числа cargo отклоняются. Следующая
граница — реальная контрабандная покупка и конечный транспорт рынка до сектора102;
Production `game-backend:black-orbit-rearm-fix15-20261012`: restart0, HTTP200,
scheduler failures0; Unity/APK не изменены.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/black-orbit-physical-rearm-2026-10-12.md).

2026-10-12 — M09/M31/M32 Backend LIVE: устранён legacy visibility gap живого
транспорта. `dynasty-world` теперь в read-only snapshot выводит `visible=true` для
физического mobile entity без старого поля `visible`, только если authoritative
status/routeStage доказывает загрузку, перелёт, разгрузку, патруль, добычу, спасение
или возврат. Явный false, standby и wreck не переопределяются. Сектор11 live уже
содержал реальные «Катализатор»3113 и «Дыхание»3111, но Unity отбрасывал missing bool
как false. Local 118/118, exact image2/2 PASS; production image
`game-backend:world-entity-visibility-fix4-20261012`, running/restart0, HTTP200,
scheduler failures0. Новых hull/NPC/cargo не создано.

2026-10-12 — M09/M10/M17/M30/M32 Backend LIVE+LOCAL: после полного медицинского
коллапса Союза Теней отдельная authoritative mission восстанавливает первого
receipt-bound медика Лазарета и первого хранителя Сердца Энергии. Admission
атомарно блокирует восемь world entities, физически переводит 6 W со стратегического
склада на станцию36, резервирует 8 food + 8 water, расходует 8 ammonia и установленную
энергию существующих carrier3602/courier3603. После load600s → transit3600s →
unload600s проходят восемь последовательных курсов по1800s и25 HP. Только medicine
может стать долгом; он записывается в канонические obligations Лазарета. Два точных
пациента защищены от повторного needs damage лишь в пределах оплаченного окна;
остальное население не получает исключения. Replay/tamper/смена назначения закрыты,
новый энергетик влияет на генерацию только со следующего world tick. Focused `28/28`,
Shadow `569/569`; прежние isolated simulation failures были исправлены передачей
канонического population registry в доказательный runner, без ослабления W reserve.
Exact image `12/12 PASS`. Первый кандидат откатан до изменения DB из-за отсутствующей
staged dependency; fix1 собран от точного live `dynasty-world`, runtime require PASS.
Production fix2 снимает кадровую проверку после полного completion, чтобы будущая
гибель или перевод NPC не заморозили scheduler; image `13/13 PASS`. Mission вошла
в `loading`: W `1800→1794`, station36 tungsten `79→85`,
food `99→91`, water `73→65`, fuel `72→64`, carrier energy `18→4`, courier `10→8`;
повторный tick не изменил остатки. В первый committed tick после 600 секунд mission
сама перешла `loading→travelling`, сохранив custody и course0. Fix3 выводит эту
persisted фазу в developer live-status `NEEDS/HEALTH` и `TRANSPORT`; exact image
observer+recovery `20/20 PASS`. Контейнер running, restart0, HTTP200.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-physical-staff-recovery-2026-10-12.md).

2026-10-07 — M09/M17/M30/M32/M35 Backend LIVE+LOCAL: live emergency medical
bootstrap выявил shared-writer конфликт tender3601. Первый курс Лазарета и расход
installed energy8 сохранились, но следующий `eternal-shadows-fleet` tick восстановил
service reserve8 и whitelist-проекцией потерял discharge receipt/immobile. Срочный
default-off patch уже LIVE: существующий emergency ledger сохраняется при flag0, но
новый bootstrap не стартует. Полный persistence invariant пока LOCAL/STAGED: exact
receipt-bound G1 tender energy0 заморожен fleet normalizer; pre-fleet и финальный
reconciliation работают в той же advisory-locked resource-world транзакции и могут
исправить только доказанный split state (ID/type/location36, valid receipt hash,
связанный первый phase1 treatment). Они не списывают энергию повторно и не создают
курс; foreign/tamper/replay/energy resurrection отклоняются. Focused `34/34`, весь
Shadow-набор `557/557`, staged contract `5/5 PASS`; deployment полного invariant,
enable и Unity/APK не выполнялись.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-emergency-medical-broker-bridge-2026-10-07.md).

2026-10-06 — M30/M31/M32/M33 Unity LOCAL: developer-only Imperial Control Center
получил landscape-вкладку «Цивилизация» и «Аудит». Первая читает только
`GET /dynasty/world/civilization/live-status` с developer bearer auth и не объединяет
его с локальным state: physical/production/transport/W-barter/needs-health/
incidents/population/reinvestment отображаются для Empire/Shadows/World только при
`success && authoritative`. Failure/disabled/offline очищает snapshot и показывает
явное unavailable state. Аудит отображает server status command receipt, priority,
queue и incidents. Mutations остаются строго endpoint-bounded: fleet blueprint ±1 и
physical reserve reinforcement. Последующий backend LIVE control plane добавил
developer bearer status/audit/commands: Unity «Управление» посылает только
`set_feature_flag`, `set_priority`, `set_target reserve_days` и `issue_order` с
idempotency key и после POST перечитывает immutable audit; disabled/error блокируют
controls. U `DLWImperialControlCenterRuntime.cs`,
`DLWCivilizationLiveObserverRuntime.cs`; B `live-civilization-observer.js`,
`imperial-industrial-civilization.js`; no deploy/APK.

2026-10-04 — M30/M31/M32/M33 Unity LOCAL: добавлен developer-only read-only
observer «Живая цивилизация». Runtime bootstrap без ручной правки сцен подключает
его к системной колонке landscape HUD только для подтверждённой developer-сессии,
а `GET /dynasty/world/civilization/live-status` читается с авторизацией
`ProfileService`. Вкладки PHYSICAL, PRODUCTION, TRANSPORT, W-BARTER,
NEEDS/HEALTH, INCIDENTS/BLOCKERS, POPULATION и REINVESTMENT показывают только
server-authoritative строки `label/value/status/progress` отдельно для Empire,
Shadows и World. Ошибка, пустой или неавторитетный ответ очищает снимок и показывает
`SERVER DATA UNAVAILABLE`; клиент не создаёт сущности и не подставляет числа.
Backend endpoint LIVE 2026-10-04: выборочно установлен read-only observer, live
контейнер прошёл syntax/smoke (`/` 200, endpoint без токена 401). Unity source
LOCAL и компилируется без ошибок; APK не менялся. Прямой запуск Editor остановился
на локальной проверке Unity Licensing Client, поэтому визуальный Play Mode ещё не
подтверждён.
[Unity observer](../../Assets/Scripts/Cosmic/DLWCivilizationLiveObserverRuntime.cs),
[контрактная проверка](../../Tools/Tests/Test-DLWCivilizationLiveObserver.cjs).

2026-09-26 — M05/M09/M10/M13/M30/M32 Backend LOCAL PH5-AB26DN: Power Heart
distribution gap теперь сохраняется authoritative rolling-order entity. Forecast
и grid receipts открывают один generation-bound cryo+water заказ; station32 stock
и active mainline freight вычитаются. Imperial export mission получает exact order
provenance, а заказ принимает только physical unload. Intent не создаёт inventory,
W, энергию или транспорт. Partial water shortage становится одной исполнимой
market-партией30. `19/19`, `69/69`, `172/172`, long restart `1/1 PASS`;
live/DB/Unity/APK unchanged.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-power-persistent-rolling-order-ph5ab26dn-2026-09-26.md).

2026-09-22 — M09/M10/M11/M17/M30/M32 Backend LOCAL PH5-AB26DE: Shadow
reinvestment miner проходит настоящий cargo/service цикл. Каждая W единица имеет
load/transit/unload; после9 рейсов finite hull покупает три service inputs за3 W,
тратит metered energy и workforce needs, ждёт timed service и физически возвращается.
G1 gross15/net12 и G2 physical6 сохраняют рост без free repair/backlog/teleport;
long `2/2`, linked `56/56 PASS`.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-expansion-miner-physical-service-proof-ph5ab26de-2026-09-22.md).

2026-09-22 — M09/M11/M17/M30/M32 Backend LOCAL PH5-AB26DD: finite recovery
carrier повторно используется между двумя rolling goods contracts. Exact civic
carrier расходует первый top-up, новый physical miner unload открывает repayment,
после station36 unload тот же hull выдаёт второй top-up. ID неизменен,
taskSequence3, custody `12→11→12`; integration `1/1`, linked `38/38`, long `2/2 PASS`.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-topup-repayment-carrier-reuse-ph5ab26dd-2026-09-22.md).

2026-09-22 — M09/M11/M17/M30/M32 Backend LOCAL PH5-AB26DC: W-арбитраж
recovery-credit отдаёт приоритет exact paid civic commitments. Repayment видит
только surplus сверх reserve10+commitments; finite carrier при потере surplus
ждёт у склада, а при наличии закрепляет W в loading hold до timed departure.
Это исключает двойной расход и rollback world tick; linked `37/37`, long `2/2 PASS`.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-recovery-repayment-priority-ph5ab26dc-2026-09-22.md).

2026-09-22 — M09/M11/M17/M30/M32 Backend LOCAL PH5-AB26DB: адресный
rolling W top-up больше не требует ручного вызова simulation runner. Постоянный
секундный world tick проверяет paid recovery commitment, exact hub request hash,
реальную блокировку назначенного carrier, подпись и резерв10; существующий
Meridian carrier физически переносит1 W. Порядок `mining → credit carrier → top-up
→ civic input` защищён тестом от перехвата. Два заказа создают две distinct
поездки, расход W отражается в custody `15→14`; `37/37` и long `2/2 PASS`.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-power-persistent-topup-scheduler-ph5ab26db-2026-09-22.md).

2026-09-21 — M09/M11/M17/M30/M31/M32 Backend LOCAL PH5-AB26CJ: active W mining
и idle trade/Council clocks теперь вызывают один civic continuation adapter.
Сохранённые фабрики расходуют physical input lots и fuel-backed energy, заводские
carriers тратят W, crewed collectors дают только receipt-backed depot inflow; hook
не может менять miner/vein state. Исчерпанный cryo создаёт exact shortage, новый
Imperial zero-lot upstream физически пополняет station32 и переводит спрос к W
settlement. `11/11` linked PASS. Повторная оплата/караван нового lot и полный
three-vault proof ещё открыты; live/DB/Unity/APK unchanged.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-clock-driven-civic-continuation-ph5ab26cj-2026-09-21.md).

2026-09-21 — M09/M11/M17/M30/M32 Backend LOCAL PH5-AB26CI: первый physical
siege fuel-vault module соединяет Imperial production lots, mined W, barter,
finite guard/caravan, paid ammonia service backhaul, persistent last-mile crew и
18 работников трёх стадий. Государственный procurement hold не даёт обычному рынку
купить unpaid остаток BOM; exact unload закрывает старый plan и снимает hold, новый
lot получает новый ID без повторной оплаты. Paid164/budget165 W; ammonia capacity
2520→3150, target4032, deficit882. `97/97` focused и `1/1` full-chain PASS;
bootstrap stores остаются finite fixtures, live/DB/Unity/APK unchanged.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-first-siege-vault-physical-chain-ph5ab26ci-2026-09-21.md).

2026-09-21 — M11/M17/M30/M32 Backend LOCAL PH5-AB26CH: четырнадцатидневный
осадный норматив теперь проверяет физическую вместимость независимо от текущего
остатка. Для720 жителей ammonia target4032 при capacity2520 блокирует обычный
автономный рост; три подтверждённых модуля по630 поднимают capacity до4410 без
создания топлива. Receipt-backed критический маршрут остаётся узким исключением:
Синклит может открыть голосование за конечный escort для BOM/жизнеобеспечения,
но корпус, экипаж, энергия и развёртывание остаются физическими. Последовательный
proof тратит exact BOM,2700 energy и54 разных работников за девять стадий. `28/28` PASS.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-siege-capacity-priority-ph5ab26ch-2026-09-21.md).

2026-09-21 — M09/M11/M17/M30/M32 Backend LOCAL PH5-AB26CG: один непрерывный
мир теперь соединяет Imperial zero-lot carbon/water/cryo, семь физических W-сделок,
finite escort/караван/last-mile, фабричные carriers и три гражданских производства.
Доставка в общий depot:160 еды,210 воды,30 топлива; остатки1158/1708/40,
все unmet0. Два G1 добытчика начинают закупки при50 W и затем работают только
по exact спросу:76 gross =10 stored+54 external+12 tender. Курьер после серии
платежей проходит600с metered recharge12 без бесплатного ремонта; аварийное
перераспределение recovery kit требует решения Синклита и открывает долг пополнения.
`30/30` профильных тестов PASS. Это заменяет пометки ниже о раздельном пищевом
доказательстве и неизбежном дедлайне; осада и бесконечная устойчивость ещё открыты.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-continuous-civic-loop-ph5ab26cg-2026-09-21.md),
[тест](../../../symbiosis-backend/test/shadow-two-miner-continuous-civic-loop.test.js).

2026-09-21 — исторический промежуточный срез M09/M11/M17/M30/M32 Backend LOCAL: отдельная физическая
пищевая цепочка проверена полностью. Два W-добытчика дают50 W, 7
через курьера оплачивают80 имперской углеродной породы с сохранением43;
finite эскорт, караван, last-mile и carrier пищевого цеха её доставляют.
24 persistent работника за7200с производят160 еды, продовольственный
корабль физически выгружает160 в депо; W/food conservation и unmet=0.
На момент этого теста это был отдельный мир; общий контур закрыт PH5-AB26CG выше.
[Тест](../../../symbiosis-backend/test/shadow-food-carbon-w-barter.test.js).

2026-09-21 — M09/M11/M17/M30/M32 Backend LOCAL: физический upstream
`carbonaceous_rock` для пищевого цеха открыт. Имперская экспедиция19
из нулевых lot, конечный транспорт и станция32 дают80 торговых единиц
при сохранении80 в имперском HUB. При elevated пищевом резерве
планировщик Теней отдаёт exact lot пищевому цеху раньше переработчика;
рыночная оплата составляет7 W после правки цены обычной породы:
старая цена требовала15 W/час на еду при добыче6,67 W/час,
новая требует2,625 W/час. На позднем checkpoint у Теней лишь10 W;
отдельная ранняя цепочка была доказана первой; общий прогон теперь закрыт PH5-AB26CG.
[Проверка](../../../symbiosis-backend/test/station32-upstream-closure-simulation.test.js),
[контракт](../../../symbiosis-backend/docs/systems/ant-nest-civic-sustainment.md).

2026-09-21 — M09/M11/M17/M30/M32 Backend LOCAL: один мир двух G1 добытчиков
теперь доведён до партий3–4 аммиака и второй физической доставки топлива.
Дополнительные
20 криольда из Imperial zero-lot upstream оплачены 12 W, прошли конечный
escort/караван/last-mile/hub/фабричный carrier. Две разные смены с 40
persistent NPC за 7200с израсходовали 60 возвращённой воды и20 криольда;
тот же топливный корабль доставил15 аммиака до unmet. После актуальной цены
и обязательного6000с пути этот узкий режим имеет75 mined W =17 stored +46
external +12 tender, unmet=0. Следующий
водный цикл в своё расписанное время потребляет ещё3 ранее привезённого
аммиака и выпускает240 воды; на `t=207113` водовоз физически доставляет
210 в депо. Баланс720 произведённой воды:120 фабрике,210 населению,
390 на цехе при защищённом резерве180. Это ещё не долгий замкнутый
цикл: без продолжения заказов на `t=214881` наступает топливный предел12;
общий пищевой/водный/топливный мир закрыт PH5-AB26CG, осада остаётся открытой.
[Тест](../../../symbiosis-backend/test/shadow-two-miner-continuous-third-fuel.test.js),
[системный контракт](../../../symbiosis-backend/docs/systems/ant-nest-civic-sustainment.md).

2026-09-21 — M17/M30/M32 Backend LOCAL: следующий planner tick после
резервирования одного криолота создаёт новый exact план на второй доказанный
lot, пока первый manifest ещё в пути. При единственном занятом конечном
эскорте следующая W-сделка остаётся `awaiting_guarded_route` без списания W,
stock или удвоения manifest. Это подтверждает очередь, но не заменяет
непрерывный сквозной тест доставки и третьей партии аммиака.
[Тест](../../../symbiosis-backend/test/eternal-shadows-industrial-w-barter-settlement.test.js).

2026-09-21 — M11/M17/M30/M32: важное уточнение к рубежу третьей партии.
Выявленный `unmetFuel=11` относится к ручному harness, который перестаёт
планировать после двух закупок; это не доказательство неизбежного дефицита
в world scheduler. В `dynasty-world.js` reserve policy → planner → W-procurement
работают каждый tick до caravan и производства. Теперь нужен непрерывный
same-world тест с этими проходами, exact третьим lot и конечной охраной;
пока он не пройден, долгосрочная устойчивость остаётся неподтверждённой.

2026-09-21 — M17/M30/M32 Backend LOCAL: W-barter после временного отказа
конечного эскорта продолжает тот же exact план, когда охрана физически
возвращается. Успешный replay больше не пытается зарезервировать груз вторично:
он проверяет сохранённый manifest и оставляет W, stock и freight неизменными.
Отсутствующий manifest даёт явный blocker, не ложный успех. Это улучшает
непрерывность закупок, но третья партия аммиака и долгий топливный цикл
по-прежнему не доказаны.
[Settlement](../../../symbiosis-backend/services/eternal-shadows-industrial-w-barter-settlement.js).

2026-09-21 — M11/M17/M30/M32 Backend LOCAL: проверка продолжения общего мира
двух добытчиков после физического возврата воды выявила следующий рубеж:
при серийном третьем заказе криосырья топливный резерв может иссякнуть до
завершения новой партии; попытка поставить третий manifest одновременно с
двумя действующими возвращает `planner_reservation_not_completed`. W и товар
при этом не списываются. Отказ W-settlement теперь отдаёт статус и blockers
exact planner-плана для безопасного выбора между ожиданием эскорта и его
физическим расширением. Долгий трёхпартийный цикл пока не доказан.
[Settlement](../../../symbiosis-backend/services/eternal-shadows-industrial-w-barter-settlement.js).

2026-09-21 — M11/M17/M30/M32 Backend LOCAL: при гражданской тревоге приоритет
по дням покрытия теперь проходит от mainline planner до фактического W-закупщика.
Старый менее срочный заказ фабрики не обгоняет новый критический только из-за
времени создания; некорректное покрытие не превращается в ложный нулевой запас.
Начатая оплата, физические W, караван, escort и manifest не меняются.
[Planner](../../../symbiosis-backend/services/eternal-shadows-mainline-demand-planner.js),
[закупщик](../../../symbiosis-backend/services/eternal-shadows-industrial-procurement.js).

2026-09-21 — M17/M30/M31/M32 Backend LOCAL: до возникновения фактических
`unmet` нужд гражданский дефицит теперь может открыть через Синод
голосование за следующего добытчика W при запасе минимум 4 W сверх
неприкосновенных 10. Подтверждённая нехватка эскорта имеет приоритет и
выбирает `shadow_stinger`; обычная тревога без этих восстановительных
оснований по-прежнему блокирует рост. Ни решение, ни голосование не
создают ресурсы или корабль: все BOM, работники, экипаж, энергия, сроки
и физическое развёртывание обязательны. Это ответ на нехватку мощности,
не доказательство, что двух или будущих двенадцати добытчиков хватит
для питания 720 жителей на долгой дистанции.
[Тест](../../../symbiosis-backend/test/eternal-shadows-strategic-control.test.js),
[правило](../../../symbiosis-backend/docs/systems/eternal-shadows-autonomous-reinvestment.md).

2026-09-21 — M17/M30/M31/M32 Backend LOCAL: доказан дефицит конечного
эскорта при попытке заранее купить третью партию криольда для встречного
гражданского цикла. Брокерская W-сделка откатывается без расхода W,
station lot или создания манифеста; теперь planner сохраняет только
exact replay-safe сигнал об отказе охраняемого маршрута. Синод при
достаточном W и без фактического unmet может открыть обычное шестичасовое
голосование за дополнительное T2 «Жало Тени» даже в режиме `elevated`.
Это не бесплатный корабль и не доказательство ввода в срок: полный BOM,
профессии, строительство и развёртывание остаются отдельными физическими
этапами. Alert исчезает при возвращении эскорта или утрате спроса.
[Тесты](../../../symbiosis-backend/test/eternal-shadows-industrial-w-barter-settlement.test.js),
[Синод](../../../symbiosis-backend/services/eternal-shadows-strategic-control.js).

2026-09-21 — M11/M17/M30/M31/M32 Backend LOCAL: в дополнительном
общем сценарии тех же двух G1 добытчиков встречный резерв больше не
обойдён. Две физические партии дают 30 аммиака; 12 перевозятся на
водный цех, после чего 15 доставляются топливным кораблём в депо.
Водный цех тратит 6 аммиака, делает 480 воды; 120 физически возвращаются
на вход аммиачной фабрики, 210 доставляет водовоз, 150 остаются на
локальном складе. 50 уникальных работников/членов экипажа, fuel-backed
энергия и 77 W учтены; 720 жителей без unmet на времени 188863.
Следующий шаг — реально израсходовать вернувшуюся воду в третьей партии,
замкнуть пищу и проверить долгую осаду; live/Unity/APK не менялись.
[Тест](../../../symbiosis-backend/test/shadow-two-miner-reciprocal-water-cycle.test.js),
[контракт](../../../symbiosis-backend/docs/systems/ant-nest-civic-sustainment.md).

2026-09-21 — M11/M17/M30/M32 Backend LOCAL: persisted гражданская
тревога Союза теперь обновляется в world tick до mainline planner,
так что падение запаса этого такта сразу определяет приоритет и
рецептурный размер import order. Позднейшие post-grid/post-growth
проверки остаются idempotent; сырьё и энергия не создаются.
[Тест](../../../symbiosis-backend/test/eternal-shadows-civic-reserve-policy.test.js).

2026-09-21 — M11/M17/M30/M31/M32 Backend LOCAL: один общий мир двух G1
добытчиков проходит два повторных цикла 30 water ice + 10 ammonia cryo ice
→ W-бартер → тот же караван/местные перевозчики → 20 persistent работников,
энергия и 7200с на партию → 15+15 аммиака → тот же экипажный корабль/депо
→ два рейса Power Heart tender. Исходные имперские lot=0; физически
произведённый станционный stock уменьшается на 60+20. Потребности 720
жителей продвигаются на каждом интервале; две квитанции гражданских
поступлений сохраняют исходный ledger. После исправления ожидания
фабричного перевозчика сырьё больше не отправляется задним числом:
на времени 192383 gross W79 = stored24 + external42 + tender13,
`unmet=0`; рейсы тендера забирают 24 и 4 топлива. Добыча после второй
партии ведётся теми же экипажами. Сценарий пока обходит резерв 12
аммиака для водного цеха: он доказывает повторную физическую поставку,
но не замкнутый цикл вода↔аммиак или устойчивую экономику; в депо
остаётся 24 аммиака, водовоз ещё не готов.
[Тест](../../../symbiosis-backend/test/shadow-two-miner-ammonia-continuity.test.js),
[контракт](../../../symbiosis-backend/docs/systems/ant-nest-civic-sustainment.md).

2026-09-21 — M11/M17/M30/M32 Backend LOCAL: тревога гражданского резерва
теперь влияет и на распределение доказанного stock станции32. При
`elevated`/`siege` mainline planner отдаёт дефицитное сырьё фабрикам
жизнеобеспечения прежде роста и флота; среди фабрик выбирает меньшее
покрытие готового ресурса. Срочный платёж ограничен одним циклом
рецепта (аммиак: 30 water ice + 10 cryo ice = 19 W по базовой цене),
а курьер с уже взятым W сохраняет прежний exact план. W-barter,
escort и manifest остаются
обязательными. Отдельная zero-ammonia симуляция исправлена: тендер
выходит лишь после физической доставки аммиака и не задним числом;
двухпартийный общий мир двух добытчиков и фабрики доказан позднейшим тестом выше.
[Planner](../../../symbiosis-backend/services/eternal-shadows-mainline-demand-planner.js),
[симуляция](../../../symbiosis-backend/tools/simulate-shadow-zero-ammonia-bootstrap.js).

2026-09-21 — M11/M17/M30 Backend LOCAL: после обнаруженного истощения
аммиака в общем W-торговом мире резервная политика Союза заранее
переходит в `elevated`, когда еда, вода или аммиак опускаются ниже
трёхдневного покрытия 720/фактического населения. Аммиачный порог
учитывает также топливо Power Heart; существующая фабрика получает
recovery shift, автономное расширение флота откладывается. Бытовое
потребление не блокируется, сырьё и энергия не создаются. 40/40
связанных локальных тестов PASS. Физический подвоз топлива в точный
106-W checkpoint остаётся недоказанным.
[Политика](../../../symbiosis-backend/services/eternal-shadows-civic-reserve-policy.js).

2026-09-21 — M11/M17/M30/M32 Backend LOCAL: во время торговли двух
G1 добытчиков мир продолжает тратить пищу, воду и аммиак. От точного
checkpoint 106 W первая физически оплаченная сервисная поставка
`repair_kit` достигает того же теневого стапеля; второй комплект
оплачен и зарезервирован, суммарно потрачено 10 W. На времени 309700
гражданский депо фиксирует `unmetFuel=2` до следующего каравана;
бесплатного пополнения нет. Нужен единый физический контур подвоза
аммиака, затем остальные сервисные позиции и обучение экипажа.
[Тест](../../../symbiosis-backend/test/shadow-two-miner-service-kit-join.test.js).

2026-09-21 — M17/M30/M32 Backend LOCAL: сохранённое состояние двух G1
добытчиков после 99 W теперь возобновляется без повторного создания
экипажа. К 3,49 игрового дня получено 106 net W: 126 gross из конечных
жил минус 20 W на топливный тендер; население и пять сервисных квитанций
не дублированы, склад расходников остался пуст. Это закрывает округлённую
W-цель до последующих покупок, но не оплату новых сервисных поставок и
не обучение/выпуск водовоза. Локальный тест PASS.
[Тест](../../../symbiosis-backend/test/shadow-water-hauler-full-bom-chain.test.js).

2026-09-21 — M17/M30/M32 Backend LOCAL: продолжатель двух существующих
G1 добытчиков теперь ведёт физическое обслуживание обоих кораблей с
затратой сервисных комплектов, нужд и энергии. За ограниченные двое
игровых суток они достигают 99 net W; пять конечных комплектов
ремонта/мехатроники/охлаждения и 100 единиц энергии на обслуживание
израсходованы. До общей W-цели водовоза с обучением не хватает минимум
4 W (7 при поштучном округлении), сервисный склад пуст. Это прогресс
добычи, не подтверждение выпуска корпуса. Локальный тест PASS.
Полный BOM водовоза повторно проходит, когда уже начатый сервис
добытчика завершён до занятия той же бригады платёжным курьером.
[Тест](../../../symbiosis-backend/test/shadow-water-hauler-full-bom-chain.test.js).

2026-09-21 — M09/M12/M30/M32 Backend LOCAL: добытый и физически
импортированный через Меридиан `tungsten_ore` доставлен точной экипажной
миссией на Гелиос, где штатный промышленный тик выполнил рецепт
`pilot.separate.W.v1`: 10 руды → 7 элементарного W. Для потребности
T2 ядерно-теплового двигателя система открыла второй broker order на ещё
10 руды; первая партия недостаточна, выпуска двигателя и вывоза на 32
этот тест не подтверждает. Повторный заказ пока ждёт новой физической
добычи и новой неодимовой партии, без бесплатной подстановки ресурсов.
[Тест](../../../symbiosis-backend/test/imperial-brokered-procurement-world-bridge.test.js).

2026-09-21 — M09/M12/M17/M30/M32 Backend LOCAL: единый zero-lot мир
довёл весь шестипозиционный BOM теневого водовоза от имперского сырья и
производства через станцию32, 74 net W двух существующих G1 добытчиков с
разными экипажами, атомарный W-бартер, конечную охрану, один караван и
экипажную последнюю милю до точных receipts проекта на верфи36. Начальные
сервисные комплекты/гражданские припасы — конечные fixture stocks,
их upstream в этом тесте не доказан. При полном BOM `advanceState`
закономерно блокируется на квалифицированном персонале и не создаёт корпус;
энергия сборки тоже не добавлялась. 1/1 локальный тест PASS; live/Play Mode
не проверены. [Тест](../../../symbiosis-backend/test/shadow-water-hauler-full-bom-chain.test.js).

2026-09-21 — M17/M30/M32 Backend LOCAL: для того же водовоза открыт набор
7 живых NPC, но учебный BOM физически требует 2 медицинских концентрата,
2 ремкомплекта и 4 стандартные энергоячейки; без доставки учебный процесс
не начинается и навыки не выдаются. Отдельная конечная 24-часовая
диагностика двух G1 добытчиков подтверждает 87 net W при совместной
потребности флота, обучения и резерва минимум 103 W (106 W с округлением
рыночных лотов). Не хватает минимум 16 W; корпус не создан. Быстрый
диагностический тест 1/1 PASS, полный сценарий с обучением не доказан.
[Тест](../../../symbiosis-backend/test/shadow-water-hauler-full-bom-chain.test.js).

2026-09-21 — M09/M12/M17/M30/M32 Backend LOCAL: подтверждён физический
встречный W-импорт до Гелиоса: 22 W добыты с экипажем, энергией и грузовыми
квитанциями; 12 W обменяны на конечный запас неодима, 10 W погружены
рыночным диспетчером на существующий караван 36→32, выгружены в док и
доставлены имперским транспортом с пилотом и резервом энергии на завод26.
Сохранён остаток 10 W у Теней и 2 W на станции36; баланс W замкнут.
11/11 связанных тестов PASS. Исходный неодим — конечный restored fixture;
импорт открыт реальным `brokered_import_required` от T2-рецепта после 250
zero-lot тиков. Найден и исправлен конфликт права доступа к импортному
доку: generic industrial transfer больше не может зарезервировать тот же W
раньше receiver-owned broker order на следующем тике. Полный
Nd-шаттл→W-импорт→T2-двигатель→экспорт остаётся недоказанным.
[Тест](../../../symbiosis-backend/test/imperial-brokered-procurement-world-bridge.test.js).

2026-09-21 — M09/M12/M30/M32 Backend LOCAL: полный шестипозиционный BOM
теневого водовоза одновременно изготовлен Империей из нулевых готовых lots
и физически выгружен на станции 32 за 1366 игровых тиков. При конкурирующих
заказах возникал временный дефицит промышленных перевозчиков; он не потребовал
mint или увеличения лимита в fixture. Тест 1/1 PASS. Этот прогон не включает
W-оплату, доставку всех BOM-партий к верфи и timed commissioning.
[Тест](../../../symbiosis-backend/test/station32-upstream-closure-simulation.test.js).

2026-09-21 — M09/M12/M17/M30/M32 Backend LOCAL: в трёх изолированных
сценариях для водовоза и топливного тендера проверены все сочетания новых
компонентов: помпы водовоза 2/2, рамы водовоза 2/2, рамы тендера 3/3. Каждое
из них прошло переход
сырьё→production/export32→добытый W→courier→barter→охраняемый караван→
экипажная последняя миля→fleet-project36. Тест 3/3 PASS, SOL не создан,
резерв W сохранён. Совместная поставка всех BOM-позиций одному проекту и
timed hull commissioning пока не доказаны.
[Тест](../../../symbiosis-backend/test/shadow-utility-fleet-commerce-chain.test.js).

2026-09-21 — M09/M12/M30/M32 Backend LOCAL: после четырёх промышленных
корпусов каталоговый путь открыт ещё для `shadow_stinger` и
`ossuary_caravan`: T1 ионная тяга, оружейные детали и T2 ядерно-тепловая
тяга получили рынок, защищённый экспорт и HUB demands. Ионный модуль и
детали доказаны от нулевого имперского склада через сырьё/производство/
физическую выгрузку32 за548 игровых тиков. T2 тяга требует встречного W;
изолированный Imperial-only прогон без W остановился на 1800 тиках, так
что её полный путь остаётся недоказанным. T4–T5 компоненты ещё вне рынка.
[Экспорт](../../../symbiosis-backend/docs/systems/imperial-hightech-export.md).

2026-09-21 — M09/M12/M30/M32 Backend LOCAL: два T2 компонента водовоза и
топливного тендера Теней (`cryogenic_pump_pack`, `pressure_vessel_frame`)
подключены к котировкам Меридиана и защищённому имперскому экспорту.
Автоплан теперь видит реальные station32 lots и рассчитывает W-платёж;
сырьё→производство→конечный экспортный рейс доказаны за 513 игровых тиков
без стартовых lots. 36/36 связанных тестов PASS. Ещё не доказан единый
сквозной W→freight→commissioning этих двух классов; live/Play Mode не
проверены. [Экспорт](../../../symbiosis-backend/docs/systems/imperial-hightech-export.md).

2026-09-21 — M09/M12/M17/M30/M32/M33 Backend LOCAL: canonical resource-world
tick теперь удерживает row lock своего scheduler claim от начала мировой
транзакции до общего commit. Тик дольше 30-секундного lease не может быть
перехвачен другим процессом посреди добычи, W-торговли, логистики, нужд и
инцидентов; каждый lease имеет уникальный UUID, expiry-recovery после crash
сохраняется. Scheduler/PGlite 6/6, совместно с Dynasty world 121/121 PASS.
Многопроцессный PostgreSQL/live/Unity
Play Mode не проверены. [Контракт](../../../symbiosis-backend/docs/systems/dynasty-resource-world-scheduler.md).

2026-09-20 — M09/M12 Backend LOCAL: bounded training scenario теперь зеркалит
общий station32 line→market→lot tick. Один реальный SOL buy списывает lot,
service/crew needs и обратные paid unload сверяются с физическим складом;
второй существующий G1 довозит воду в сектор36 без spawn. Исправлен также
production ledger edge для unload и новой buy в одном тике. Рыночная покупка
станции32 теперь ограничена provenanced available lots с учётом Shadow freight
holds. Training1/1, bridge/batch10/10, market+batch13/13 PASS. Предыдущий красный
`event-inventory-revision-mismatch` закрыт для учебного runner; составной
training→freighter с новым tick ещё не прогнан. `provenanceComplete=false`,
PostgreSQL/live/Unity Play Mode/APK не проверены.
[Память](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M11/M12/M17/M30 Backend LOCAL: bounded непрерывный
training→freighter теперь 1/1 PASS за229с. Последовательное имперское
производство сохраняет protected reserve мехатроники; 85 net W добываются
двумя существующими G1 добытчиками с конечной энергией/жилами, два
аммиачных обмена за14 W проходят двумя исходно учтёнными G1 караванами,
а W-курьер и Повозка получают оплаченные service kits, работников,
fuel-backed энергию и7200с. Тот же обученный экипаж вступает на
построенный корабль без бесплатного hull spawn. Proof всё ещё bounded:
нужно согласовать рыночные и караванные service lot debits станции32;
текущие bounded runner не вызывают production `consumeInternal` для
`service_started`/`departed`, поэтому двойной lot debit пока возможен.
`provenanceComplete=false`, PostgreSQL/live/Unity Play Mode не проверены.
[Память](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M11/M12/M30 Backend LOCAL simulation: вместо увеличения
предела северного G1 добытчика подключён существующий южный G1 в секторе
143 с отдельными шестью квалифицированными NPC. Из той же временной шкалы
power/depot/storage/tender он физически доставил ещё14 W по маршруту143→36;
76 добыто =68 на складе +8 потрачено на энергетику. Vein/cargo/crew,
food/water/fuel/energy и уникальные receipt проверены, 1/1 PASS. Но
joined training→freighter остаётся FAIL: из трёх требуемых kits один прибыл
на станцию32, два на hub составляют защищённый резерв и законно не
экспортируются. Нужна новая физическая партия сверх резерва; сопутствующий
`transportHullDemand: observing_shortage` пока не равен запрету экспорта.
Это следующий production/reserve gate, не подтверждение полного Play Mode.
[Память](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M12/M17/M30/M32 Backend LOCAL: кратковременная занятость
трёх конечных имперских пилотов больше не считается подтверждённым
логистическим кризисом и не останавливает весь экспорт. Capital recovery
требует существующий `sustained_shortage` либо активное расширение; авария
сети и реальные пороги сохранены. Базовый путь raw→station32→W-barter→
physical caravan/last-mile→timed Shadow freighter снова 1/1 PASS;
число рейсов зависит от доказанного размера партии, exact BOM и уникальность
receipt проверяются независимо. Продолжение того же G1 до ремонта ещё красное:
сервисный BOM поднимает спрос до68 W при текущем физически доказанном
net55 W на одной смене. Без дополнительной добычи/поставки W этот барьер
не снимать. Зависимости: `imperial-capital-priority-planner.js`,
`simulate-station32-upstream-closure.js`, `simulate-shadow-composed-freighter-growth.js`,
[память](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M13/M16/M17/M30 Backend LOCAL: конечный `Ткач Жил · 3611`
может физически довезти оплаченный и охраняемый manifest со станции36 на
стапель, когда целая Повозка3602 остановлена обязательным сервисом. Только
точный недостающий service item принимается в supportInventory; рейс расходует
energy2, аммиак/пищу/воду по1 и проходит pickup/unload event bridge. Сам
сервис требует оставшиеся inputs, workforce, grid energy и7200с. Existing
loss/rebuild путь Ткача сохранён, no mint. Lifecycle10/10 PASS, но full
joined training→freighter, PostgreSQL world и Unity Play Mode ещё не PASS.
Зависимости: `eternal-shadows-mainline-last-mile.js`,
`eternal-shadows-patrol-rebuild.js`, guarded freight/event bridge, civic depot,
fleet service, [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-mainline-last-mile.md).

2026-09-20 — M09/M12/M30 Backend LOCAL simulation projection: новые
Imperial export receipts и `fm32-lot` обновляют только устаревшую
промышленную часть caravan station32 snapshot; новые food/water учитываются
аддитивно по разгрузке, не восстанавливая прежние расходы. Projection3/3
PASS. Строгий joined training→freighter после повторного прогона FAIL:
mechatronic уже есть3, ремонт8, единственный недостающий service input —
ammonia3 на станции32. Для закрытия нужен physical paid exchange36→
station36, отдельный existing caravan backhaul36→32 и exact service debit;
same-time W checkpoint и Unity Play Mode по-прежнему не доказаны.
[Сценарий](../../../symbiosis-backend/tools/simulate-shadow-composed-freighter-growth.js),
[Память](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M12/M17/M30 Backend LOCAL correction: W в ammonia barter
оценивается по procurement12 SOL/W, а не sale20; 6 ammonia по sale13
требуют 7 W и ещё1 W logistics cost. Имперский zero-lot upstream в
freighter-срезе производит и экспортирует 2 mechatronic kit: один для
ship BOM и один для caravan service (точечный export proof1/1 PASS).
Full joined proof остаётся красным: lineBundle станции32 — устаревшая
проекция canonical warehouse и ещё не принимает новые export receipts,
а service consumption не привязано к тому же lot ledger в симуляторе.
Production DB использует одну station32 entity и consumeInternal в
caravan tick; не подменять тестовый разрыв прямым начислением.
[Локальная память](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M12/M17/M30 Backend LOCAL: действующая caravan service-заявка
теперь может запустить физический оплаченный W↔ammonia обмен между отдельными
складами Теней и Вольного Меридиана36. Существующий idle input carrier
предоплачивает логистику1 W выше резерва10, везёт W на strategic storage,
забирает ammonia из civic depot сверх резерва и выгружает его на station36;
второй конечный караван перевозит избыток36→32, оставляя местный резерв3.
Проверены exact demand binding, cargo-in-transit netting, общий лимит склада,
receipts, persisted tick и локальный backhaul. Базовый рыночный прайс не
равен динамической котировке. Не объявлять завершённым full joined
training→freighter или Play Mode: service parts и непрерывный W checkpoint
остаются открытыми. [Цикл](../../../symbiosis-backend/docs/systems/free-meridian-caravan-lifecycle.md),
[Обмен](../../../symbiosis-backend/services/eternal-shadows-meridian-ammonia-exchange.js),
[Проверка](../../../symbiosis-backend/test/eternal-shadows-meridian-ammonia-exchange.test.js).

2026-09-20 — M12/M30 Backend LOCAL: blocked caravan service теперь даёт
устойчивый exact `demandId`, required BOM и missing quantities в состоянии
корпуса. Повторный tick обновляет проверку, не создавая новую заявку или
груз. Imperial high-tech export уже довозит repair/mechatronic до station32;
ammonia из Shadow works143 приходит физическим tender только в их civic
depot36. Подписанного depot36→Free Meridian station36/32 unload пока нет,
поэтому запрос не считается исполненным. Линия14/14 PASS, сквозной
непрерывный сценарий остаётся FAIL. Live/Play Mode не проверены.
[Жизненный цикл](../../../symbiosis-backend/docs/systems/free-meridian-caravan-lifecycle.md),
[Код](../../../symbiosis-backend/services/free-meridian-caravan-line.js).

2026-09-20 — M09/M12/M17/M30 Backend LOCAL continuation audit:
training→freighter теперь передаёт тот же line bundle, bridge и last-mile
carrier; четвёртый учебный рейс не заменяется новым стартовым кораблём.
После переноса вскрылся реальный service blocker: у каравана на station36
energy6 и нет repair/mechatronic/ammonia; прежний общий PASS использовал
перезапуск линии. Runtime теперь не выпускает корабль со station32, если
его заряда не хватит и на обратный leg; склад не пополняется автоматически.
Точечная линия14/14 и training checkpoint1/1 PASS. Полный непрерывный
training→freighter сейчас FAIL до физического service BOM, W checkpoint
по-прежнему начинается заново. Это незакрытый gate, не готовность Play Mode.
[Линия](free-meridian-caravan-line-2026-09-13.md),
[Проверка](../../../symbiosis-backend/test/simulate-shadow-training-to-freighter.test.js).

2026-09-20 — M12 Backend LOCAL: станция32 Вольного Меридиана защищает
конечный запас120 food и120 water_ice для экипажей. При погрузке линия
сначала списывает нужды, а затем вывозит только количество выше резерва;
нулевой остаток по-прежнему блокирует следующий leg до физической поставки.
Это зависимость маршрута32↔36 и теневого W-бартера от реального снабжения,
без mint и без повторной инициализации склада. Точечный тест линии13/13,
freighter1/1 и сквозной training→freighter1/1 PASS. Межфазные W/line
checkpoints всё ещё отдельны. Live/DB/Play Mode
не проверены. [Линия](free-meridian-caravan-line-2026-09-13.md),
[Код](../../../symbiosis-backend/services/free-meridian-caravan-line.js),
[Проверка](../../../symbiosis-backend/test/free-meridian-caravan-line.test.js).

2026-09-20 — M09/M11/M12/M13/M17/M30 Backend LOCAL verification: пять
импортных партий BOM для `covenant_nutrient_freighter` теперь проходят
одним сохраняемым caravan 32→36 и одним last-mile carrier. Market freight
сохраняет отдельный custody; склад линии не пополняется повторно из
рыночного снимка. Food/water проверяются на каждом рейсе как остатки
двух станций + трюм + нужды экипажа. Пять точных разгрузок и пять разных
journey sequence, bounded freighter 1/1 PASS. Общий W checkpoint с
предыдущим обучением и Free Meridian line state всё ещё не перенесён;
оба конечных boundary fixture названы явно. При первом создании линии
восстановленные food/water суммируются с физическим импортом один раз;
дальше starting stock не добавляется. Live/DB/Play Mode не проверены.
[Проверка](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M11/M12/M13/M17/M19/M30 Backend LOCAL verification: четыре
поставки BOM для обучения семи теневых NPC теперь проходят одним сохраняемым
караваном Station32→36 и одним crewed last-mile carrier. Все четыре рейса
имеют разные journey sequence, точные unload receipts и оплату W; симулятор
больше не создаёт новый транспорт для каждого товара. Это усиление
доказательства bounded training, а не изменение live-world службы.
На каждом рейсе food/water проверены как сумма двух складов, трюма и
списанных нужд экипажа; снимок рынка больше не пополняет склад каравана.
Учебный и сервисный E2E — 2/2 PASS.
Клиент/DB/Play Mode не проверены; общий W/энергетический checkpoint пока
не переносится через обучение и последующую стройку корабля.
[Проверка](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M17 Unity LOCAL: серверные фазы `miner_service_dock` и
`miner_service_transit` теперь читаются как ожидание комплектов, обслуживание
или обратный полёт у промыслов 142/143 и центрального дока 36, а не как
обычный рейс. Клиент только показывает `ship.stage/status`, не создаёт
ресурсы. `Assembly-CSharp` 0 ошибок/2986 существующих предупреждений,
object-window и modal проверки PASS. Headless Unity не прошёл лицензионный
старт (`No valid Unity Editor license found`), фактический Play Mode и
локальный сервер/БД не проверены.

2026-09-20 — M09/M10/M11/M13/M17 Backend LOCAL: bounded цепочка ремонта
теневого добытчика теперь доведена до новой добычи. Из нулевых имперских
промышленных лотов физически произведены и экспортированы `repair_kit`,
`mechatronic_kit`, `thermal_coolant`; тот же G1 ждёт третьего сервиса на базе.
Три рейса конечного W-курьера списывают 13 W, один сохраняемый караван
32→36 и один crewed last-mile carrier передают три точных manifest в
support-склад. Сервис списывает все три комплекта, энергию, нужды и время;
добытчик возвращается и разгружает новый W. Караван теперь берёт в рейс
сбалансированные food/water, иначе обратная нога лишалась воды; last-mile
начинает погрузку не раньше `manifest.updatedAtUnix`. 119/119 смежных
тестов PASS. Граница: начальные гражданские/топливные запасы, G1 и люди
конечны, но их upstream здесь не доказан; PostgreSQL/Play Mode/live не
проверены.
[Проверка](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M10/M11/M13/M17 Backend LOCAL: добытчик G1 теперь может
оставить физический checkpoint при третьем обслуживании: net54 W, пустой
склад kits, `awaiting_inputs`, тот же корпус/экипаж/жила. Пока он ждёт,
`advanceWaitingForService` продвигает сетевую генерацию, гражданское
потребление и рейсы тендера по времени, проверяя сохранение W, энергии,
топлива, еды и воды; новые W не добываются. Курьер W может физически забрать
4 W в этот период: груз учитывается отдельно от склада до расчёта. 4/4
проверки checkpoint/custody. Полная поставка трёх kits и возврат к добыче
ещё собираются; PostgreSQL/Play Mode/live не проверены.
[Проверка](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M10/M13/M17/M30 Backend LOCAL: закупка сервисных комплектов
Теней больше не обязана брать целую экспортную партию: planner формирует
по одному `repair_kit`, `mechatronic_kit` и `thermal_coolant` с сохранением
точного physical Station32 lot. При базовых котировках это 4+6+3=13 W:
из проверенных 47 W остаётся 34, выше стратегического резерва 10.
Состояние спроса пересчитывается из реального склада стапеля при планировании,
резервировании freight и разгрузке; устаревшая заявка не может переполнить
склад. `demandType/demandId` проходят через bound manifest и unload receipt:
комплект обслуживания не попадает в стройку корпуса при совпадающем itemId.
При дефиците Station32 сервис получает одну единицу до стройки; встречный
строительный груз не покрывает сервисную заявку. Профильные
planner/yard/freight/barter/bridge/last-mile/procurement 79/79. Это ещё не
сквозной прогон добыча→экспорт→три физические поставки→сервис→новая добыча;
PostgreSQL/Play Mode/live не проверены.
[Проверка](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M10/M13/M17/M30 Backend LOCAL: W-проверка теперь может
продолжаться с полного same-time checkpoint без новой жилы, добытчика,
экипажа, fuel, тендера, гражданского склада или service kits. Граница 47→48
net W прошла через две новые погрузки/разгрузки, потому что 1 W потратил
физический топливный тендер; 47→55 без ремонта блокируется shortage, а
откат часов отклоняется. 12/12 профильных проверок. Продолжение через
транспорт/обучение и физическая закупка комплектов ещё не замкнуты;
PostgreSQL/Play Mode/live не проверены.
[Проверка](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M13/M17/M19/M30 Backend LOCAL: bounded сценарий обучения
резерва Теней теперь отдаёт continuation с семью обученными личностями,
population/reserve и квитанцией курса. Последующий Council freighter
использует ровно эти `npcId` через production reserve formation и строится
после физического BOM/энергии/нужд; прежний fixture навыков не применяется.
1/1 объединённый тест PASS. Imperial industry, Station32 stock/lot ledger и
freight claims теперь тоже переносятся; повторный экспорт учитывает уже
выкупленные лоты. Три специалиста остаются заняты сборкой охранного корпуса
до 242800 игрового времени, и тест ждёт их освобождения. W-добыча, её жила,
сетевое топливо/тендер и гражданский склад пока запускаются заново; medicine3
остаётся fixture. Это не доказательство полной непрерывности экономики.
[Проверка](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M13/M17/M30 Backend LOCAL: склад станции W теперь хранит
`cargoClaims` для фактических погрузок после списания конечной жилы. При
разгрузке сверяются loaded-claim, судно, количество, время, fuel-backed
квитанция энергосети и бортовая операция добытчика. Сданный claim становится
`unloaded`, потерянный при гибели — `lost`; поддельный и повторно предъявленный
груз не пополняет склад. Это инвариант production `advanceCargo` и SQL world
adapter, проверенный 37 профильными тестами и двумя composed E2E; реальная
PostgreSQL-транзакция, Play Mode и live ещё не проверены.
[Проверка](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M09/M13/M16/M17/M19/M30/M35 Backend LOCAL: учебные казармы
Теней теперь принимают импортный груз только при live `open` demand и в
пределах его остатка. Planner передаёт состояние казармы в freight
reservation; reclaimer fallback больше не перехватывает медицину, ремонтные
комплекты и энергоячейки резерва. Bounded E2E замыкает Imperial zero-lot
production → Station32 → 52 добытых W / 5 W тендеру → 30 W оплаты →
четыре физические разгрузки medicine2/repair2/cells4 → 7 жителей из
существующей когорты → 21600с обучения → квалифицированный резерв.
Зависимости: `services/free-meridian-eternal-shadows-mainline-freight.js`,
`services/eternal-shadows-mainline-demand-planner.js`, barracks, last-mile,
W courier, power/needs; проверять open/fulfilled/cancelled/over-demand,
lot/W/crew conservation. Гражданские и топливные boundary fixtures ещё не
доказывают полного seedless цикла; Unity/live/APK не менялись.
[Проверка](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M05/M09/M10/M13/M17/M30 Backend LOCAL: W-добыча fixed и dynamic
добытчиков списывает конечную жилу и fuel-backed энергию при погрузке,
сохраняет `tungstenCargo` на корабле минимум 480 секунд и кредитует склад36
лишь отдельной разгрузкой. Потерянный до разгрузки корпус не пополняет склад;
повтор не создаёт вторую поставку. Короткие и длинные симуляции используют
production `advanceCargo`; net55 из нулевого стартового W требует 62
добытых и 7 W для топливного тендера в текущем bounded прогоне.
Зависимости: `services/ant-nest-tungsten-extraction.js`,
`tools/simulate-station32-shadow-w-barter.js`, энергосеть, finite экипаж,
сервисные комплекты и транспортный маршрут 142→36. Проверять loss/replay,
энергию, время, cargo/vein/storage conservation и downstream W-бартер;
реальный DB/Play Mode/live/APK ещё не проверены.
[Проверка](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-20 — M01/M09/M11/M12/M30 Unity Editor LOCAL: opt-in
`Tools/Dynasty Legacy/Use Local World Backend in Play Mode` направляет только
`/dynasty/` запросы из Play Mode на `http://127.0.0.1:8080`; аккаунт,
магазин и обновления остаются на обычном сервере. По умолчанию выключено,
публикуемый клиент и APK не меняют адрес. Локальный backend и БД должны быть
запущены отдельно; отсутствие ответа не запускает fallback на публичный мир.
Зависимость: `Assets/Scripts/Networking/BackendEndpoints.cs`,
`Assets/Editor/DLWDynastyLocalBackendMenu.cs`; проверить Unity compile,
локальный health/status запрос и фактический Play Mode до заявления о
визуальном подтверждении экономики. Сейчас Play Mode не проверен.

2026-09-20 — M09/M11/M12/M13/M17/M30 Backend LOCAL: four concurrent Imperial
freighter BOM exports (steel/T0 drive/mechatronics/cells) now complete from zero
industrial lots via extraction, timed production, receiver transports and physical
station32 unload while preserving HUB reserve. The early chemical core uses mined
`metal_ore` instead of unreachable phantom `metal_scrap`. A pre-load stale mission
whose source lot left the facility cancels after backoff and releases pilot, escort
and energy; loaded cargo is never cancelled by this rule. Shadow demand planning
spends each in-flight mainline/local-courier quantity once across all demands at a
destination. Проверять four-export 4/4, logistics30/30, planner30/30 и composed
W/mainline/last-mile. Bounded composed test 1/1 проводит четыре imported BOM
пятью физическими рейсами и восемь local life-support через packery до timed
freighter commissioning; restored W/medicine/civic stock/qualified crew fixtures
явно указаны и не доказывают zero-seed. Unity/production/APK не менялись.
[Проверка](../../../symbiosis-backend/docs/memory/shadow-balanced-growth-and-delivery-claims-local-2026-09-20.md).

2026-09-17 — M09/M10/M11/M12/M13/M17/M30 Backend LOCAL PH5-AB26CF: packery36
физически принимает food/water/ammonia и imported medicine;3 persistent профессии,
energy2 и1800s создают signed life-support lot. Input/output couriers расходуют W и
grid allocation; fleet yard кредитуется только exact unload. Mainline вычитает loaded
local cargo, но steel/engine/mechatronics/cells остаются внешними. Проверять civic/W
reserve, WIP, time, lot provenance, courier loss и no mint/teleport.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-local-life-support-packery-ph5ab26cf-2026-09-17.md).

2026-09-17 — M09/M10/M13/M17/M30/M31 Backend LOCAL PH5-AB26CE: signed ammonia
output проходит physical143→36→142, signed water —142→36→143. Factory carrier
расходует1 W выше reserve10 и fuel-backed logistics allocation, пишет exact
production/load/unload receipts и кредитует finite input store только после прибытия.
Fixed depot collectors сохраняют reciprocal reserve; mainline planner учитывает local
output/cargo и supersede-ит только неоплаченный redundant import. Late input запускает
следующее7200s окно без retroactive batches. Проверять W/energy/lot conservation,
route stages, source receipt и отсутствие mint/teleport.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-reciprocal-civic-logistics-ph5ab26ce-2026-09-17.md).

2026-09-17 — M09/M11/M12/M13/M17/M30/M32 Backend LOCAL PH5-AB26CD: один finite
black-start cartridge7 замыкает восстановление без refill. Imperial raw extraction
поставляет water/ammonia ice; physical W mining32, barter19/reserve10, manifests,
caravan32→36, civic hub и sector143 factory дают production15; tender возвращает5
renewable fuel. Одно recovery-окно использует floor10, после чего снова обязателен24.
Проверять spent cartridge, exact lots/receipts,12 miner crew,20 factory staff,
W conservation и запрет redirect/mint/teleport. `137/137` PASS.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-zero-ammonia-bootstrap-ph5ab26cd-2026-09-17.md).

2026-09-17 — M09/M11/M12/M13/M17/M30/M32 Backend LOCAL verification PH5-AB26CC:
zero repair kits/zero W проходят Imperial raw extraction/recipes/export → station32
provenance lot → staffed fuel-backed W mining18 → courier payment8/reserve10 → finite
Shadow escort → existing caravan32→36 → crewed last-mile with ammonia/food/water →
exact shipyard demand receipt2. Это единое доказательство существующих зависимостей,
не новый parallel transport. Initial ammonia3 — явная scenario boundary.66/66 PASS;
no live/DB/Unity/APK.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/station32-shadow-physical-w-barter-proof-ph5ab26cc-2026-09-17.md).

2026-09-17 — M11/M12/M30 Backend LOCAL PH5-AB26CB: shortage станции32 публикует
authoritative per-item demand с exact Imperial HUB address. Девять high-tech позиций
проходят существующие extraction/recipe/profession/energy/logistics gates; civic reserve
bays не удовлетворяют экспорт и защищены до стратегической нормы. Zero-lot regression
замыкает raw→production→physical station unload без mint/teleport. Зависимости:
M11 промышленность, M12 физическая торговля, M30 фракционная взаимозависимость.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-station32-upstream-closure-ph5ab26cb-2026-09-17.md).

2026-09-17 — M12/M32 Backend LOCAL PH5-AB26BZ: у Вольного Меридиана нет
скрытого crew reserve — все64 исходных NPC заняты. Если exact roster уже оплаченного
completed hull окончательно погиб, генархив станции32 запускает до четырёх параллельных
jobs. Каждый списывает provenanced food/water/medicine/life-support/cells/mechatronics,
проходит10 суток growth→stabilization→education→role training и требует здоровых
foundation specialists плюс физически docked role mentor. Новые identities связаны с
death events и exact hull; caravan/escort lifecycle комиссят этот корпус без revival
капсулы или free energy/ammo. Imperial export targets покрывают один четырёхместный
cohort. Зависимости: M12 transport/market/crew, M28 character HP/death, M32 lot
ledger/shipyard/export. Проверять living-source/no-stock, four-cradle capacity,
professions, forged evidence, restart/replay и обе комиссии. Live/Unity runtime/APK не
изменены. [Система](../../../symbiosis-backend/docs/systems/free-meridian-crew-recovery.md) ·
[решение](../../../symbiosis-backend/docs/kdn/library/decisions/free-meridian-physical-crew-recovery-ph5ab26bz-2026-09-17.md).

2026-09-17 — M01/M12/M16/M17/M30/M32/M33/M35 Backend LOCAL PH5-AB26BY:
station32 completion creates a separate persistent completed-hull asset bound to exact
job/receipts/generation/roster. It occupies the only bay until exact commissioning.
Post-completion capsule loss or medical hold preserves the paid hull without G+1,
refund or second BOM debit; same-roster recovery commissions it once. Forged asset ID
collision fails before writes.29/29 focused,160/160 Meridian,308/308 linked,
simulation1/1 PASS; no live/Unity/APK.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/free-meridian-station32-completed-hulls-ph5ab26by-2026-09-17.md).

2026-09-17 — M01/M09/M12/M13/M16/M17/M30/M32/M33/M35 Backend LOCAL PH5-AB26BX:
failed station32 construction keeps old BOM consumed and physically blocks the one bay.
Another exact existing mechanic spends a five-item cleanup kit and3600s; worker loss
needs a different host and fresh kit. Exact cleanup creates a fresh request/full-BOM
debit, owner mutation cannot replace the original paid BOM, and lost capsule remains a
personnel blocker without spawn.14/14 dedicated,45/45 adjacent,308/308 linked PASS;
no live/Unity/APK.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/free-meridian-station32-shipyard-recovery-ph5ab26bx-2026-09-17.md).

2026-09-17 — M01/M09/M12/M13/M16/M17/M30/M32/M33/M35 Backend LOCAL PH5-AB26BW:
one persisted station32 construction bay serializes Free Meridian caravan+escort G+1.
Exact recovered capsule creates a request; existing docked caravan mechanic is locked
by NPC/host hull/generation. Shared provenance atomically pays hull BOM, worker needs
and cell-backed power. Changed worker stalls without refund; timer-only cannot commission.
New caravan energy0 and escort energy0/ammo0 require paid service.33/33 focused,
302/302 linked PASS; no live/Unity/APK.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/free-meridian-station32-shipyard-ph5ab26bw-2026-09-17.md).

2026-09-17 — M01/M12/M16/M17/M30/M32/M33/M35 Backend LOCAL PH5-AB26BV:
Free Meridian line/escort capsule remains at the exact wreck until an existing finite
escort prepays a round trip, investigates, binds pickup to both hull generations, tows
and unloads at station32. Only physical unload permits G+1; disabled crew still needs
medical clearance.18/18 focused,293/293 linked PASS; no live/Unity/APK.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/free-meridian-physical-capsule-rescue-ph5ab26bv-2026-09-17.md).

2026-09-17 — M01/M09/M12/M13/M17/M30/M32/M33 Backend LOCAL PH5-AB26BU:
station32 closed quarantine releases one unit only through3600s physical assay. One
existing docked caravan mechanic and exact operational cell+mechatronic+repair lots are
reserved/consumed; that hull cannot trade or depart. Completion conserves target mass
and creates a present-time assay lot, not fictional historic origin.9/9 assay,42/42
focused,287/287 linked PASS; no live/Unity/APK.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/free-meridian-station32-quarantine-assay-ph5ab26bu-2026-09-17.md).

2026-09-17 — M01/M12/M17/M30/M32/M33 Backend LOCAL PH5-AB26BT: developer-only
station32 status remains a separate Free Meridian read model rather than Imperial
ownership. It shows operational/quarantine/unverified totals and revisions, hides raw
evidence identities and performs SELECT only.10/10 reconciliation,17/17 focused,
278/278 linked PASS; no live/Unity/APK.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/free-meridian-station32-observability-ph5ab26bt-2026-09-17.md).

2026-09-17 — M01/M09/M12/M16/M30/M32/M33 Backend LOCAL PH5-AB26BS:
station32 migration reconstructs lots from exact persisted causal evidence rather than
attesting current numbers. Freight claims stay reserved; verified excess is retired as
unknown past use, unverified numeric excess enters conserved closed quarantine. Audit
is one-shot/replay-safe.7/7 reconciliation,14/14 focused,275/275 linked PASS; no
live/Unity/APK.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/free-meridian-station32-reconciliation-ph5ab26bs-2026-09-17.md).

2026-09-17 — M01/M09/M12/M16/M17/M30/M32/M33/M35 Backend LOCAL PH5-AB26BR:
station32 has one physical provenance balance across market, Shadow freight, ordinary
route needs, service and G+1. A caravan needs two exact assigned ready escorts before
departure32. Triple-loss simulation produced three wreck/capsules, finite investigation,
three material G+1 from one Imperial export transport, service, hold release and route
departure; generations `[2,2,2,1]`, pilot IDs unchanged, no mint/spawn/teleport.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/free-meridian-route-resilience-ph5ab26br-2026-09-17.md).

2026-09-17 — M01/M09/M12/M16/M17/M30/M32/M33/M35 Backend LOCAL PH5-AB26BQ:
32 Free Meridian escorts have unique pilots, HP/hull and generation combat IDs.
Station32 runs four physical3600s service bays consuming cells, ammo, mechatronics,
crew needs and repair kits. Exact combat loss produces wreck+HP capsule; another finite
escort investigates after120s and60s inspection. Same recovered pilot+nine-input BOM+
24h construction gives G+1 with new hull/combat identity, energy20/ammo4 and mandatory
service.11/11 dedicated,184/184 broad,166/166 linked PASS; no live/Unity runtime/APK.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/free-meridian-escort-lifecycle-ph5ab26bq-2026-09-17.md).

2026-09-17 — M01/M09/M12/M16/M17/M30/M32/M33/M35 Backend LOCAL PH5-AB26BP:
normal Free Meridian legs prepay energy2+food/water and apply wear1 only on arrival.
Low energy/condition holds the exact hull for7200s and consumes five service inputs
with its mechanic40+. Loss triggers finite escort investigation, exact HP-capsule
return, eight-input station32 BOM and3-day G+1 construction. Same four NPC survive;
hull/combat identity changes and charge starts at12. Imperial physical export/market
supply three key components.5/5 lifecycle,12/12 line,177/177 world/Meridian/export,
61/61 linked PASS; no live/Unity runtime/APK.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/free-meridian-caravan-sustainment-rebuild-ph5ab26bp-2026-09-17.md).

2026-09-17 — M01/M09/M12/M16/M17/M30/M32/M33 Backend LOCAL PH5-AB26BO:
triple loss carrier3602+tender3611+covenant3601 теперь включает оплаченный внешний
контракт. Courier3603 физически везёт1 W storage→station36 escrow; один exact docked
finite caravan Меридиана расходует energy2/wear1/food/water и проходит
load30/outbound150/unload30/return150. Все8 line hulls имеют360 HP/hull, combat ID,
charge36/reserve6 и по4 persistent NPC с health ledger. Loss оставляет ordinary+
contract cargo в одном wreck, HP capsule и no refund. Pre-pickup loss завершает уже
отправленную physical W fee, не уничтожая station manifest.7/7 dedicated,57/57 linked,
153/153 world/Meridian,20/20 health; Unity runtime/live/APK unchanged.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/eternal-shadows-triple-logistics-external-haul-ph5ab26bo-2026-09-17.md).

2026-09-17 — M01/M09/M12/M16/M17/M30/M32/M33 Backend LOCAL PH5-AB26BN:
при simultaneous loss carrier3602+aid tender3611 existing Covenant Caravan3601
физически закрывает exact live-demand last mile: approach120/load30/outbound150/
unload30/return150, crew12,energy2,food/water/ammonia. Mission survives fleet tick;
event bridge receipt alone credits yard. Caravan itself has combat360102,680 HP/hull,
capsule-only crew after loss and six-input G+1 rebuild. Исторический triple-loss blocker
закрыт последующим PH5-AB26BO.
9/9 dedicated,107/107 linked; Unity runtime/live/APK unchanged.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/eternal-shadows-dual-logistics-recovery-ph5ab26bn-2026-09-17.md).

2026-09-17 — M01/M09/M12/M16/M17/M30/M32/M33 Backend/Unity LOCAL PH5-AB26BM:
carrier3602 теперь finite G1 ship:420 HP/hull, cargo256, crew4/captain, onboard
energy20/reserve4 и return wear. Loss создаёт exact wreck, crew capsule и no-refund
freight loss. Council investigation→six physical BOM→4 workers/1500 energy/3 days
даёт только G+1 с новым combat ID, charge0,90с deployment и7200с service. Existing
finite aid tender3601 физически довозит arrived recovery BOM station36→yard за
energy2+food/water/ammonia по30+150+30+150с; оба lost = blocker.92/92 backend,
две Unity static проверки, C#0 errors/2986 legacy warnings; no Play Mode/live/APK.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/eternal-shadows-mainline-carrier-lifecycle-ph5ab26bm-2026-09-17.md).

2026-09-17 — M01/M09/M12/M16/M17/M30/M32/M33 Backend/Unity LOCAL PH5-AB26BL:
при physical unavailability courier3603 только recovery-reserve plan назначает
существующую crewed carrier3602. Она расходует food/water/fuel, идёт60с к storage,
30с грузит exact W выше reserve10, возвращается60с и30с разгружает в escrow.
Settlement→existing caravan32→36→same last-mile→yard receipt замыкает все пять
live-demand-bound recovery items. Living courier, other demand, overfill, missing
crew/needs, forged receipt и replay запрещены; новых hull/NPC/resource нет. Совместная
потеря двух transports остаётся blocker.3/3 end-to-end,86/86 linked, Unity static
PASS, C#0 errors; no Play Mode/live/APK proof.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/eternal-shadows-repeated-w-courier-recovery-ph5ab26bl-2026-09-17.md).

2026-09-17 — M01/M12/M16/M17/M30/M33 Backend/Unity LOCAL PH5-AB26BK:
collector3601 physically carries1 W storage→seller before receiving20 raw feedstock.
Pickup rechecks protected reserve10; source shortage returns the same W, full storage
holds it onboard and combat loss creates exact-W wreck without refund. Generation-
bound pickup/return/purchase receipts prevent replay and legacy duplication. UI renders
authoritative route stage, cargo and top-down coordinates.40/40 backend, two Unity
static checks and C#0 errors/warnings; no Play Mode/live/APK proof. Repeated loss of
the sole payment courier still needs independent physical recovery-BOM logistics.
[Решение](../../../symbiosis-backend/docs/kdn/library/decisions/eternal-shadows-collector-physical-w-payment-ph5ab26bk-2026-09-17.md).

2026-09-17 — M01/M12/M16/M17/M30/M32/M33 Backend LOCAL PH5-AB26BI/BJ:
collector combat320 → exact ore/regolith wreck → overdue+Council+physical investigation
→ fresh5-BOM/3-day G+1 → yardcharge0 → paid service →90с return. Реальный BOM consumption
receipt связывает материалы с поколением; стройка и сервис не делят одну смену.
Stale combat ID не становится generic loot. Recovery reserve shortage отдельного
W-курьера становится persistent blocker, пропускает другую заявку и не откатывает
общий resource tick; malformed authority по-прежнему rollback. Закрытый commissioning
не применяется к повторно погибшему корпусу. Проверки: actual combat endpoint/loss
writer, PGlite yard generation, transaction commit under shortage, invalid-evidence
rollback и repeat-loss G2/G3. Не full-world concurrency/Play Mode/live proof.
Эта историческая прямая оплата заменена последующим PH5-AB26BK физическим маршрутом.
[Контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-patrol-rebuild.md),
[решение](../../../symbiosis-backend/docs/kdn/library/decisions/eternal-shadows-collector-recovery-yard-shortage-ph5ab26bi-bj-2026-09-17.md).

2026-09-17 — сверка пропущенных записей M01/M12/M16/M17/M30/M33 PH5-AB26BG/BH:
W-courier280 loss сохраняет exact W wreck и использует только finite recovery kit;
collector charge18/reserve4/wear требует физического общего дока и supplies/needs.
Available processing lots повторно запускаются после восстановления staff+energy.
Эти связи реализованы ранее; BI/BJ выше уточняет combat/G+1 и shortage handling.
Источники: backend `docs/systems/eternal-shadows-w-payment-courier.md` и
`docs/systems/eternal-shadows-universal-reclaimer.md`; live/APK не менялись.

2026-09-17 — M01/M09/M12/M16/M17/M30/M32 Backend LOCAL PH5-AB26BF: W-payment
courier до pickup предоплачивает finite onboard energy за outbound+return, по return
получает wear и на threshold занимает shared service yard36. Без physical kits,
fuel-backed recharge и needs4 workers W остаётся в strategic storage, planner/mainline
не получают settlement. Модуль `autonomous_utility_sustainment` расширяем на другие
daemon craft.16/16 focused,111/111 supply-chain,364/364 linked; live/Unity/APK unchanged.

2026-09-17 — M01/M09/M12/M16/M17/M30/M32 Backend LOCAL PH5-AB26BE: W-miner
accepted unload отдельно расходует extraction allocation `2` и onboard energy/wear
`1`. Fixed/expansion/dynamic hull на threshold занимает общий service yard36,
потребляет physical kits/coolant, fuel-backed recharge и needs4 workers, затем
возвращается mutual route без backlog. Loss закрывает claim без refund; модуль
`tungsten_miner_sustainment` виден движку цивилизации.65/65 focused,360/360 linked;
live/Unity/APK не менялись.

2026-09-16 — M01/M09/M16/M17/M32/M32F Backend LOCAL PH5-AB26AS: developer-only
Control Center отправляет существующий commissioned reserve hull только с exact crew,
provenance, health, finite energy и mutual route. Один hop=900с; presence меняется по
arrival receipt. Replay-safe, spawn/teleport0; focused3/3, linked61/61. +/- fleet goal
остаётся per-instance lifecycle срезом; live/Unity/APK не менялись.

2026-09-16 — M01/M09/M12/M17/M30/M32/M33 Backend LOCAL PH5-AB26AR:
канонический такт Империи, Теней, W/Nd и инцидентов получил PostgreSQL lease,
durable committed sequence, expiry recovery и failure state. Sequence растёт только
атомарно с физическим миром; finite-personnel runtime согласуется после population
growth обеих цивилизаций. Developer engine показывает tick/lease/error read-only.
9/9 scheduler/runtime и66/66 linked passed; live/Unity/APK
не менялись. Контракт: `docs/systems/dynasty-resource-world-scheduler.md` backend.

2026-09-16 — M09/M12/M16/M17/M30/M32/M35 Backend LOCAL PH5-AB26AI: guarded
receiver logistics, high-tech export и Nd-шаттл публикуют нехватку охраны в один
replay-safe ledger только после authoritative reserve attempt. Quote/polling не
считаются. Nd резервирует exact escort до departure; экспорт выбирает любой
commissioned корпус. Два разных маршрута могут совместно открыть physical escort-02
cycle.52/52 focused и329/329 wider passed; live/Unity/APK не менялись.

2026-09-16 — M09/M12/M16/M17/M30/M32/M35 Backend LOCAL PH5-AB26AH: G+1
security hull после physical rebuild остаётся в4 и проходит4→11→3 двумя900-секундными
hops. До sector3 он недоступен; world projection показывает текущий leg, predecessor
и wreck сохраняются.63/63 focused и311/311 wider Imperial PASS.

2026-09-16 — M09/M10/M12/M16/M17/M30/M32/M35 Backend LOCAL PH5-AB26AG:
два уникальных дефицита armed escort открывают один новый hull. Казна резервирует
45 000 SOL; верфь4 расходует exact BOM,30 energy, finite crew/workers и24ч. Отдельная
world entity проходит4→11→3; доступной становится только после двух hop receipts.
Forged evidence, teleport, free spawn и mutation policy запрещены.92/92 focused и
311/311 wider Imperial PASS.

2026-09-16 — M12/M13/M16/M19/M31/M35 Backend LOCAL PH5-AB26AB: M35 exact death
создаёт один recovery demand в M12 population registry. M19 Биоковчег приоритетно
проводит6ч Council, physical W/civic/ritual transport,26 суток,1200 energy и needs,
после чего новая identity возвращает population на1; source NPC остаётся deceased.
Quarantine не создаёт resident и открывает новый paid attempt. M31 hive residentCount
следует authoritative registry.3/3 new,32/32 focused и312/312 linked passed.

2026-09-16 — M09/M12/M16/M17/M19/M31/M35 Backend LOCAL PH5-AB26AA: T6 Ark combat
loss server-side разделяет exact31 roster на survivors/deceased. M35 capsule возвращает
только survivors; M12 population необратимо теряет deceased. После M16 investigation
M17/M19 G+1 сохраняет каждого survivor, дополняет shortage неназначенными finite
residents и повторяет30-дневную physical training с11 000 energy и needs. Partial и
total loss оба восстанавливаемы без resurrection/mint; exact roster остаётся31.
44/44 focused и309/309 linked passed.

2026-09-16 — M09/M12/M16/M17/M19/M31/M35 Backend LOCAL PH5-AB26Z: exact Guardian
casualty partition ведёт M16 combat→M35 survivor capsule/death→M12 finite reserve→
M19 physical T5 training96h→M17 G+1 commissioning. Living population уменьшается на
deceased; survivors обязательны в новом roster, а shortage закрывается только
выпускниками с doctrine gates.17 identities, `mintedNpcCount=0`, resurrection и
free skill запрещены.39/39 focused и303/303 linked passed.

2026-09-16 — M09/M10/M12/M13/M16/M17/M30/M32/M32F/M35 Backend LOCAL PH5-AB26X:
loss personnel shuttle в capital-replacement mission переносит exact pilot/passenger в
capsule, удерживает reserve до rescue и не закрывает hull demand. Investigation exact
wreck разрешает только treasury/material/workforce/energy/time-backed G+1. Следующий
рейс использует `attempt:N`; released request остаётся audit history и не становится
committable. Связи: M16 combat/wreck→M35 capsule/medical→M30 treasury→M32 rebuild→
M12 reserve retry→M09 route→M32F eventual assignment. Mint/teleport/free spawn нет.

2026-09-16 — M04/M09/M10/M12/M13/M17/M32/M32F/M35 Backend LOCAL PH5-AB26W:
confirmed stationing death помечает exact NPC deceased и открывает replacement demand.
Finite reserve23 выбирает existing qualified resident; commissioned personnel shuttle
тратит route-length fuel и проходит current mutual edge с hop receipt. Arrival заменяет
exact slot committed population assignment/captain, return освобождает transport, а
тот же hull продолжает route. World projection использует per-hop cursor и actual
casualty sector. Нет навыка/fuel/route/pilot/hull — честный blocker; mint/teleport нет.
Связи: M35 death → M12 finite reserve → M13 fuel → M09 route → M17 projection →
M32F assignment/stationing continuity.

2026-09-16 — M09/M10/M12/M13/M17/M32/M32F/M35 Backend LOCAL PH5-AB26V:
capital stationing хранит current path index/location и за один interval проходит
ровно одно mutual edge с отдельным hop receipt. Fleet assignment создаётся только в
последнем узле. Injury crew замораживает exact hull в достигнутом sector; recovery
сдвигает следующий hop, death оставляет `crew_replacement_required`. Malformed route,
position mismatch, destroyed hull и untracked transit fail closed; mint/teleport нет.
Связи: M32 production/energy → M32F commissioning/stationing → M09 route graph/M17
world projection → M35 health/clinical transport → M12 finite reserve replacement.

2026-09-16 — M10/M12/M13/M16/M17/M30/M32/M35 Backend LOCAL PH5-AB26K: exact
personnel-shuttle generation участвует в combat. Destruction порождает persistent wreck
с fuel и capsule named pilot/onboard NPC; forged wreck не открывает replacement.
Overdue investigation→rescue→medical clearance→18k escrow→physical BOM/3 workers/
24 energy/18h создаёт G+1 с новыми world IDs. Reserve passengers возвращаются только
после capsule recovery; population, hull и fuel не mintятся.

2026-09-16 — M10/M12/M13/M17/M32 Backend LOCAL PH5-AB26J: кадровый shuttle при
fuel≤4 сам открывает bounded refuel mission23→3. Exact produced fuel lot резервируется,
два специалиста и6 grid energy заняты30мин; ledger receipt наполняет бак, return leg
физически расходует топливо. Используются прежние hull/pilot/world IDs; passenger и
refuel mission взаимно исключены, mint/teleport отсутствуют. Fuel0 остаётся blocker
будущего rescue-контура.

2026-09-16 — M12/M16/M17/M32/M35 Backend LOCAL PH5-AB26I: после6ч medical grace
невозвратный expedition crew создаёт exact qualified reserve request, а не clone.
Finite named-pilot shuttle с commissioning receipt и fuel проходит mutual route23→3;
arrival связывает тех же passenger NPC с G+1, empty return освобождает transport.
Population plan50→86; pilot/hull/route/fuel/skill shortage остаётся честным blocker.
Raw→Ark regression также требует четыре material/worker/energy/time-backed civic bay
expansion перед reserve window, поэтому рост населения не обходит M04 capacity.

2026-09-16 — M10/M12/M13/M17/M30/M32/M35 Backend LOCAL PH5-AB26E: receiver hull
expansion18k, G+1 replacement12k и high-tech export G+115k используют exact canonical
treasury escrow. Evidence/incident/order/generation gate предшествует BOM/workforce/
energy; physical shortage, wreck, timer, capacity и medical rules не обходятся.

2026-09-16 — M10/M12/M13/M17/M30/M32/M35 Backend LOCAL PH5-AB26D: generic capital
ledger резервирует infrastructure50k/100k/250k и G+1 investigator30k/escort40k/refuel
tender20k из canonical Empire account. Exact order+generation+loss gate стоит перед
BOM/workforce/energy; active build делает escrow spent. Planner учитывает emergency,
same-time bridge replay не создаёт второй debit, medicine сохраняет debt path.

2026-09-16 — M10/M12/M13/M17/M30/M32/M35 Backend LOCAL PH5-AB26C: ordered fleet
goals получают finite envelopes25k/75k/200k/500k/1m из canonical `empire` account.
Один debit за проход сохраняет100k operating floor; exact order+generation receipt
разрешает project start и затем становится spent. Replay/double promise запрещены,
urgent medicine сохраняет лечение через debt вместо отказа.

2026-09-16 — M10/M13/M17/M30/M32/M35 Backend LOCAL PH5-AB26B: emergency battery24
ремонтного receiver hull имеет physical recharge job: cell1, station-maintenance45,
grid energy3, timer1ч. Charge не меняется до receipt; offline grid ждёт, hull loss
release-ит escrow, повтор completion не даёт второй заряд.

2026-09-16 — M04/M10/M12/M13/M17/M30/M32/M35 Backend LOCAL PH5-AB26A: единый
capital planner читает physical grid/reserve/health/logistics facts и выдаёт persisted
emergency/recovery/expansion decision. Emergency приостанавливает новые fleet/high-tech/
export starts, но не их completed/reserved work и не жизненные executors. Recovery
возобновляет тот же contract; planner не создаёт lot/NPC/energy/ship самостоятельно.

2026-09-16 — M10/M12/M13/M17/M30/M32/M35 Backend LOCAL PH5-AB25B: damage/cut
открывает single physical repair project power plant37. Exact BOM и crew needs прибывают
receiver transport; два NPC и cells обеспечивают6/12/18ч repair. Emergency battery24
работает при grid=0 и конечна. Completion чинит target, но не mintит потерянный charge.

2026-09-16 — M10/M17/M30/M32/M35 Backend LOCAL PH5-AB25A: energy mint заменён
физическими SolarCrownEnergyArray37/Accumulator37 и линией37→13/30→3. Generation receipt
зависит от commissioned assets, condition и целого маршрута; array/storage damage и
transmission cut дают0 и shortage. Replay tick/incident не удваивает эффект. Ark reserve
window использует тот же grid и typed civic inventories.

2026-09-16 — M04/M10/M13/M17/M32/M35 Backend LOCAL PH5-AB24B: capacity pressure
запускает persisted mandate6ч и serialized physical expansion project. BOM приходит в
typed construction inventory3 транспортом получателя; три NPC, physical needs,
40/40/30 energy и таймеры24ч+24ч+12ч обязательны. Final replay-safe receipt меняет
обе authoritative capacity, не создавая stock и не снимая item allowlist.

2026-09-15 — M04/M10/M13/M17/M32/M35 Backend LOCAL PH5-AB24A: шесть finite typed
civic reserve bays сектора3 принимают только свой ресурс. Производство → локальный склад
комплекса → receiver transport ≤300 → load/unload/ack → резерв; resident consumption
идёт из bay. Persisted pressure10 тиков формирует evidence расширения, но capacity не mintится.

2026-09-15 — M12/M13/M17/M32/M35 Backend LOCAL PH5-AB23: population50→84→88 +
reserve mode normal/elevated/siege → persisted civic production plan1/2/3 shifts.
Каждая фактическая смена требует отдельные local input lots, qualified finite NPC,
energy reservation, timer и physical output transfer. Same-tick shift IDs уникальны;
неуспешный третий job не удерживает NPC. Добавлен отсутствовавший executable fuel path
200 gas clathrate→160 fuel/720с/8 energy/processing55. Live/Unity/APK не менялись.

2026-09-15 — M17/M30/M31/M32/M33 Backend LOCAL PH5-K: combat loss экспортника →
reservation release или exact cargo wreck → overdue+120с → Marshal intent → один physical
investigator180с → confirmed route policy6ч → существующий видимый escort следующего
рейса. Stable ship4199/combat39999; station stock/refund/free replacement отсутствуют.
Live/Unity/APK не менялись.

2026-09-15 — M12/M13/M17/M30/M31/M32/M33 Backend LOCAL PH5-I: support deficit → licensed
high-tech quote + exact station32 lot → physical W payment → caravan/mainline/last-mile →
dock36 inventory →4 workers + needs +120/180 energy +5мин docking +2/3ч pinned hull → charge cap6 или
investigation kit cap2. Missing stock/lot, busy/destroyed ship и replay/forged receipt блокируют
результат без mint. Live/Unity/APK не менялись.

2026-09-15 — M12/M17/M21/M30/M31/M32/M33 Backend LOCAL PH5-H: combat loss любого из
двух патрулей или aid tender → class-aware Council4/5 response → физический полёт пары с
расходом support charge/investigation kit → exact wreck inspection → сериализованный
W-barter/mainline rebuild →72ч,1500 energy, needs4 → G+1 с recovered crew4/10, class HP и
новым combat ID. W-escort имеет приоритет занятости; mint/free spawn запрещены.
Live/Unity/APK не менялись.

2026-09-15 — M12/M17/M21/M30/M31/M32/M33 Backend LOCAL PH5-G: потеря конечного
северного W-эскорта связывает combat HP → persistent wreck/capsule → Council4/5 →
physical investigation Южным Дозором и aid tender → W-barter/mainline/last-mile BOM →
3 суток стапеля,1500 fuel-backed energy, нужды4 работников и recovered exact crew →
G+1 patrol с новым combat ID. Повторный loss открывает новый scoped cycle; receipts
прошлого поколения не переиспользуются. Live/Unity/APK не менялись.

2026-09-15 — M17/M30/M31/M33 Backend LOCAL PH5-F: route policy ждёт deployment G2,
после чего конечное северное `Жало Тени` физически сопровождает W-циклы142→36→142.
Missing/busy/destroyed/uncrewed escort блокирует departure без W/energy. Повторные
loss повышают threat, duration и guarded unload. Patrol имеет persistent HP/hull;
гибель сохраняет wreck,4 NPC в capsule и non-free replacement demand.
Live/Unity/APK не менялись.

2026-09-15 — M12/M17/M30/M31/M32/M33 Backend LOCAL PH5-E: после расследования и
возврата капсулы destroyed W-добытчик не возрождается, а открывает G2 construction
cycle. Generation-scoped demands снова проходят W barter→Meridian freight→last mile;
полный BOM,4 профессии,6 crew,1800 energy и5 суток обязательны. G1 receipts повторно
не принимаются, G2 заменяет только destroyed persistent entity, wreck сохраняется.
Live/Unity/APK не менялись.

2026-09-15 — M17/M30/M31/M33 Backend LOCAL PH5-D: построенный W-добытчик14202 получил
persistent HP/hull/generation. Combat loss сохраняет W во wreck и шесть NPC в капсуле;
обычный extraction tick не восстанавливает уничтоженный корпус. Через120с отдельный
exact intent Гниющего Короля30 минут связывает incident/wreck/capsule/route и конечный
добытчик14201. Последний физически расследует потерю и в это время не добывает.
Outcome открывает только physical G2 demand и escort policy; live/Unity/APK не менялись.

2026-09-15 — M17/M21/M31/M33 Backend LOCAL PH5-C: T5/T6 Shadow combat loss создаёт
wreck/capsule сразу, но investigation dispatch ждёт шестичасовой Council mandate4/5.
Exact target/generation/route/finite assets заморожены; outcome receipt открывает
physical rebuild и authority-linked escort. Три голоса или forged policy ничего не
двигают; live/Unity/APK не менялись.

2026-09-15 — M12/M16/M17/M32/M33 Backend LOCAL PH5-B: expedition miner и brokered
Nd-челнок после overdue требуют exact intent Маршала перед dispatch общего physical
investigator. Inspection закрывает intent receipt; route escort policy действует только
с decision/intent/evidence linkage. Потерянные cargo/SOL/crew/hull не mint/refund;
live/Unity/APK не менялись.

2026-09-15 — M17/M21/M33/M34 Backend LOCAL PH5-A: Чёрная Орбита и Солнечный Вектор
получили отдельные persistent doctrine intent перед уже существующими физическими
рейдом и перехватом. Exact target/manifest/cargo/risk/finite ships заморожены; итог
закрывается return receipt. Решение не создаёт outcome, cargo или hull; live/Unity/APK
не менялись.

2026-09-15 — M12/M13/M17/M32/M35 Backend LOCAL PH4-F: четыре конечных выращенных
специалиста Солариса подключены к реальным складу, клинике и двум заводам. Trusted
alive/fit exact assignment даёт bounded -5% к следующим transport/treatment/production
стадиям; cargo, route/lots, inputs, energy и output сохраняются. Public evidence
обезличено; live/Unity/APK не менялись.

2026-09-15 — M31/M32/M33/M35 LOCAL PH4-E: пять конечных выращенных специалистов
Союза Теней подключены к точным физическим комплексам. Trusted alive/fit assignment
даёт bounded efficiency/restored-capacity effect; baseline roster, топливо, сырьё,
энергия и транспорт остаются обязательными. Forged/dead/unfit пост даёт ноль;
live/Unity/APK не менялись.

2026-09-14 — M07/M16/M17/M21/M33 LOCAL: online UI получил нейтральные неизвестные
контакты вместо немедленной подписи «игрок/NPC». Подтверждённый серверный урон объекту
фракции в той же транзакции меняет её trust/fear/suspicion/hostility к игроку через
immutable receipt. Физические ответные патрули и viewer-specific server redaction ещё
не подключены; live/APK не менялись.

2026-09-14 — M07/M17/M21/M33 LOCAL: постоянные мировые NPC получили личности,
направленные отношения, память, ранговые полномочия, конечные command assignments и
обучение на исходах. Первый состав Империи идёт от Темпориана Аргемира вниз; Союз
Вечных Теней управляется пятью голосующими столпами без sovereign. Отдельные доктрины
Империи, Инквизиции, нейтральных Хранителей Чистоты, Союза, Муравейника и Вольного
Меридиана превращают событие только в intent/proposal; ресурсы и корабли исполняются
физическими системами. Live/APK не менялись.

2026-09-14 — дополнение M12/M32/M32C LOCAL: уничтожение Nd-челнока38909 теперь
создаёт journey-bound имперское дело без возврата cargo/SOL. После expected return+120с
единственный следственный фрегат физически идёт к persistent wreck; подтверждение через
180с включает шестичасовой `armed_escort_required` для маршрута3↔32. Новый рейс
блокируется до покупки, если общий `imperial-expedition-escort-01` занят; свободный
escort резервируется только под начатый journey, виден отдельным world ship и
освобождается после unload либо подтверждённой потери.103/103 extended tests passed;
live/APK не менялись. [Решение](../../../symbiosis-backend/docs/memory/imperial-brokered-transport-incident-response-local-2026-09-14.md).

2026-09-14 — продолжение M12/M32/M32C LOCAL: подтверждённый wreck открывает не
respawn, а контракт G2. Верфь4 своим receiver-owned транспортом доставляет4 стали,
1 мехатронику,1 ремонтный комплект и2 энергоячейки; затем списывает exact lots,
резервирует двух профильных NPC и18 энергии, принимает12 000 SOL и строит12 часов.
G2 получает новый hull identity при сохранённом journey sequence; G1/wreck остаются
историей, а escort policy продлевается на первые6 часов эксплуатации.109/109 extended
tests passed; live/APK не менялись.

2026-09-14 — M31/M32 LOCAL: W-добыча142/143 ограничена двумя физическими жилами
по720 единиц. Первый капитальный проект реинвестирует купленные за W metal ore,
regolith, food и water в пятидневную постройку добытчика14202; профессии, экипаж,
энергия и нужды обязательны. Commissioning receipt создаёт корпус у верфи36, затем
480-секундный deployment journey доставляет его к руднику142. Только arrival включает
его в mining roster. Никакого time-based mint, бесплатного spawn или телепортации.

2026-09-14 — M31/M32 LOCAL: создан authoritative W-barter settlement промышленного
снабжения Союза. W физически идёт из strategic storage36 в escrow станции36, reserve10
неприкосновенен, SOL не переводятся, а goods32 резервируются только атомарно с exact
lot/payment evidence. Межсекторной телепортации W нет; следующий срез — платёжный
курьер и отдельный возврат брокерского W караваном36→32.

2026-09-14 — M31/M32 LOCAL: «Жильная Повозка · 3602» замкнула физическую последнюю
милю станции36→Кузня/Верфь. Рейс имеет отдельные стадии погрузки, полёта, разгрузки и
возврата, расходует аммиачное топливо, пищу и воду экипажа и блокируется unmet needs.
Pickup/unload сохраняются append-only и атомарно применяются event bridge.

2026-09-14 — дополнение M32/M32F: включённое persistent-состояние Империи теперь
продвигается обычным world tick в одной PostgreSQL-транзакции. Очередь пяти корпусов
имеет уникальные project/ship/serial/captain/station IDs; после сборки корабль физически
летит из сектора4 к месту службы 900 секунд на ребро, расходует энергию и получает
assignment только по stationing receipt. World/Unity видят новый тип
`imperial_capital_fleet_ship`. T4–T6 по-прежнему ждут research/profession gates;
backend и Unity LOCAL, live/APK не менялись.

2026-09-14 — дополнение M08/M32F: Имперская Академия обучает persistent NPC по одному
уровню за6 игровых часов со списанием пищи, воды, energy cell и энергии. Research T4/T5/T6
длится3/7/21 суток, расходует tier-appropriate lots и открывает уровень только после
previous hull + doctrine professions + receipt. Проверяется отдельный gate каждого
корпуса. Даже T6 не запускает Ark при нулевом treasury budget. Backend LOCAL.

2026-09-14 — дополнение M31/M32: backend LOCAL подключил persistent event bridge
магистрали32→36 к общему world tick. Сохранённые `departed/arrived/unloaded` события
каравана автоматически двигают bound industrial manifests; freight, bridge и exact
consumer обновляются одной транзакцией. Последняя миля уже имеет append-only схему
pickup/unload, но физические транспорты ещё должны начать самостоятельно писать эти события.

2026-09-13 — M01, developer tooling: двойной клик/касание → developer-only API →
presence + world_state → подтверждённая позиция, только текущий сектор.
Точный аккаунт Ozkullar38, active-character ownership, bounds, busy/traversal gates,
сериализация heartbeat; piloting sample/leg сбрасываются без XP. 9 C# gesture cases,
8 backend tests и PostgreSQL TEMP success/rollback пройдены. Backend LIVE
2026-09-12T21:10:44Z, Unity LOCAL; без новой APK/Play Mode. Удалённая FishNet-визуализация
может догонять из-за сохранённого server speed clamp.
[Контракт и точки реализации](developer-double-click-teleport-2026-09-13.md).

2026-09-12: M12/M13/M17 — Unity LOCAL добавил видимый выходной накопитель концентратов
№19 в секторе11 `(-4200,2100)`. Он читает те же поля `central-processor-11`, что окно
переработчика, и не создаёт новый склад. Три новые иконки подключены через
`DLWCarbonResourcePresentation.IconPath`; вывоз1903 в склад3 сохраняется. Backend
производство LIVE: read-only проверка показала40 каждого концентрата в центре и
80/80/40 на складе3. Новая APK не опубликована.

2026-09-12, последующий релиз: **backend секторов19/34 LIVE**. Три добытчика1900–1902,
накопитель, покупатель7004 и конвой1903 опубликованы; серверная цепочка до склада3
прошла проверку PostgreSQL. Четыре NPC, окна и северные входы готовы в Unity LOCAL.
Новая APK не опубликована. Прежние LOCAL ниже относятся к состоянию до этого релиза.
[Проверки и границы релиза](../../../symbiosis-backend/docs/memory/carbon-sector-live-2026-09-12.md).

## Солнечный Венец и разрыв прямого маршрута — 2026-09-12

LOCAL Unity/backend. M01: создан пустой сектор зелёного пояса `Солнечный Венец`
между Академиями и Белым Кругом. Каноническая цепочка —
из Академий вверх в Солнечный Венец; из Солнечного Венца вверх в Белый Круг;
из Белого Круга в Солнечный Венец влево. Прямое ребро Академии ↔ Белый Круг
удалено из клиентского и серверного графов. Академический грузовой маршрут и левый
патруль Инквизиции проходят через новый сектор. Новая производственная механика,
стационарные объекты, NPC и арт не добавлялись. Проверять: четыре ответных кольца,
отсутствие обходного ребра, физическое появление у ответных ворот, серверный shortest
path и сохранение сквозного трафика. Источник: [карточка сектора](../sectors/37-solar-crown.md).
Backend/APK не опубликованы.

## Сектора19/34 и четвёртая сырьевая линия — 2026-09-12

Последующее уточнение: M01/M02/M09/M12 — входы станций19 направлены на север;
клиентский подход/выход и маршруты покупателя/конвоя должны совпадать со спрайтами.
Проверять северный маршрут и сохранение южного поведения остальных станций.


LOCAL Unity/backend. M01: №19 — Углеродный пояс; Трущобы/ульи/убежища
объединены с гильдиями №34. ID/scene GUID и ключи убежищ сохранены.
M09: три станционных задания по допуску ore-mining; M12: скупщик7004,
накопитель carbon-service-19 и конвой1903; M13/M17: четвёртая линия центра11,
три концентрата в хранилище3. Новый ID механики не требуется.
Зависимости: M02 полёт/ворота, M03 личный трюм, M06 жильё, M11 маршруты,
server jobs/receipts, resource catalog, developer placements и space obstacles.
Проверять: обратные ворота19/34, отсутствие старых ульев19, сохранения убежищ,
станционный допуск/склад/повтор продажи, offline/replay/rollback конвоя, новый
snapshot и четыре PNG. Источники: [сектор19](../sectors/19-slums.md),
[сектор34](../sectors/34-shadows-sector.md), [backend-контракт](../../../symbiosis-backend/docs/systems/carbon-sector.md).
Unity compile и163 backend tests прошли. Backend/APK не опубликованы.


2026-09-12: M01/M03/M06 LOCAL — восстановление таверны при повторном входе
из серверной позиции; постепенное освобождение из пересечений без скачка,
вызывающего speed-limit. M04 Соты/M11 контракты сохраняют свои исключения.
[Контракт и проверки](station-reentry-recovery-2026-09-12.md). Backend/APK не менялись.

2026-09-12: M01 известного космоса опубликована на backend:43 новых сектора,
70 двусторонних связей и общая раскладка карты. [Проверки](../../../symbiosis-backend/docs/memory/known-cosmos-live-2026-09-12.md).
Unity source готов; новая APK и ручной полный облёт не выполнены.

2026-09-12: M01 — LOCAL:43 внешних сектора, удалённый Муравейник36,
граф через16, карта космоса и developer-раскладка звёзд.
[Контракт и проверки последствий](known-cosmos-2026-09-12.md).
Зависимости: M02/M03/M07/M11 (полёт, персонажи, социальные/рабочие маршруты),
online presence, scene registry, авторизация и ревизии визуальной раскладки.

2026-09-12: M01 — по последующему решению локальный размер Муравейника36 увеличен до 36 000 × 20 400,
сетка3 × 3, half-size(18000,10200), девять стандартных секторов. Общая система границ задаёт полёт и камеру;
центральный разлом и маршрут34 ↔ 36 сохранены. Источник: [сектор36](../sectors/36-ant-nest.md).
Проверка исходников выполнена; Play Mode и APK не проверялись.


## Ресурсный предпросмотр: backend LIVE — 2026-09-12

2026-09-12T18:05:47Z: опубликован закрытый каталог94 элементов для разработчика.
Unity source готов; новая APK не опубликована. Ранний LOCAL ниже устарел только
для backend этого пакета. Добыча/события не включены.
[Проверки релиза](../../../symbiosis-backend/docs/memory/cosmos-resource-preview-live-2026-09-12.md).


## M01: ресурсный предпросмотр — 2026-09-12

LOCAL Unity/backend. Кнопка «Ресурсы · DEV» и закрытый read-only endpoint
/developer/cosmos-resources; зависимости: verified developer session, серверный каталог,
выбор сектора. M12/M13 не включаются: это план размещения, не добыча/переработка.
Проверки:401/403/200,94 элемента, эксклюзивность, пустые140/141, смена аккаунта,
Unity compile. [Контракт](cosmos-resource-preview-2026-09-12.md). Без deploy/APK.

2026-09-12: M01 LOCAL Unity — сектора16,36,101–139,142/143 получили по пять
общих ImageGen-моделей. Они видны всем как неисследованные объекты; химический
состав и подписи доступны только закрытой проверке разработчика. №140/141 пусты.
M09/M12/M13 не активируются: коллизий, добычи, запасов, наград и переработки нет.
Зависимости: live-каталог, ProfileService, навигатор объектов, общий large-sector
runtime и ресурсная сцена16. Проверять обычный/developer аккаунт, смену токена,
ворота, размеры и отсутствие раскрытия состава.
[Арт и геометрия](../art/cosmos-resource-objects-2026-09-12.md).

2026-09-11, последующий релиз: backend центральной переработки опубликован по разрешению пользователя. Станции обслуживания16/31/33 и центр11 активированы; подробности проверки реальных рейсов — [live memory](../../../symbiosis-backend/docs/memory/central-processing-live-2026-09-11.md). Прежний LOCAL этого пакета описывает состояние до публикации. Новая APK отдельно не выпущена.

## Изменённые связи M12/M13/M17 — 2026-09-11

Локальная реализация: M09 добыча/закупка → общий сырьевой склад станции обслуживания
16/31/33 → M12/M17 конвой → M13 центральная переработка №11 (три независимые линии)
→ M12 доставка продукции в №3. Личные запасы M03/M09 не включаются в этот поток
без явного действия игрока. ID механик прежние; контракт [единая переработка](../../../symbiosis-backend/docs/systems/central-processing.md).
Новые точки: B `central-processing.js`, `dynasty-central-cargo.js`; U `DLWCentralProcessor.cs`.
Матрица последствий: повтор миграции, зарезервированные партии, старые грузы, проход
маршрута после простоя, ёмкости, NPC, личные склады/обучение, совместимость snapshot.
Без публикации backend и новой APK.


Дата: **2026-09-11**. Scope: project / Dynasty: Legacy.
Карта для разработки: выбрать механику → увидеть зависимости → найти источники →
проверить последствия изменения. Входной протокол: [паспорт /dlw](dlw-workspace-context.md).

## 2026-11-20 — M19/M12: окно Тихого стока

Unity LOCAL: `ThievesGuildStation` использует Muhatap → персонал/посетители и
Bölümler → цех/склады. Мира, Рен и Лина имеют индивидуальные разговоры RU/EN/TR/DE;
действующие квесты открываются из разговора Миры без новых переходов/наград. UI
читает `staff[].talkable` и свежесть снимка общего водного сервиса. Рецепт50→40/30s,
склады, перевозки и допуск гильдии не менялись. Источники:
`DLWMissingChildQuest.QuietDrain.cs`, `DLWThievesWaterRuntime.cs`,
`DLWStationClickSound.cs`, `DLWObjectWindowUi.cs`, реестр персонажей.
[Аудит и проверки](../ui/thieves-guild-station-audit-2026-11-20.md).
Backend/APK не изменялись; Game View не проверен.

## Как читать

2026-09-11: M12/M13 — локальные котировки сырьевых скупщиков снижены на70%,
общие для станционного склада и трюма. Дробная оплата использует existing wallet
fractions; рынок7 имеет отдельные прежние цены. Зависимости: склад → сделка →
wallet+fractions+receipt; контракт и проверки:
[закупочные цены](../../../symbiosis-backend/docs/systems/merchant-prices-2026-09-11.md).
Деплой этого изменения не выполнен.

2026-09-11: M06 — локально повышены цены услуг: еда20, досуг10/25/35,
гигиена12/24/35 SOL; сон0. M22 (самостоятельный уход) использует те же серверные
каталоги и проверку средств. M13 сохраняет расход пайка/воды. Контракт и границы
проверок: [цены услуг](../../../symbiosis-backend/docs/systems/service-prices-2026-09-11.md).
Публикация новых цен и визуальная проверка клиента не выполнены.

**Основа** — конкретный цикл описан действующим контрактом/карточкой и имеет реализацию.
**Частично** — реализован отдельный слой, а не всё направление.
**План** — готовый игровой цикл не подтверждён этим обзором.
Это статусы покрытия механики, не отметки о текущем production или установленной APK.
Записи о релизах смотреть в тематической Memory до последнего раздела. В этом обзоре
live, Play Mode и устройство не проверялись; старые результаты тестов не запускались заново.

Стрелка означает только подписанную связь. Общий склад не равен личному, серверная
добыча не равна автоматической продаже, наличие навыка в каталоге не означает допуск.

## Основные цепочки

### Персонаж, труд и восстановление

```mermaid
flowchart LR
    training["Обучение"] -->|"открывает навык"| skills["Допуск и мастерство"]
    skills -->|"условия выбранной деятельности"| work["Работа и добыча"]
    work -->|"подтверждённые действия"| practice["Опыт навыка"]
    practice -->|"развитие"| skills
    work -->|"нагрузка в подтверждённое время"| needs["Потребности"]
    needs -->|"вместе с условиями жилья"| mood["Настроение"]
    mood -->|"серверный коэффициент"| efficiency["Эффективность"]
    efficiency -->|"длительность этапов"| work
    traits["Постоянные черты"] -->|"расход и реакция на условия"| needs
    traits -->|"длительность новых этапов"| work
    traits -->|"пороги автоухода"| care
    care["Еда, сон, гигиена, досуг"] -->|"восстановление"| needs
    social["Встреча и беседа"] -->|"общение"| needs
    social -->|"подтверждённое завершение"| relations["Отношения"]
```

Основание: контракты [потребностей](../../../symbiosis-backend/docs/systems/character-need-balance.md),
[эффективности](../../../symbiosis-backend/docs/systems/character-mood-efficiency.md),
[общения](../../../symbiosis-backend/docs/systems/character-social.md),
[профессий](../../../symbiosis-backend/docs/systems/character-professions.md).
Старые интервалы ручной добычи в документе эффективности заменены новыми заданиями:
для 16/31/33 читать `ice-mining-jobs.js` и профильные конфиги.
Разрыв heartbeat не доказывает непрерывную нагрузку; офлайн-задание и расход потребностей
имеют разные правила времени. Настроение не является полноценной симуляцией характера.

### Ресурсы и хозяйство

```mermaid
flowchart LR
    extraction["Добыча и сбор"] -->|"результат задания"| personalStock["Личный склад станции"]
    personalStock -->|"продажа при условиях сделки"| sale["Скупщик"]
    sale -->|"оплата"| wallet["SOL"]
    personalStock -->|"вывоз"| cargo["Трюм и перевозка"]
    cargo -->|"разрешённая сдача"| worldStock["Склады экономики мира"]
    worldStock -->|"входные ресурсы рецепта"| production["Переработка и заводы"]
    production -->|"выходные ресурсы"| worldStock
    wallet -->|"платные услуги"| services["Содержание и обучение"]
    worldStock -->|"пайки и вода по правилам услуг"| services
```

Основание: [задания](../../../symbiosis-backend/docs/systems/ice-mining-jobs.md),
[продажа](../../../symbiosis-backend/docs/systems/ice-station-sale.md),
[хранилище 3](../sectors/03-imperial-storage.md), [верфи 11](../sectors/11-craftsmen-shipyards.md),
[Техфордж 26](../sectors/26-imperial-techforge.md),
[быт](../../../symbiosis-backend/docs/systems/hive-services.md).
Схема показывает семейства операций: не любое сырьё можно сдать на любой склад или завод.
Доход контрактов выплачивается по их собственным правилам. Автопродажа станционного
сырья требует клиента; офлайн добыча сама по себе не начисляет деньги.

## Реестр механик и источники

В столбце кода `U` = `Assets/Scripts/Cosmic/` в Unity;
`B` = `services/` в соседнем `symbiosis-backend`. Имена файлов — точки входа,
а не весь перечень затронутых файлов. Для сектора сначала полностью читать его карточку.

| ID / механика | Покрытие и связь | Документ | Точки входа |
|---|---|---|---|
| M01 Мир и перемещение | 2026-11-23 Unity LOCAL: общий векторный стандарт врат TransitGateV10, раскрытие боковых секций/процедурная энергия, подвижные коллизии; старые игровые кольца выведены. Маршрут/допуск сохранены, импорт/GameView не проверены. Основа: полёт, карта, физические переходы, подлёт. Опора для работы, встреч и торговли | [Секторы](../sectors/README.md) | U `DLWOrbitalTransitRuntime.cs`, `DynastyLegacyOutskirtsRuntime.cs`; B `dynasty-world.js`, `sector-space.js` |
| M02 Корабли и ангар | 2026-09-11: [профили NPC](../ui/imperial-npc-profiles-2026-09-11.md) через «Инфо», локально. Основа: выбор, хранение и рабочие назначения; допуск зависит от пилотирования. Утрата корабля связана с боем | [Лантер](../sectors/20-lanter-spaceport.md), [пилотирование](../../../symbiosis-backend/docs/systems/character-piloting.md) | U `DLWAurionFleetRuntime.cs`; B `dynasty-world.js`, `character-piloting.js`, `imperial-residency.js` |
| M03 Состав рода и найм | Основа: персонажи, переключение, кандидаты, найм и зарплата. Зависит от мест жилья; персонаж выполняет работу | [Жилая зона](../sectors/12-residential-zone.md) | U `DLWCharacterSwitcherRuntime.cs`, `DLWCrewTavernRuntime.cs`; B `captain-recruitment.js`, `imperial-captain-identity.js`, `imperial-residency.js` |
| M04 Жильё и имущество | Основа: Соты, места, личный инвентарь и перенос. Инструменты принадлежат персонажу, сырьё может находиться в трюме | [Жилая зона](../sectors/12-residential-zone.md) | U `DLWResidentialHiveRuntime.cs`; B `imperial-residency.js` |
| M05 Потребности и эффективность | Основа: расход, условия жилья/сектора, настроение и коэффициенты работы. Live 2026-09-11: ненулевые ставки расхода удвоены; M06/M22 требуют более частого восстановления. Не симуляция смерти от голода | [Потребности](../../../symbiosis-backend/docs/systems/character-need-balance.md), [эффективность](../../../symbiosis-backend/docs/systems/character-mood-efficiency.md) | B `character-need-balance.js`, `character-living-conditions.js`, `character-efficiency.js` |
| M06 Быт и услуги | Основа: еда/досуг в таверне, сон/гигиена в Сотах. Восстановление по таймеру, деньги и ресурсы по виду услуги. 2026-09-13 Backend LIVE / Unity LOCAL: завершённый meal даёт `cooking` evidence только после расхода пайка/денег и изменения потребности. Прежние API/баланс; Play Mode не проверен | [Соты](../../../symbiosis-backend/docs/systems/hive-services.md), [служба и быт](../../../symbiosis-backend/docs/systems/profession-duty.md), [сектор 12](../sectors/12-residential-zone.md) | U `DLWCrewTavernRuntime.cs`, `DLWResidentialHiveRuntime.cs`, `DLWProfessionDutyRuntime.cs`; B `hive-services.js`, `crew-tavern-services.js`, `profession-duty.js` |
| M07 Общение и отношения | Backend/Unity LOCAL 2026-09-14: world NPC имеют постоянную identity, личность, память, отдельную репутацию с игроком и направленные NPC↔NPC отношения. Дружба требует score60 и8 встреч; talk проверяет физическое тело, сектор и дистанцию900. Старое общение персонажей рода сохраняется отдельно | [персонажи рода](../../../symbiosis-backend/docs/systems/character-social.md), [мировые NPC](../../../symbiosis-backend/docs/systems/world-npc-social-agency.md) | U `DLWWorldNpcSocialService.cs`, `DLWWorldInteractionRuntime.cs`, `DLWInteractionWindowRuntime.cs`; B `world-npc-social.js`, `character-social.js`, `imperial-residency.js` |
| M08 Обучение и профессии | Backend LIVE / Unity LOCAL, покрытие 64/64: все навыки имеют physical provider и server-authoritative practice; unlocked, XP и мастерство различаются. Пять forbidden actions жёстко изолированы у `AntNestForbiddenConclave`36 и сохраняют contained artifact плюс exposure | [Профессии](../../../symbiosis-backend/docs/systems/character-professions.md), [запретные школы](../../../symbiosis-backend/docs/systems/profession-forbidden.md), [Арканум и техномагия](../../../symbiosis-backend/docs/systems/profession-arcanum-synthesis.md), [служба и быт](../../../symbiosis-backend/docs/systems/profession-duty.md), [Белый Круг](../../../symbiosis-backend/docs/systems/profession-white-circle.md), [провайдеры](../../../symbiosis-backend/docs/systems/profession-provider-registry.md) | U `DLWProfessionsPanel.cs`, `DLWForbiddenProfessionRuntime.cs`, `DLWArcanumSynthesisProfessionRuntime.cs`, `DLWProfessionDutyRuntime.cs`, `DLWWhiteCircleProfessionRuntime.cs`; B `character-professions.js`, `profession-forbidden.js`, `profession-arcanum-synthesis.js`, `profession-duty.js`, `profession-white-circle.js`, `profession-rules.json` |
| M09 Добыча и сбор | Основа: станции 16/31/33, допуски, длительные задания, личный склад. Навык/эффективность влияют на цикл | [Руда](../../../symbiosis-backend/docs/systems/ore-stations.md), [лёд](../../../symbiosis-backend/docs/systems/ice-mining-jobs.md), [аграрий](../../../symbiosis-backend/docs/systems/agrarian-stations.md) | U `DLWIceStationWindow.cs`; B `ice-mining-jobs.js`, `ice-station-storage.js`, отраслевые конфиги/квесты |

2026-09-12: M08/M09 backend LIVE / Unity UI LOCAL — справочная шкала0–100
с10 диапазонами объектов и всеми94 элементами опубликована через endpoint с
обязательной игровой сессией. Связь sector→element не публикуется; игрок должен
найти и изучить тело. Это план допусков: backend XP, unlocked, trainingCeiling10,
добыча и переработка не менялись. APK и Google Play не менялись.
[Контракт шкалы](mining-element-progression-2026-09-12.md).
| M10 Геология | Основа: обучение, физический геосканер, разведка и исследования; прибор и навык проверяются раздельно | [Геология](../../../symbiosis-backend/docs/systems/geology.md), [предмет](../../../symbiosis-backend/docs/memory/geoscanner-inventory-2026-09-11.md) | U `DLWGeologyRuntime.cs`, `DLWPersonalItemPresentation.cs`; B `geology.js`, `geoscanner-item.js` |
| M11 Рабочие контракты | Основа: добыча, доставка, патруль, квалификация и выплаты; исполнитель сохраняется при смене управления. 2026-09-13 LOCAL: уникально оплаченные mining/delivery cycles дают `work-organization`, успешный patrol handover — `command`, `defense`, `tactics`; отмена и нулевой цикл исключены | [Служба и быт](../../../symbiosis-backend/docs/systems/profession-duty.md), [Бюро труда](../sectors/12-residential-zone.md), [гарнизон](../sectors/23-imperial-garrison.md), [рабочие корабли](../sectors/11-craftsmen-shipyards.md) | U `DLWImperialWorkContractsRuntime.cs`, `DLWProfessionDutyRuntime.cs`; B `imperial-residency.js`, `profession-duty.js` |
| M12 Торговля и перевозки | Backend LIVE 2026-09-13: независимый «Вольный Меридиан», станции32/36, восемь persistent-ковчегов, двусторонний зигзаг на28 локаций, минутные остановки, билеты, репутация рода, buy/sell четырёх физических ресурсов, аренда складов, cargo delivery со страхованием и серверный торговый диспетчер с закрытой SOL-казной. Каждый ковчег несёт четыре persistent-катера «Эгида Меридиана»; всего32, сопровождение в transit и server incident interception. Backend LOCAL 2026-09-14: W Муравейника объявлен физической barter-валютой; прямой Empire↔AntNest trade запрещён, atomic W↔goods проходит только через stock Меридиана. Unity LOCAL 2026-09-14: станционные вкладки торговли, склада/груза и собеседника; Лиара Восс и Тарек Ном; рабочие серверные операции и портреты с обрезкой внутри рамки. Маршрутные звёзды/связи зелёные. | [Вольный Меридиан](free-meridian-caravan-line-2026-09-13.md), [монопольная взаимозависимость](../../../symbiosis-backend/docs/systems/monopoly-interdependence.md), [билеты](../../../symbiosis-backend/docs/systems/free-meridian-passengers.md), [репутация](../../../symbiosis-backend/docs/systems/free-meridian-reputation.md), [торговля](../../../symbiosis-backend/docs/systems/free-meridian-trade.md), [логистика](../../../symbiosis-backend/docs/systems/free-meridian-storage-shipments.md), [диспетчер](../../../symbiosis-backend/docs/systems/free-meridian-market-dispatcher.md), [охрана](../../../symbiosis-backend/docs/systems/free-meridian-escort-wing.md) | U `DLWFreeMeridianRuntime.cs`, `DLWFreeMeridianLogisticsService.cs`, `DLWMarketRuntime.cs`; B `free-meridian-caravan-line.js`, `free-meridian-passengers.js`, `free-meridian-reputation.js`, `free-meridian-trade.js`, `free-meridian-storage.js`, `free-meridian-shipments.js`, `free-meridian-market-dispatcher.js`, `monopoly-interdependence.js`, `free-meridian-escort-wing.js`, `dynasty-world.js` |
| M13 Переработка и производство | Частично: мировые заводы, рецепты, очереди и склады сохранены. 2026-09-13 LOCAL добавлены отдельные личные work orders девяти навыков; они не выдают XP автоматическим фабрикам/NPC и не означают владение бизнесом | [Заказы](../../../symbiosis-backend/docs/systems/profession-work-orders.md), [Верфи](../sectors/11-craftsmen-shipyards.md), [Техфордж](../sectors/26-imperial-techforge.md) | U `DLWProfessionWorkOrdersRuntime.cs`, `DLWResourceProductionRuntime.cs`, `DLWCraftsmenProduction.cs`; B `profession-work-orders.js`, `dynasty-world.js` |
| M14 Гражданство и родовые права | Основа: условия статуса, дополнительное место в Сотах, гражданская капсула, Доля Единства. Политическое управление не следует из гражданства автоматически | [Жилая зона](../sectors/12-residential-zone.md) | B `imperial-residency.js`; соответствующие U runtime по карточке |
| M15 Сфера Эха | Основа отдельной ветви: предмет, запись/привязка якоря, заряд, подготовка, отмена и завершение перехода | [Арканум](../sectors/08-academies.md) | U `DLWEchoPortalVisualRuntime.cs`; B `dynasty-world.js`, маршруты `echo-sphere` |
| M16 Бой и потеря | Основа Пустоши: серверный бой и безвозвратная потеря корабля. Боевой XP — отдельная интеграция профессий | [Пустошь](../sectors/wasteland.md) | U `DLWFishNetWastelandRuntime.cs`; B `dynasty-world.js`, `profession-rules.json` |
| M17 NPC мира | Backend/Unity LOCAL 2026-09-14: к ролевым патрулям/конвоям добавлены постоянные личности. Нира Касс сохраняется между Nd-челноком и капсулой, разговаривает только у реального тела, помнит Орена и при угрозе сама запрашивает escort в пределах rank/scope. Решение не создаёт исход и не даёт власть над чужим активом | [агентность](../../../symbiosis-backend/docs/systems/world-npc-social-agency.md), [Гарнизон](../sectors/23-imperial-garrison.md) | U `DLWWorldNpcSocialService.cs`, `DLWOnlineWorldRuntime.cs`; B `world-npc-social.js`, `world-npc-decision-engine.js`, `world-npc-agent-progression.js`, `dynasty-world.js` |
| M18 Размещение аванпостов | LOCAL: размещение может быть legacy либо этапом persistent-проекта Управления35. Проект проверяет design/supply, связывает реальный outpost и требует приёмку собственного исправного объекта рядом; полноценное управление поселением остаётся отдельной задачей | [Строительство](../../../symbiosis-backend/docs/systems/profession-construction.md) | U `DLWProfessionConstructionRuntime.cs`, `DLWPlayerOutpostInteractionRuntime.cs`; B `profession-construction.js`, `dynasty-world.js` |
| M19 Квесты и взаимодействия | Основа: диалоги обучения, этапы/награды, журнал, действия при подлёте. Отмена поддерживается по конкретному типу задания | [Журнал](quest-journal.md), [действия](../ui/object-actions-2026-09-09.md) | U `DLWIceTrainingService.cs`, `DLWOreTrainingService.cs`, `DLWAgrarianTrainingService.cs`; B профильные `*-training-quests.js` |
| M20 HUD и быстрый доступ | 36 сохраняемых позиций, выбор персонажа, ссылки на предметы и навыки. 2026-11-15: первый вход нового персонажа запускает локализованный ролик с голосом выбранного проводника. Досмотр один раз даёт 100 SOL, пропуск фиксируется без выплаты. Связи M19 (практика после ролика), M12 (кошелёк и личные средства) | [36 слотов](../../../symbiosis-backend/docs/memory/character-quickslots-36-2026-09-10.md), [контракт и проверки](../../../symbiosis-backend/docs/memory/interface-tutorial-2026-11-15.md) | U `DLWCharacterQuickSlotsRuntime.cs`, `DLWCollapsibleHudColumns.cs`, `DLWInterfaceTutorialVideo.cs`; B `imperial-residency.js` |
| M21 Лор и фракции | Backend/Unity LOCAL 2026-09-15: архив содержит пять статей и гербов; `black_orbit` действует как семь независимых рейдерских союзов, `solar_vector` — как имперская организация. Их первый конфликт имеет физические рейды, отношения и PH5-A doctrine intent; лицензии игрока и награды за контракты ещё не реализованы | [Архив](../sectors/02-roots-of-memory.md), [контракт](black-orbit-solar-vector-2026-09-14.md), [backend](../../../symbiosis-backend/docs/systems/black-orbit-solar-vector.md) | U `DynastyLegacyDistrictRuntime.cs`, Resources/Heraldry; B `black-orbit-solar-vector.js`, `black-orbit-vector-agency.js`, `world-faction-agency.js` |
| M22 Самостоятельный уход | Backend live 2026-09-11: постоянный режим по персонажу, worker 10 с, план услуг ниже 60 до 80, полёт и observer. Зависит от M01–M06, M14, M20; исключает конфликтующие занятия M07/M09/M11 | [Контракт](../../../symbiosis-backend/docs/systems/character-selfcare.md) | U `DLWCharacterSelfCareService.cs`, `DLWCharacterSwitcherRuntime.cs`; B `character-selfcare.js`, `imperial-residency.js`, `dynasty-world.js` |
| M23 Журнал рода | Backend live 2026-09-11: серверная история квитанций M06/M07/M11/M22 с UTC и расходами. Не полный аудит мира | [Контракт](../../../symbiosis-backend/docs/systems/lineage-activity-log.md) | U `DLWLineageAchievementsRuntime.cs`; B `lineage-activity-log.js` |
| M24 Черты персонажа | Backend live 2026-09-11: 14 черт, по3 из разных групп; постоянное серверное хранение. Связи M03→M24→M05/M06/M07/M09/M11/M22 | [Контракт](../../../symbiosis-backend/docs/systems/character-traits.md) | U `DLWCharacterTraitsService.cs`, `DLWCharacterSwitcherRuntime.cs`; B `character-traits.js` и потребители по контракту |
| M28 Личная экономика | LOCAL 2026-09-12: полноэкранный кошелёк, баланс с milliSOL, подтверждённые доходы/расходы за30 дней, payroll и последние операции. Исправлена типографика и состояния ошибок. Live summary проверен:404, точечный деплой требует отдельного подтверждения разрешений. Read-only представление M03/M06/M09/M11/M12/M23; казна династии отдельно | [Окно экономики](../ui/imperial-economy-window-2026-09-12.md), [ledger](../../../symbiosis-backend/docs/systems/lineage-activity-log.md) | U `DLWMerchantFactionRuntime.cs`; B `lineage-activity-log.js` |
| M29 Стили управления | LOCAL 2026-09-13: вкладка «Управление» в «Корабль и системы → Другое»; прямое следование, движение по нажатию и два переставляемых джойстика. Левый/правый роли movement/fire меняются местами; ввод сохраняет существующие server-authoritative flight/fire контуры | [Контракт UI](../ui/dlw-control-styles-2026-09-13.md) | U `AppSettings.cs`, `DLWControlSettingsRuntime.cs`, `DLWSlumsRuntime.cs`, `DLWPlayerCombatRuntime.cs`; B без изменений |
| M30 Стратегические ресурсы фракций | LOCAL 2026-09-14: `tungsten_ore` Муравейника36 поступает только от двух физических «Костегрызов»142/143, без пассивного mint; W — стратегический резерв и barter-валюта. Имперский `neodymium_concentrate` и high-tech — встречная монополия. Обе зависимости broker-only через M12, без прямой торговли фракций | [W](../../../symbiosis-backend/docs/systems/ant-nest-strategic-storage.md), [Nd](../../../symbiosis-backend/docs/systems/imperial-neodymium.md), [взаимозависимость](../../../symbiosis-backend/docs/systems/monopoly-interdependence.md), [сектор36](../sectors/36-ant-nest.md) | U `DLWAntNestRuntime.cs`; B `ant-nest-strategic-storage.js`, `ant-nest-tungsten-extraction.js`, `monopoly-interdependence.js`, `dynasty-world.js` |
| M31 Гражданское снабжение Муравейника | Backend LIVE / Unity source LOCAL 2026-09-13:720 жителей, физические линии пищи/воды/аммиачного топлива, положительный почасовой резерв, герметичная трапезная с реальным расходом пищи, серверное жильё на1200 мест, космопорт/ремонт/энергия/лазарет/утилизация и семь рабочих кораблей. LOCAL policy 2026-09-14 запрещает собственное производство товаров: допустимы только W и жизненные ресурсы; Nd, мехатроника, ремонт и лекарства импортируются за W. Backend LOCAL 2026-09-17: signed ammonia и water output физически ходят143→36→142 и142→36→143 за W+grid energy; load/unload receipts, reciprocal reserve, local-first planner и запрет retroactive batches закрыты PH5-AB26CE. Backend/Unity LOCAL 2026-09-14: автономный «Панцирник · 3601» добавлен в fleet state и получает собственный ImageGen sprite; Кузня Сброшенного Панциря также получила отдельный прозрачный визуал. Для долгосрочных T5 «Страж Завета» и T6 «Ковчег Неугасимых» созданы прозрачные blueprint sprites, но spawn/runtime остаются запрещены до завершения производства. Верфь принимает14 физических позиций BOM и строит T5 пятью стадиями за21 игровой день. Потеря не оживляет старый корпус: расследование+crew recovery открывают новое поколение со свежими BOM/ritual/energy/needs/stage receipts и уникальным combat ID; реальный южный патруль обязателен для выхода во время escort policy. | [контракт](../../../symbiosis-backend/docs/systems/ant-nest-civic-sustainment.md), [доктрина флота](../../../symbiosis-backend/docs/systems/eternal-shadows-fleet-doctrine.md), [верфь](../../../symbiosis-backend/docs/systems/eternal-shadows-covenant-shipyard.md), [операции](../../../symbiosis-backend/docs/systems/eternal-shadows-guardian-operations.md), [переработчик](../../../symbiosis-backend/docs/systems/eternal-shadows-universal-reclaimer.md), [арт переработчика и верфи](../art/eternal-shadows-reclaimer-2026-09-14.md), [арт T5/T6](../art/eternal-shadows-apex-fleet-2026-09-14.md), [монопольный обмен](../../../symbiosis-backend/docs/systems/monopoly-interdependence.md), [LIVE-итог](../../../symbiosis-backend/docs/memory/ant-nest-civic-sustainment-live-2026-09-13.md), [сектор36](../sectors/36-ant-nest.md) | U `DLWAntNestRuntime.cs`, `DLWAntNestSustainmentRuntime.cs`; B `ant-nest-civic-sustainment.js`, `ant-nest-civic-input-logistics.js`, `eternal-shadows-mainline-demand-planner.js`, `monopoly-interdependence.js`, `eternal-shadows-fleet.js`, `eternal-shadows-fleet-doctrine.js`, `eternal-shadows-reclaimer-collector.js`, `eternal-shadows-covenant-shipyard.js`, `eternal-shadows-guardian-operations.js`, `dynasty-world.js` |
| M32 Промышленная экономика и судостроение | Backend LOCAL / Unity LOCAL 2026-09-15: единый catalog `resource → material → component → module → product`, lot/provenance ledger и автономный planner Империи. Чистый world bootstrap один раз создаёт и системно активирует persistent state; существующая operator pause сохраняется. Единственный `advanceResourceWorld` scheduler имеет in-flight guard и атомарно ведёт civilization→commerce→projection→incidents. Слабый старт: T0, пустые склады, без боевого флота, один extraction ship; T1/T2/T3 только после30/120/300 restoration ticks, T4–T6 evidence-gated. Runtime-каталог содержит249 исполняемых рецептов и пути для118/118 элементов, включая physical gas-clathrate→fuel refining. Все комплексы имеют локальный склад и receiver-owned transport; потеря даёт wreck и physical escape pod. T2+ зависят от broker-only W и имперской Nd; exact W/Nd lots меняют владельцев через trusted Meridian receipt без SOL, резерв Муравейника10 W сохраняется. Full LOCAL regression восстанавливает50→84 identities через17 конвоев, обучает finite workers, физически исследует T4/T5/T6 за3/7/21 суток, строит и размещает пять корпусов с armament, ordered propulsion и60 unique crew. Population/reserve pressure формирует persisted план1/2/3 civic shifts; фактические jobs ограничены local lots, finite workforce, energy, time и транспортом. Перед Ark три модернизации поднимают infrastructure0,80→0,95, reserve window расходует сутки нужд84 жителей, а treasury escrow списывает1 000 000 из1 250 000 SOL только под canonical project. Ledger держит256 hot receipts и persistent cold replay archive. Unity read-only UI показывает finite population, fleet goals/commissioning/stationing, research и Ark escrow. Live не развёрнут; следующие границы — physical civic capacity expansion, Play Mode/runtime QA, post-archive performance audit и глубокие боевые реакции. | [план](dlw-industrial-economy-plan-2026-09-14.md), [матрица](dlw-production-capability-matrix-2026-09-14.md), [backend foundation](../../../symbiosis-backend/docs/systems/industrial-catalog-p0.md), [симуляция](../../../symbiosis-backend/docs/systems/dynasty-industrial-chain-simulation.md), [тяга](../../../symbiosis-backend/docs/systems/ship-propulsion-energy-ladder.md), [autonomous pilot](../../../symbiosis-backend/docs/systems/imperial-industrial-civilization.md), [bootstrap](../../../symbiosis-backend/docs/memory/imperial-world-scheduler-bootstrap-client-projection-local-2026-09-14.md), [W-курьер](../../../symbiosis-backend/docs/systems/eternal-shadows-w-payment-courier.md), [магистраль](../../../symbiosis-backend/docs/systems/free-meridian-eternal-shadows-mainline-freight.md) | U `DLWIndustrialCatalog.cs`, `DLWIndustrialBlueprintPreview.cs`, `DLWMilitaryShipyardRuntime.cs`, `DLWImperialIndustryRuntime.cs`, `DLWShipWreckRuntime.cs`, `DLWImperialEscapePodRuntime.cs`, `DLWAntNestRuntime.cs`; B `industrial-catalog.js`, `industrial-lot-ledger.js`, `imperial-industrial-civilization.js`, `imperial-adaptive-civic-production.js`, `free-meridian-station-32-lot-ledger.js`, `eternal-shadows-w-payment-courier.js`, `eternal-shadows-industrial-procurement.js`, `dynasty-world.js` |
| M32F Долгосрочная доктрина Имперского флота | Backend LOCAL 2026-09-16: persistent очередь требует построить, вооружить, укомплектовать и разместить по одному уникальному cruiser23, battleship15, dreadnought17, titan4 и Ark37. После BOM корпус остаётся на верфи4: exact armament lots списываются через timed install, propulsion ставится соседними ступенями T0→целевой с module lots, затем из конечного identity registry обучается уникальный fit-for-duty NPC-roster с капитаном и расходом food/water/oxygen/hygiene. Только commissioned корпус получает stationing: persisted cursor проходит по одному mutual edge за900с, меняет exact sector и пишет hop receipt; assignment возникает лишь в последнем узле. Injury экипажа удерживает hull в waypoint, death требует finite replacement. Pure evaluator остаётся mutationAuthorized=false и проверяет receipts runtime. Флоту нужно60 мест;12 из84 восстановленных жителей учитываются как промышленники/экипаж добытчика,12 остаются резервом. При стартовых50 полностью готовы первые три экипажа, Titan14/16 и Ark0/20;17 физических рейсов из криоархива возвращают ещё34 гражданина и открывают остальные места. Четыре отдельные genome identities могут позднее поднять население до88. Live отсутствует. | [доктрина](../../../symbiosis-backend/docs/systems/imperial-fleet-doctrine.md), [stationing PH5-AB26V](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-capital-fleet-hop-stationing-clinical-hold-ph5ab26v-2026-09-16.md), [commissioning](../../../symbiosis-backend/docs/memory/imperial-fleet-commissioning-local-2026-09-14.md), [finite roster](../../../symbiosis-backend/docs/systems/imperial-population-identity-registry.md), [сектора](../sectors/README.md) | B `imperial-industrial-civilization.js`, `imperial-resident-clinical-care.js`, `imperial-fleet-doctrine.data.json`, `imperial-fleet-doctrine.js`, `imperial-industrial-world-bridge.js`; tests `imperial-industrial-civilization.test.js`, `imperial-resident-clinical-care.test.js`, `imperial-population-restoration-simulation.test.js`, `imperial-fleet-doctrine.test.js` |
| M32C Физическая торговля и казна Империи | Backend LOCAL 2026-09-14: exact Nd lots сверх резерва16 передаются в co-located export storage3, существующий shuttle физически забирает до24 единиц и оплачивает их со станции32 на канонический account `empire`. `budgetSol` только отражает этот счёт. Потеря shuttle сохраняет Nd во wreck без refund; overdue расследует один физический фрегат, а последующие рейсы6ч требуют один общий конечный escort и остаются у причала без покупки, если он занят. Новый G2 строится12ч только после receiver-owned доставки и расхода4 типов BOM на верфи4, двух квалифицированных NPC,18 энергии и перевода12 000 SOL; G1 не воскресает. Ковчег требует atomic escrow 1 000 000 SOL и funded/spent receipt; same-tick replay не дублирует товар, SOL или резерв. Live отсутствует. | [торговый контракт](../../../symbiosis-backend/docs/memory/imperial-physical-commerce-treasury-local-2026-09-14.md), [инциденты и G2](../../../symbiosis-backend/docs/memory/imperial-brokered-transport-incident-response-local-2026-09-14.md), [промышленность](../../../symbiosis-backend/docs/systems/imperial-industrial-civilization.md) | B `imperial-industrial-commerce-bridge.js`, `free-meridian-imperial-procurement-shuttle.js`, `imperial-brokered-transport-incident-response.js`, `imperial-industrial-civilization.js`, `imperial-industrial-world-bridge.js`, `dynasty-world.js`; tests `imperial-industrial-commerce-bridge.test.js`, `free-meridian-imperial-procurement-shuttle.test.js`, `imperial-brokered-transport-incident-response.test.js` |
| M33 Субъектность и управление цивилизаций | Backend LOCAL PH4-D 2026-09-15: Империя имеет ранговый первый состав от Темпориана Аргемира; Союз Теней — пять мест Совета, quorum3, стратегические4/5 и не голосующего Хранителя. Империя, Инквизиция, Хранители Чистоты, Союз, Муравейник и Меридиан имеют разные doctrine rules. Теневой executor проводит отдельное шестичасовое решение3/5 по exact policy/job/slot/identity/post/workforce evidence/manifest до housing/tender/W; finite planner последовательно закрывает biotechnology/energy/medicine/processing/logistics. Имперский executor требует четырёхчасовых подтверждений директора логистики, главы Академии и канцлера по exact workforce job/slot/identity/manifest/post до job/transport/energy/housing; assignment receipt закрывает mandate. Его finite planner выбирает один реальный дефицит из logistics/medicine/energy/materials, учитывает trainable residents и committed posts и замораживает evidence/post в job. Инквизиция не выносит магический приговор без evidence+Keeper verdict. Неизвестный online contact не показывает игрок/NPC до evidence; реальный combat receipt накапливает четыре оси отношения целевой фракции | [NPC](../../../symbiosis-backend/docs/systems/world-npc-social-agency.md), [фракции](../../../symbiosis-backend/docs/systems/world-faction-agency.md), [Solaris growth](../../../symbiosis-backend/docs/systems/imperial-population-growth.md), [Shadow growth](../../../symbiosis-backend/docs/systems/eternal-shadows-population-growth.md), [реакция](../../../symbiosis-backend/docs/systems/world-contact-and-faction-response.md), [Муравейник](../sectors/36-ant-nest.md) | U `DLWOnlineWorldRuntime.cs`; B `world-npc-governance.js`, `world-faction-agency.js`, `imperial-growth-authority.js`, `imperial-workforce-growth-planner.js`, `imperial-population-growth.js`, `eternal-shadows-growth-council.js`, `eternal-shadows-workforce-growth-planner.js`, `eternal-shadows-population-growth.js`, `world-faction-player-response.js`, `world-npc-decision-engine.js`, `world-npc-agent-progression.js`, `dynasty-world.js` |
| M34 Конфликт внешних маршрутов | Backend/Unity LOCAL 2026-09-14: `black_orbit` — семь самостоятельных союзов, семь начальных кораблей/капитанов и физический цикл рейда102↔115. `solar_vector` — четыре конечных имперских корабля/капитана в114, только server-confirmed mandate и физический перехват114↔115. Один конечный NPC-конвой несёт50 provenance units; loot transfer и recovery сохраняют сумму. Возвращённая добыча разгружается в семь независимых union stashes. Каждый имеет механика48 и одного конечного reserve captain; T1 строится6ч только после расхода40 metal concentrate +12 mechatronic kits +20 energy cells +10 fuel gas и получает уникальный commissioning receipt. Отражённый налёт необратимо оставляет один реальный hull с health0 и conserved cargo wreck; тот же капитан физически возвращается115→102 в отдельной капсуле. Только после его возврата повторный полный расход и6ч создают новый replacement ID, старый корпус не воскресает. Через30с wreck входит в существующую профессию salvage: server reservation, range/TTL/capacity checks, exact pickup, partial remainder, debrief evidence и один black_orbit standing receipt. Rescue-профессионал на исправном грузовом корабле может зарезервировать капсулу и физически буксировать её по server presence:102 возвращает капитана и открывает replacement,114 передаёт его Vector и сохраняет потерю. XP и противоположная standing выдаются только при прибытии;10 минут офлайна освобождают tow и возвращают капсуле автономный маршрут. Сырой первый груз не запускает производство. Player ship, ownerUserId, немаркированный риск и личный offline inventory исключены. Live/APK не изменены; полный player-driven бой, абордаж, ложные маяки, лицензии и уничтожение буксируемой капсулы остаются будущими срезами | [контракт](black-orbit-solar-vector-2026-09-14.md), [сектор115](../sectors/115-outer-sector.md), [backend](../../../symbiosis-backend/docs/systems/black-orbit-solar-vector.md) | U `DLWBlackOrbitSolarVectorRuntime.cs`, `DLWOnlineWorldRuntime.cs`, `DLWShipWreckRuntime.cs`; B `black-orbit-solar-vector.js`, `black-orbit-solar-vector.data.json`, `profession-rescue-salvage.js`, `world-faction-player-response.js`, `dynasty-world.js` |
| M35 Здоровье, тело-капсула и воспроизводство NPC | Backend LOCAL PH4-E / Unity LOCAL PH3 2026-09-15: единый personal health/event ledger отделён от hull; 0 HP означает unconscious до подтверждённой смерти, капсула — космическое тело той же identity. Solaris имеет четыре unique genome slot: logistics20, medicine30, energy45 и materials45; четыре physical cycle дают population50→54 и не создают пятого NPC. Союз Теней имеет пять dormant-slot: biotechnology20, energy40, medicine40, processing35 и logistics35. Каждый проходит отдельное решение3/5, конечный tender,6 W, жизненные запасы, ritual lots,26 суток,1200 Power Heart energy, специалистов, жильё и койку. Сквозной прогон расходует30 W/6000 energy, даёт population720→725 и останавливается без шестого NPC; persistent health rollover доказан для первых двух. PH4-E связывает exact живой fit-for-duty post с комплексом: Bioark -5% будущего времени, Power Heart120→126 на physical fuel, Лазарет40→42, Переработчик92→93% массы, Якорная8→9; baseline staff и реальные входы обязательны. Срочная медицина не блокируется0 SOL или долгом; физические лекарства и койка обязательны. Spawn, неизвестный ID, мгновенный мастер и бесплатный respawn запрещены | [технический план](dlw-population-health-growth-plan-2026-09-14.md), [Solaris PH4-C](../../../symbiosis-backend/docs/systems/imperial-population-growth.md), [Shadows PH4-E](../../../symbiosis-backend/docs/systems/eternal-shadows-population-growth.md), [agency](../../../symbiosis-backend/docs/systems/world-faction-agency.md), [population registry](../../../symbiosis-backend/docs/systems/imperial-population-identity-registry.md), [ritual industry](../../../symbiosis-backend/docs/systems/eternal-shadows-ritual-industry.md) | U `DLWImperialIndustryRuntime.cs`, `DLWAntNestRuntime.cs`; B `character-health-ledger.js`, `character-capsule-classes.data.json`, `imperial-growth-authority.js`, `imperial-workforce-growth-planner.js`, `imperial-population-growth.js`, `imperial-resident-clinical-care.js`, `eternal-shadows-growth-council.js`, `eternal-shadows-workforce-growth-planner.js`, `eternal-shadows-growth-capacity.js`, `eternal-shadows-population-growth.js`, `ant-nest-civic-population-registry.js`, `eternal-shadows-ritual-industry.js`, `eternal-shadows-power-grid.js`, `eternal-shadows-reclaimer.js` |

Дополнение M12/M16/M17/M32/M33, 2026-09-15, Backend LOCAL PH5-B: оба имперских
`convoy_lost` контура фиксируют telemetry/overdue без движения военного актива. Exact
intent Маршала связывает incident, transport kind, entity, mission/journey, route,
sector, expected return и существующий investigator. Осмотр закрывает outcome receipt;
только authority-linked security policy резервирует общий finite escort. Подложная
policy не даёт охрану, решение не mint/refund cargo, SOL, crew или replacement.

Дополнение M33/M34, 2026-09-15, Backend LOCAL PH5-A: перед `openRaid` три капитана
трёх союзов Чёрной Орбиты подписывают exact intent, фиксирующий physical target,
manifest/cargo hash, risk zone, route и конечные hull ID. После server-confirmed
hostility Вектор формирует отдельный intent на exact raid и два исправных корпуса.
Изменение evidence аннулирует старое решение; только physical return закрывает intent
execution receipt. Player/offline cargo и neutral target не могут пройти gate.

Дополнение M35/M12/M13/M17/M32, 2026-09-15, Backend LOCAL PH4-F: четыре соларских
growth assignment перестали быть декоративными. Exact slot/identity/job/post/receipt,
профессия и health≥50% включают ограниченный эффект своего объекта: -5% к следующим
стадиям транспорта Центрального склада, supplied treatment7200→6840 в лазарете и
-5% к новым jobs точных заводов энергоклеток и кварцевого стекла. Уже идущий deadline,
маршрут, cargo/lots, recipe inputs, energy и output не переписываются. Forged/unfit
assignment даёт ноль, public evidence содержит агрегат без character ID.

Дополнение M35, 2026-09-15, Backend/Unity LOCAL PH1A: четыре NPC escape-линии получили
server-owned combat ID и применяют HP bonus, resistance и speed server-catalog.
Удар расходует защиту формы, затем personal HP той же identity; 0 HP оставляет NPC
`unconscious` в `disabled_awaiting_rescue`, а смерть требует следующего подтверждённого
сервером удара. Shadow `crewRoster` мигрируется целиком. Индивидуализация legacy group
capsules, подробный Unity health UI, live и APK остаются впереди.
Unity registries уже связывают каждую physical view с её snapshot combat ID/HP через
общий `DLWImperialExpeditionCombatEntity`; старый hardcoded ID Меридиана не используется.
B `character-health-ledger.js`, `character-capsule-classes.data.json`, четыре faction
escape/operations service и общий `dynasty-world.js` combat path.

Дополнение M35, 2026-09-15, Backend/Unity LOCAL PH1B-1: обездвиженная имперская
капсула создаёт persistent rescue operation. Один конечный восстановленный челнок и
существующий врач резервируются, идут по физическому графу, закрепляют и буксируют ту
же капсулу в новый медицинский док4. Пять exact supply lots доставляются
receiver-owned транспортами и списываются один раз; затем идут2 часа лечения и
health-ledger medical clearance. При исчезновении цели челнок возвращается пустым по
маршруту; replay, чужие lot и смена embodiment не создают лечение, ресурс, NPC или
новый hull. Установленные улучшения капсулы сохраняются. B
`character-capsule-rescue-treatment.js`, `character-health-ledger.js`,
`imperial-industrial-logistics.js`, `imperial-crew-escape.js`; U
`DynastyLegacyDistrictRuntime.cs`, `DLWOnlineWorldRuntime.cs`,
`DLWFuelDistributionRuntime.cs`.

Дополнение M35/M32, 2026-09-15, Backend/Unity LOCAL PH1B-2: раз в10 промышленных
тиков exact physical shortage еды, воды, кислорода, медицины, гигиены и обслуживания
жилья создаёт persistent assessment со снимком finite resident NPC. Единственный world
transaction после identity sync дробно накапливает вред по `NPC + need` и выпускает
deterministic immutable `need_decay` только при достижении целого HP. Cryo/deceased
исключены;0 HP остаётся unconscious; restart/replay не дублируют вред, а наличие supply
не лечит бесплатно. Unity read-only окно3/37 показывает агрегированную сводку без
per-NPC HP и exposure. Developer tick вызывает тот же bridge внутри своей транзакции.
B `imperial-population-needs-health.js`, `imperial-industrial-civilization.js`,
`character-health-ledger.js`, `dynasty-world.js`; U `DLWImperialIndustryRuntime.cs`;
[контракт](../../../symbiosis-backend/docs/systems/imperial-population-needs-health.md).

Дополнение M35/M32, 2026-09-15, Backend/Unity LOCAL PH1B-3: обычный раненый resident
резервирует медика и единственный клинический транспорт4002, физически проходит
4→11→3→11→4, занимает койку общего authoritative ledger на40 мест и только после
расхода пяти exact lots и2 часов получает immutable treatment. Лазарет имеет отдельный
склад и автоматически закупает minimum→target по server price с физической доставкой.
Казна не уходит ниже0: недостаток оплаты становится государственным медицинским долгом
и не является причиной отказа; отсутствующие служебные rows счетов восстанавливаются
с0 SOL без mint; будущий доход гасит долг receipt-ами с резервом100 SOL,
но отсутствие вещества остаётся blocker. Подтверждённая
смерть освобождает койку/персонал и не создаёт recovery; public DTO скрывает identity/HP.
B `imperial-resident-clinical-care.js`, `imperial-medical-bed-ledger.js`,
`character-capsule-rescue-treatment.js`, `dynasty-world.js`; U
`DLWImperialIndustryRuntime.cs`, `DLWOnlineWorldRuntime.cs`,
`DLWFuelDistributionRuntime.cs`; [контракт](../../../symbiosis-backend/docs/systems/imperial-resident-clinical-care.md).

Дополнение M35/M32, 2026-09-15, Backend LOCAL: капсульный приёмный док использует тот
же гарантированный медицинский finance ledger. Каждый exact supply request связан с
market receipt, физическим source/destination и receiver-owned transport mission.
При0 SOL вся неоплаченная сумма становится медицинским долгом; replay не начисляет её
дважды. При отсутствии physical lot не создаются ни долг, ни товар — лечение ждёт
реального производства/импорта. B `imperial-medical-finance.js`,
`character-capsule-rescue-treatment.js`; [контракт](../../../symbiosis-backend/docs/systems/character-capsule-rescue-treatment.md).

Дополнение M32/M32F, 2026-09-14: population cohort теперь подкреплён конечным
`ImperialPopulationIdentityRegistry` на80 записей:50 resident и30 cryo. Полный прогон
15 конвоев12→26→11→3 завершил50→80 за30,625 игровых суток с exact расходом припасов
и неизменным набором ID. Fleet staffing вычитает12 non-fleet обязанностей и принимает
только resident planned/recovered NPC. B `imperial-industrial-civilization.js`,
`simulate-imperial-population-restoration.js`; [контракт](../../../symbiosis-backend/docs/systems/imperial-population-identity-registry.md).

Дополнение M32F, 2026-09-14: roster теперь проходит atomic
`reserved→committed→evacuating→recovered/deceased` в population assignment ledger.
Receipt хранит authority, goal/generation/order/ship, exact NPC IDs и roster hash.
World ship/capsule переносят эти ссылки; injected survivor отклоняется, casualty
уменьшает living cohort, а G2 берёт только вернувшихся или свободного resident.
Five-roster+G2 прогон сохранил80 identity records и отверг overbook. B
`imperial-population-identity-assignment.js`, `imperial-industrial-civilization.js`,
`imperial-crew-escape.js`, `imperial-industrial-world-bridge.js`;
[контракт](../../../symbiosis-backend/docs/systems/imperial-fleet-population-assignment-ledger.md).

Дополнение M31, 2026-09-14: T6 «Ковчег Неугасимых» получил persistent locked program
и отдельную planned orbital anchorage. Ворота: действующий T5,15 authoritative
технологий,10 persistent мастеров уровня90–100 и физическая стоянка. Затем могут
открыться16 brokered BOM-заявок; план строительства —90 суток и33 400 энергии.
До выполнения ворот procurement/spawn запрещены. B `eternal-shadows-ark-shipyard.js`;
[контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-ark-shipyard.md).

Дополнение M31: T6 Apex Academy закрепляет10 жителей уровня70 и за60 суток производит
15-tech bundle и mastery90–100 через физические W-barter samples, grid energy и
civic-needs receipts. B `eternal-shadows-apex-progression.js`, planner/freight/event
bridge/last-mile; [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-apex-progression.md).

Дополнение M31: отдельная стоянка T6 требует6 W-barter BOM типов,6 persistent
строителей,12 суток,9000 grid energy и civic-needs receipts. Только completion receipt
открывает anchorage gate; B `eternal-shadows-ark-anchorage.js` и общий freight stack.

Дополнение M31: корпус T6 теперь собирается физически.16 W-barter BOM типов проходят
общую магистраль и last-mile, а монтажный корабль забирает у Кузни пять actual produced
ritual lots.10 сертифицированных мастеров выполняют6 стадий за90 суток, потребляя
33 400 grid energy и exact civic needs. Результат — только
`hull_complete_awaiting_crew`; капитан,30 NPC и commissioning ещё обязательны, поэтому
раннего ship/combat spawn нет. B `eternal-shadows-ark-shipyard.js`, planner/freight/
event bridge/last-mile; [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-ark-shipyard.md).

Дополнение M31: после корпуса отдельная cohort из31 finite persistent NPC проходит
пять ступеней подготовки за30 суток/11 000 энергии с exact needs. Капитан обязан иметь
piloting/navigation/command95 и defense90;30 членов экипажа коллективно закрывают шесть
специальностей90–95. Семь эксплуатационных грузов приезжают физически за W. Только их
списание создаёт commissioning receipt, один persistent T6 и occupied berth; Apex-мастера
не переиспользуются. [Ввод в строй](../../../symbiosis-backend/docs/memory/eternal-shadows-ark-commissioning-local-2026-09-14.md).

Дополнение M31: commissioned T6 выполняет12-часовые экспедиции только после физического
списания семи supplies; отдельный тендер поддерживает двухрейсовый запас через W-barter.
Combat loss создаёт wreck и капсулу капитана+30 NPC. Физическое расследование блокирует
free replacement; response+recovery открывают только новый generation-scoped полный
цикл G2 с новыми IDs и receipts. [Операции T6](../../../symbiosis-backend/docs/systems/eternal-shadows-ark-operations.md).

Дополнение 2026-09-11: M22/M23 прошли изолированные серверные проверки; Unity
скомпилирован. Backend опубликован по разрешению пользователя; live-схема и журнал проверены READ ONLY. Визуальная проверка Simulator не выполнена.

## Матрица последствий изменений

Это обязательные кандидаты на проверку, а не разрешение автоматически расширять задачу.
Для каждой связи сначала подтвердить, что изменяемая операция действительно её использует.

| Если меняем | Проверить соседей | Что может нарушиться |
|---|---|---|
| Черты (M24) | M03, M05, M06, M07, M09, M11, M22 | Сохранение набора, принадлежность, совпадение UI/tick, личное направление отношений, старые таймеры, пороги автоухода |
| Самостоятельный уход (M22) | M01–M07, M09, M11, M14, M20, M23 | Занятость, observer при смене персонажа, маршрут, права жилья, списание один раз, отмена на границе прибытия и после оплаты; сохранение режима, ревизии переключателя и повторный выход |
| Квитанции/журнал (M23) | M03, M06, M07, M11, M22 | Изоляция владельцев, достоверные расходы, отменённые события, двойной учёт, стабильные страницы при одинаковом времени |
| Личная экономика (M28) | M03, M06, M09, M11, M12, M23 | Изоляция аккаунта, milliSOL, двойной учёт, знак чистого потока, зарплатный долг без мутации, отделение казны династии, fallback старого backend |
| Стили управления (M29) | M01, M02, M16, M20 | Safe Area, UI/modal blocking, остановка при отпускании, autopilot/docking/observer, смена корабля, серверная коррекция, допустимая цель/дальность/cooldown и отсутствие клиентского урона |
| Допуск или XP (M08) | M02, M09, M10, M11, M15, M16, M18 | Старый прогресс не должен открывать закрытый навык; повтор события не даёт повторный XP; нельзя одинаково закрыть все виды деятельности |
| Скорость/выход добычи (M09) | M05, M08, M11, M12, M13 | Таймер, офлайн восстановление, вместимость, темп продаж и поставок; старые контракты и legacy endpoints |
| Цены/доходы (M12) | M03, M06, M08, M09, M11 | Зарплата, еда, обучение и чистый доход. 25–35% остатка — выбранный ориентир, новые абсолютные цены не внедрены этим документом |
| Потребности/настроение (M05) | M01, M06, M07, M09, M11 | Полёт и труд, неизменность уже запущенного таймера, отсутствие двойного штрафа или выдуманного офлайн расхода |
| Переключение персонажа (M03) | M02, M04, M06–M11, M15, M20 | Чужой поздний ответ, потеря задания/груза, начисление награды не тому исполнителю, неверная камера observer |
| Инвентарь/вместимость (M04) | M02, M09, M10, M12, M15, M20 | Полный инвентарь, повтор награды, перенос прибора, заряд якоря; разделение личных вещей, трюма и станционного склада |
| Станция/координаты/маршрут (M01) | M02, M07, M09–M13, M17, M19 | Дистанция серверного допуска, стыковка, коллизии, сохранённые editor transforms, доки и переходы NPC |
| Новый вид занятия (M06/M07/M11/M19) | Все существующие busy-state и M03 | Несовместимые параллельные действия, восстановление управления, stop/cancel/reconnect, серверный источник времени |
| Корабль/бой (M02/M16) | M01, M04, M08, M11, M15 | Допуск, сохранность припаркованного груза, потеря/восстановление, ограничения конкретного транспорта на переход |
| Рецепт/склад (M13) | M06, M09, M12, M17 | Отрицательные остатки, атомарность расхода/выхода, очередь и поставки NPC; доступность и атомарное списание пайков для таверны и воды для гигиены; автоматический завод не выдаёт персональный XP без исполнителя |
| Стратегический запас фракции (M30) | M01, M09, M12, M13, M17, M21, M31, M32 | Канонический resourceId и монополия, координаты/коллизии, offline catch-up, capacity, отсутствие client mint, W-резерв, atomic W↔goods conservation, broker-only provenance, запрет прямого Empire↔AntNest и остановка имперского BOM без реальной W-поставки |
| Гражданское снабжение (M31) | M01, M03–M06, M12, M13, M17, M21, M30 | Баланс населения, атомарное списание еды, двойная доставка, переполнение, честный внешний углерод, вода для топлива, присутствие у здания, идемпотентность, вместимость жилья и изоляция ресурсов фракций |
| Субъектность фракций (M33) | M07, M12, M16, M17, M21, M30–M32 | Различие доктрин и источников знания, rank/scope, quorum/мандат, назначенный актив, отсутствие mint/spawn, физический контракт и outcome receipt, обучение без автоматического повышения власти |
| Конфликт маршрутов (M34) | M01, M02, M04, M07, M12, M16, M17, M21, M33 | Только взаимный route edge, конечные корабли/капитаны, server mandate, eligibility риска, сохранение cargo, запрет offline theft, возврат и освобождение активов, отсутствие neutral fire/mint/spawn |
| Гражданство/места (M14) | M02, M03, M04 | Повторное начисление места, сохранность найма и припаркованного корабля, правила всего рода |

## Что пока не соединять как готовую механику

- Отношения → брак → дети → старение → наследование: полноценный цикл не подтверждён.
- Завод → собственный семейный бизнес: мировое производство не доказывает владение бизнесом.
- Гражданство → должности → вассалитет → управление Империей: считать будущим расширением,
  пока не найден конкретный реализованный контракт.
- Пять вкладок Арканума → пять полностью работающих магических систем: подтверждена
  отдельная пространственная ветвь, остальные проверять по операциям.
- 16 направлений / 64 навыка → 64 работающих профессии: каталог шире реализации.
- NPC на маршруте → самостоятельное планирование жизни: расписание не доказывает такую систему.

## Использование в /dlw и обновление

**Правило завершения задачи — 2026-09-11:** новая, удалённая или изменённая механика
требует актуализации этой карты в той же задаче. Это закреплено в AGENTS обоих проектов.
Новый самостоятельный цикл получает следующий свободный M-ID; расширение существующего
цикла обновляет его строку. Старые ID не перенумеровывать и не переиспользовать: при
удалении оставить пометку «удалено/заменено» и ссылку на замену или решение.
Добавить входящие/исходящие зависимости, источник реализации, границу готовности,
проверки соседей и дату. Схему менять, если изменилась показанная в ней цепочка.
Чистая смена цвета, текста или иконки без изменения поведения не требует новой строки.

Если механику внёс человек или другой инструмент без этих правил, команда
`/dlw обнови карту` означает сверить изменения обоих проектов с реестром и обновить
пропущенные связи. Она не даёт разрешения менять игровой код или публиковать backend.
Сам документ не следит за файловой системой и не обновляется в фоне.

1. Определить основной ID механики и нужный слой: правила, UI, данные, баланс или релиз.
2. Прочитать её контракт, карточку названного сектора и последние тематические Memory.
3. Найти вызовы в коде обоих проектов, а не только файл из таблицы. Использовать `rg`;
   номера строк не фиксируются здесь, поскольку большой runtime постоянно меняется.
4. По матрице выбрать затронутых соседей. Выписать только существенные проверки:
   ownership/active character, revision/receipt, transaction, таймер, вместимость,
   смена персонажа/сессии, офлайн/reconnect, возврат управления — по операции.
5. Выполнить проверку соответствующего уровня. Кодовые/SQL тесты не заменяют Play Mode,
   а запись о деплое не заменяет чтение сегодняшнего live. Не запускать весь проект
   для простого изменения текста; не публиковать соседние dirty файлы.
6. При добавлении или изменении реальной связи обновить строку, матрицу и дату,
   затем сохранить решение в KDN Memory. Устаревшие решения оставлять в истории KDN.

Проверка основания 2026-09-11: прочитаны свежие системные контракты, карточки и память;
найдены локальные маршруты `echo-sphere`, вызовы profession award, `outpost-place`,
конфиг навыков и соответствующие Unity точки входа. Это обзор зависимостей, не полный
аудит каждой операции. Карта не присваивает общий процент готовности игре.

## 2026-09-11 — M02: профили штатных пилотов

Связи M01 (выбор объекта), M16 (текущая прочность), M03 (переиспользование генератора, без создания рекрута). Новые точки: `DLWImperialNpcProfile`, `DLWImperialNpcProfileView`, `DLWInteractionWindowRuntime`; `DLWOnlineWorldRuntime` сохраняет серверную фракцию перевозчика. Проверки: постоянство личности, межсекторные алиасы, изоляция фракций/игроков, восстановление RNG, закрытие при потере цели. 744+11 изолированных проверок и C# компиляция; Play Mode/APK не проверены.

2026-09-11, последующее решение: пользователь выбрал цены около0.300 SOL/ед.
Текущая локальная шкала скупщиков0.25–0.35 заменяет промежуточное снижение на70%.
Циклы, объёмы, обработка дробных выплат и отдельные цены рынка7 сохранены.
Актуальная таблица: backend docs/systems/merchant-prices-2026-09-11.md. Без деплоя.

2026-09-11: цены услуг и скупки0.25–0.35 SOL опубликованы на live; прежние LOCAL-статусы этого изменения устарели. Релиз/190 тестов/backup: backend docs/memory/economy-prices-live-2026-09-11.md. Клиентская APK отдельно не выпускалась.


## M25 Склонности персонажей — 2026-09-11

M03 дополнение 2026-09-11 — LOCAL: найм разделён между терминалом Лантера
(M01/M02, сектор20, `CapitalSpaceportParking`) и таверной (сектор12),
с общей проверкой мест жилья M04.
Капитаны получают пилотирование10; пять профилей специалистов — открытый
основной навык0.00 без капитанской квалификации. M25 сохраняет точные склонности
предложения в транзакции оплаты; общие жильё, кошелёк и payroll сохраняются.
Старые предложения капитанов переходят в канал Лантера без смены ID/цены.
2026-11-09 LOCAL, M06: в таверне «Досуг» объединяет восстановление потребности
и вход в SymbiGrid, а «Трапезная» объединяет питание и поварское дело.
Подвкладки переключает `DLWCrewTavernRuntime`, вход в игру проверяет
`DLWGameVenueRuntime`. Услуги и правила стыковки используют прежние API.
Таверна и жилые Соты используют режим радиального входа арены из
`DLWStationEntryRuntime`. Точка входа выбирается со стороны подлёта.

2026-11-09 LIVE, M31: «Эфирион» перерабатывает 2 аммиачного криольда и 6
водяного льда в 3 аммиачного топлива за 180 базовых секунд. Применяются
действующие требования переработки уровня 40, энергия и физическая логистика.
Экспорт идёт партиями до 3 на станцию 32 с резервом Империи 3. Симуляция
из пустых складов за 133 тика подтвердила добычу, выпуск и физическую выгрузку.
Точный боевой образ также подтвердил выгрузку 3 и остаток 3 за 133 тика.
Три конфигурации установлены в действующий контейнер, /health 200.
LIVE-тик 129539 завершился с нулём ошибок и сохранил экспортный запрос.
На станции 32 запас 0/12. Запрос на производство буфера 6 в центральном
складе отложен с `deferred_capital_priority` в фазе `emergency`. Боевой
выпуск и рейс ещё не начались. Для рейса нужен доступный пилот.
Конфигурации следует включить в следующий образ.

2026-11-09 LIVE, M31: подтверждённый сервисный дефицит конкретного
пристыкованного каравана на станции 32 открывает ограниченную заявку на
1 ремкомплект и до 3 аммиачного топлива. Экспортный мост проверяет корпус,
поколение, текущий причал и заявку обслуживания. При нормальном режиме
гражданского резерва планировщик допускает эти две заявки при закрытом
обычном экспорте. Производство, резерв Империи, пилот и физическая доставка
проверяются прежними механизмами. 34 теста прошли. На копии боевых данных
заказы 323608 перешли в `open`, охлаждающая жидкость осталась отложена.
Точечная правка двух боевых модулей выпущена, /health 200. LIVE-тик 129542
с нулём ошибок сохранил `exact_scoped` заявки 323608 на топливо 3 и
ремкомплект 1. На этом тике производственный план ещё содержал прежний
`deferred_capital_priority`. Тик 129543 завершился без ошибок и открыл обе
заявки. Контракт топлива `export_ammonia_propellant_buffer:1` создан,
контракт ремкомплекта `export_repair_kit_buffer:1` возобновлён.
Производственные партии ещё не начались. Повтор `ensureItem` на боевом
снимке в памяти подтвердил два участка с `industrial_transport_pilot_unavailable`:
вода Центральный склад → «Эфирион», ремкомплект «Аурион» → Центральный склад.
Все шесть пилотов штатного промышленного пула травмированы и не допущены.
2026-11-09 LIVE: все шесть уже сертифицированы, лимит академии заполнен,
свободных здоровых резидентов не найдено. Шесть пилотов, включая штатного
экспортного, ждут клинициста. Для пилота 003 журнал подтвердил курс до
100 HP и последующее событие `shortage:hygiene_supply` 100 → 99.
Текущая модель снимает допуск при любом `injured`. Нужно проверять
снабжение гражданской гигиеной вместе с восстановлением допуска, иначе
лечебный цикл может повториться.
2026-11-10 LIVE, M31: при аварии гражданских резервов
`imperial-critical-medical-pilot-recovery` допускает приоритет одного уже
сертифицированного пилота при свежем запросе на физический груз, доступной
партии и пригодном корпусе. Медицинские заявки рассматриваются первыми,
действующее назначение клиники сохраняется. На снимке LIVE выбрал пилота
002 для рейса с едой Центральный склад → сектор 3. 10 профильных тестов
прошли локально и на точном боевом образе. Модуль установлен в текущий
контейнер, /health 200. Хеш `a2492ee0c7fca9b910c37793e61c81465031dd89a6b7adab0558a621a557eb31`.
Начало лечения по новому правилу ещё не подтверждено. Включить модуль
в следующий серверный образ.

2026-11-10 LIVE, M31: резервный маршрут Меридиана может начать подготовку
одной партии гигиены, когда физического остатка меньше чем на час
подтверждённого расхода. Сохраняются проверки входящего груза, доступности
обычного транспорта, резерва воды и вместимости. 21 локальный тест и 19
тестов на точном боевом образе прошли. Модуль установлен в действующем
контейнере, /health 200. Рейс по новому порогу ещё не подтверждён.
LIVE: при нулевой гигиене действующий челнок уже выгружает
2 воды по маршруту 3 → 11. Следующий физический вход рецепта — 1 волокно
из Центрального склада. Текущая партия ещё не выпущена. Для предыдущей
партии подтверждена физическая доставка 4 гигиены 11 → 3, квитанция
`deliver:clinic-meridian-aid:000141:374641b3e2c80aa3b28f`, исходный лот
`production:receipt:production:pilot.civic.hygiene_supply.v1:64652`.
Расход жилого сектора затем исчерпал эту поставку, остаток 0.
Тик 129626 сохранил отправку челнока за 1 волокном для новой партии.
Илар Кейн всё ещё ждёт транспорт 4002: тот возвращается с инженером
экспедиции по уже начатой клинической операции.
При следующей сборке образа включить оба модуля.
Совместная локальная симуляция из пустых складов выгрузила обе партии за
302 тика: ремкомплект 1 и аммиачное топливо 3, с остатками в имперском
центральном складе 5 и 3 соответственно. Симуляция подтверждает цепочку
до склада Меридиана, а не завершение обслуживания боевого каравана.

2026-11-09 LOCAL, M31: контроллер W-бартера может назначить существующий
резервный транспорт на закупку деталей обслуживания, если основной курьер
стоит у склада без груза и не готов к рейсу. Проверяются экипаж, энергия,
пайки, вода, топливо, вместимость W и стратегический остаток. Пока резервный
рейс владеет обязательством, основной курьер не получает его повторно.
33 теста закупок, транспорта и обслуживания прошли. LIVE: курьер 3603
ожидает ремкомплект и мехатронику, на складе 0 еды, воды и топлива.
Выпуск этой правки и реальный резервный рейс ещё не подтверждены.

2026-11-09 Unity LOCAL: из карточки другой пешки можно направить активную
пешку к её последней серверной позиции. Для другого сектора используется
штатный маршрут через переходы. По прибытии позиция запрашивается заново,
финальный подлёт запускается, если цель в достигнутом секторе.
Код: `DLWCharacterSwitcherRuntime`, `DLWGlobalNavigationService`.

2026-11-09 Unity LOCAL, M11: отображение контрактного движения использует
интервалы серверных ответов для оценки скорости и ограничивает прогноз
1,5 секунды между ответами. Маршрут и смена сектора остаются серверными.
Код: `DLWOnlineWorldRuntime`, `DLWPlayerCapsuleController` в
`DLWSlumsRuntime`. Компиляция прошла, поездка в Play Mode ещё не проверена.
Дополнение 2026-11-09: удалённые персонажи по HTTP используют время
позиции из `updatedAt`, повторные отсчёты не обнуляют оценку скорости.
При паузе HTTP-прогноз плавно тормозит в пределах 1,5 с. Тот же спад
применяется к локальному контрактному наблюдателю, поток FishNet сохраняет
прежнюю модель. Unity-компиляция прошла, измерение в игре ещё не проведено.
2026-11-10 Backend LIVE / Unity source LOCAL: Unity запрашивает короткий HTTP-ответ между полными
снимками (интервал полного снимка 0,8 с). Сохраняются авторизация, расчёт
движения и нужд. Начальный снимок, принудительное обновление, коррекция
ручного движения и переход сектора используют полный снимок. Старые
клиенты получают прежний ответ. 116 серверных тестов прошли. Дополнительно
6 проверок обработчика heartbeat подтверждают, что краткий ответ сохраняет
позицию и подтверждение движения, а коррекция возвращает полный снимок.
Точный боевой образ прошёл 116 тестов. Модуль установлен в действующий
контейнер, /health 200. Хеш `2ac4305c211599a7ba4d6c702bb3bcbcace82a458289bad24cab0812a2df8681`.
Требуется включить правку в следующий образ. Плавность авторизованной
игровой сессии и обновлённая сборка клиента ещё не подтверждены.

2026-11-09 LIVE, M17: `advanceInquisitionPatrolWorld` в `dynasty-world.js`
пропускает заблокированные промышленным тиком строки патруля при формировании
снимка мира. Следующий снимок повторяет обновление. Проверки: 126 тестов Node,
на PostgreSQL занятая строка пропущена за 2 мс, свободная обновилась ровно
один раз с откатом пробы. После выпуска /health вернул 200, маршруты
heartbeat, таверны и Сот вернули ожидаемый 401 без токена. В момент проверки
очередь ожиданий обновления патрулей была пуста. Игровая сессия не проверена.
Правка установлена в действующий контейнер, её нужно включить при сборке
следующего образа. Хеш модуля: `f6d6a98e9f044385eb10331cf6f9652cdff79808e462a59b5d7567df126e9688`.

Unity: hosted `DLWCrewTavernRuntime` внутри `DLWCapitalSpaceportDockingRuntime`;
backend: `captain-recruitment.js`, `dynasty-world.js`, `imperial-residency.js`.
Новые маршруты `spaceport-recruitment/state|refresh|hire`; старые `crew-tavern`
обслуживают специалистов. Проверены раздельный refresh, принадлежность каналу,
актуальная позиция станции, повтор/rollback оплаты, legacy и отсутствие
пилотирования10 у специалиста. 13 серверных тестов и C# compile прошли;
StationEntry25/25. Play Mode/APK и production не выполнялись.
Контракт: [разделение найма](../../../symbiosis-backend/docs/memory/recruitment-channels-2026-09-11.md).

LOCAL, серверный релиз не опубликован. Новый постоянный слой профессиональных
склонностей: 0–3 уникальных навыка на персонажа, случайные степени Интерес+5%,
Склонность+10%, Талант+15% практическогоXP. Связи: M03 найм → M25 → M10 профессии;
влияние на практику M07/M09/M11 и пилотирование M01/M02. M20 показывает отдельную
вкладку «Склонности» в досье, без карты созвездий; кандидаты показывают набор до найма.
Платная навигация и квестовые замки не обходятся. Дневные ограниченияXP сохраняются.

Backend: `character-aptitudes.js`, `aptitude-rules.json`, `character-professions.js`,
`character-piloting.js`, `ice-mining-jobs.js`, `geology.js`, `captain-recruitment.js`,
`imperial-residency.js`, `dynasty-world.js`. U: `DLWCharacterAptitudes.cs`,
`DLWCharacterSwitcherRuntime.cs`, `DLWCrewTavernRuntime.cs`, `DLWCollapsibleHudColumns.cs`.
Контракт: [склонности](../../../symbiosis-backend/docs/systems/character-aptitudes.md).

M03/M02 дополнение: новые предложения получают надбавку за склонности, уже показанные
предложения сохраняют цену; найм переносит точный набор в той же транзакции оплаты.
Нанятые капитаны получают открытое пилотирование минимум10.00 для грузового корабля.
Старым — однократная миграция без уменьшения мастерства/XP; главный герой не затрагивается.
Проверки: разовое назначение, сохранение пустого набора, чужой владелец, точные проценты,
XP-пределы, offline/shared добыча без увеличениясырья, повтор оплаты, сохранениестарыхцен,
точный перенос при найме/rollback и legacyкапитаны с нормальным и повреждённымJSON.

M20 исправление 2026-09-11 (LOCAL): GameCharacterProfileOverlay в ProfileMainView.cs
проверяет Escape через выбранный Input System; legacyInput вызывается только при
ENABLE_LEGACY_INPUT_MANAGER. Это исправляет повторяющееся InvalidOperationException
при activeInputHandler=1, сохраняя возврат из редактора и закрытие профиля.

2026-09-11: M25 клиентская компиляция exit0, scoped candidate21/21, reviewпройден. Пакет character-aptitudes-release-20260911-03 остаётсяLOCAL: загрузка scp наoz-server отклонена approvalreview до явного согласия наэтотрелиз. Серверная механика склонностей/квалификациикапитанов ещё не опубликована. APK/PlayModeнепроверены.

2026-09-11: live-проверка M12/M13/M17 завершена: все9 первичных материалов произведены вцентре11 и получены складами3 по новым shipmentId; возобновился цикл рационов. Read-only снимки/границы: backend docs/memory/central-processing-live-2026-09-11.md.

## M26 Семейная опека — 2026-09-11

Дополнение2026-09-12 LOCAL: family-aging хранит часы с12часами/год до18,
поэтапно переводит child→teen→youth→adult, kind после18 становитсяfamily.
Членство/слот/опекун/имя сохраняются; взрослый управляем, без зарплаты/капитанских
10уровней. Прежним детям отсчёт начинается однократно сейчас, взрослые заморожены.
M03 roster, M04 жильё, M05 пауза потребностей только несовершеннолетним, M08 навыки.
Это ещё не live; опубликованный этап2026-09-11 не включал взросление.

Последующий статус 2026-09-11: M26, M25 и разделение найма M03 опубликованы
на backend пакетом `family-guardianship-release-20260911-04` по команде пользователя.
19 модулей/4 таблицы,42/42 PostgreSQL до и после, HTTP/хеши проверены. Старые
LOCAL/blocked отметки этих серверных функций устарели; APK и игровой UI не проверены.

LOCAL: отдельная станция «Дом будущего» в секторе12. Знакомство, выбор взрослого
опекуна и бесплатное принятие ребёнка8–12 лет; два постоянных предложения без reroll.
Связи: M01 станция/дистанция; M03 состав рода и отсутствие payroll; M04 реальные
жилые места; M05 потребности детей приостановлены до ухода; M10 профессии детям
не начисляются; M20 досье/портреты. Серверный `character-access` защищает работу,
полёт, бой, добычу и обучение, даже если подменён активный персонаж.
Дети сохраняются отдельно от оплачиваемых assignments; найм учитывает их комнаты.

U: `DLWFamilyGuardianshipRuntime.cs`, `DLWResidentialDistrictRuntime.cs`,
`DLWCharacterSwitcherRuntime.cs`, `DLWResidentialHiveRuntime.cs`.
B: `family-guardianship.js`, `family-guardianship-rules.json`, `character-access.js`,
`captain-recruitment.js`, `imperial-residency.js`, `character-living-conditions.js`
и guards затронутых рабочих сервисов. Три таблицы family guardianship/children/receipts;
API `family-guardianship/state|meet|guardian|adopt`.
Проверки: ownership, adultguardian, расстояние с редактором, slot contention,
atomic rollback/retry, отсутствие зарплаты, ограничения ребёнка, нулевой расход
потребностей без ретроспективного списания. C# compile пройден; игрового облёта нет.
Школа/взросление/расходы содержания не реализованы. Не опубликовано.
Контракт: [опека](../../../symbiosis-backend/docs/memory/family-guardianship-2026-09-11.md).



## M27 Учебная подготовка семьи — 2026-09-12

LOCAL: вкладка обучения в Доме будущего, семь основ, одно выбранное направление,
одно часовое занятие, офлайн-завершение без автоматической очереди, подготовка0–10.
После18 разовый бонус к одному открытому навыку:4/7/10занятий→1/2/3.00.
Существующие замки и пределы этапов не обходятся; неподходящий бонус не расходуется.
Склонности не перебрасываются; персонаж не получает несколько наград за смену основы.

Связи: M26 точные возрастные часы и дедлайн18; M03 род/ownership; M04 жильё;
M08 профессии/допуски; M01 присутствие взрослого у станции. Местоположение ребёнка
на занятии — учебный статус, без отдельного полёта. M26 после18 сохраняет семью и
место, без зарплаты и капитанской квалификации; обычные потребности начинают
учитывать только взрослую часть подтверждённого интервала.

Источники: B family-aging.js, family-education.js, их rules, imperial-residency.js,
family-guardianship.js, captain-recruitment.js, character-access.js и living-conditions;
U DLWFamilyEducationView.cs, DLWFamilyGuardianshipRuntime.cs, CharacterSwitcher/Hive.
Две таблицы обучения, aging_state в dynasty_family_children. Проверены29тестов:
возрастные границы/legacy/offline/rollback, однократный claim/replay, диапазоны,
child/teen/youth restrictions, старые взрослые/зарплата/жильё, взрослые потребности.
C# compile и StationEntry25/25 прошли. Play Mode/APK не проверены; не опубликовано.
Решение: [взросление и учёба](family-growth-education-2026-09-12.md).

### Подтверждение M09/M12/M13/M17 — 2026-09-12

Backend LIVE: физические добытчики1900–1902, разгрузка вместо прямого начисления,
конвой1903 через центр11 к3. Северные входы согласованы с сохранёнными позициями.
Старые декорации19 исключены из obstacle registry, исходные записи сохранены.
Unity LOCAL:4 NPC/36nodes в общих окнах,4 независимых корабельных visual instances.
PostgreSQL TEMP180 проверок массы и фактические live разгрузки подтверждены;
новая APK и полный Play не выпускались/не проверялись.
2026-09-12: M01/M13/M17 LOCAL — семь профильных комплексов переработки покрывают
94 элемента без повторов в секторах8/11/26/29/35. Пять сцен имеют размер
24 000 × 13 600; постоянные online-объекты, transform bounds, отраслевые рецепты
и управляющие с диалогами связаны единым каталогом. Проверять: границы, ворота,
29 габаритных зон без пересечений, девять активных небиологических рецептов и
отсутствие генерации ещё не введённого сырья.
[Контракт комплексов](element-processing-complexes-2026-09-12.md).

### 2026-09-12 — центр сектора11 и защита окон

M01/M11 LOCAL: переход11→35 перенесён в `(0,0)`, Аурион — `(0,2500)`;
ID объектов и относительные док/выход сохранены. Изменены Unity transit/layout и
backend `socialTransitAnchor`/fallback Ауриона. Перед публикацией сверить
`developer_object_transform`: сохранённая позиция имеет приоритет, миграция live
не выполнялась. Проверять проход центра, серверную дистанцию ворот и возврат
контрактного корабля. [Паспорт11](../sectors/11-craftsmen-shipyards.md).

UI: явный реестр видимых игровых окон скрывает четыре ряда быстрых слотов,
сохраняя назначение ярлыков drag-and-drop. Экономические и игровые операции не
изменены. [Покрытие](../ui/gameplay-modal-coverage-2026-09-12.md).


M01/M13/M17 — уточнение релиза: 
2026-09-12T20:42:35Z — комплексы переработки: backend LIVE. Постоянные объекты,
расширенные bounds и состояние производства доступны online. Общий ledger и
центральная грузовая логистика сохранены; четыре комплекса ожидают сырья.
Unity-визуалы/диалоги LOCAL, новая APK не выпускалась. 26 габаритов live baseline
проверены с восемью сохранёнными перемещениями/поворотами, зазор 250.
[Подтверждение релиза](../../../symbiosis-backend/docs/memory/element-processing-online-2026-09-12.md).
Зависимости: industrial-layout → серверные траектории; central-processing → owner metadata → snapshot пяти секторов. 134 backend-теста, PostgreSQL TEMP180 mass checks, 100 шагов экономической эквивалентности. Старый счётчик 29 ошибочен: было 25, live проверено 26. Unity Roslyn compile проходит с явным включением нового DLWGameplayModalGuard из параллельной задачи; сгенерированный csproj ещё требует обновления. Play Mode не проверялся.
# 2026-09-13 — M30 Муравейник: физическая добыча и особый флот

## 2026-09-15 — M30/экономика PH5-J: имперский high-tech → W-рынок

Backend LOCAL: шесть исполнимых производственных цепочек Солариса подключены к
receiver-owned транспорту экспортного дока32. Только излишек над внутренним резервом
проходит timed route, exact unload и station lot attestation. Затем существующий рынок
может обменять товар на W и передать mainline в36. Клиентских изменений нет.
[Контракт](../../../symbiosis-backend/docs/systems/imperial-hightech-export.md).

M30 теперь включает пассивное центральное хранилище W, два физических добывающих
рейса142/143, пять инфраструктурных объектов Союза и четыре server-owned корабля.
Новый транспорт не создаёт W и не смешивается с личным cargo.

## 2026-09-15 — M09/M13/M17 PH5-L: личность экспортного пилота

Backend LOCAL: export receiver dock32 несёт persistent captain identity Марена Вельта,
population assignment, HP/capsule class и физическую эвакуацию при loss. NPC не клонируется,
после возврата нуждается в medical clearance; wreck/cargo/hull остаются отдельными сущностями.
43/43 связанных теста прошли; клиент и live не менялись.

## 2026-09-15 — M09/M13/M17 PH5-M: поколение G2 экспортного транспорта

Backend LOCAL: confirmed loss открывает physical shipyard order, а не spawn. BOM идёт
межкомплексным транспортом; workers/needs/energy/time списываются. G2 требует recovery и
medical clearance прежнего пилота, получает generation-safe hull/ship/combat IDs и снова
подчиняется armed escort policy. Клиент/live не менялись.

## 2026-09-15 — M09/M13/M17/M35 PH5-N: конечный пул транспортных пилотов

Backend LOCAL: обычная межкомплексная mission получает точного капитана из трёх
существующих residents и atomic population assignment. Четвёртый рейс ждёт без cargo
reservation и оплаты; acknowledged delivery освобождает пилота для следующей волны.
Loss создаёт его имперскую капсулу, а reuse требует rescue+treatment+clearance.
Клиника, криоархив, спасательная медицина и W-приём используют общий пул; population
остаётся80. B `imperial-industrial-transport-crew-pool.js` и пять runtime integrations;
[контракт](../../../symbiosis-backend/docs/systems/imperial-industrial-transport-crew-pool.md).

Сквозной accelerated regression с этим лимитом прошёл 1/1 за 445,7с и физически
довёл raw extraction, processing и W/Nd barter до traced Ark без cargo/NPC mint.

## 2026-09-15 — M09/M13/M20/M35 PH5-O: автономная транспортная академия

Backend LOCAL: bounded capacity evidence требует360 повторных server ticks и6ч окна.
После этого Академия20 receiver-owned рейсами получает5 типов exact lots, резервирует
Селену Вард,12 grid energy и86400с. Один из finite residents005–007 получает три
профессии40 только по graduation receipt; pool растёт3→6, registry остаётся80.
Короткий blocker, недоставленный cargo или погибший курсант не дают пилота. Новый
academy receiver hull имеет foundation receipt и `freeSpawnAllowed=false`.
Проверено6/6+51/51+3/3 и full chain1/1 за436,5с; live/client не менялись.

## 2026-09-15 — M09/M13/M20/M35 PH5-P: физические receiver hulls

Backend LOCAL: отдельный hull-capacity authority принимает только устойчивую очередь
при наличии пилота либо authoritative destroyed slot. Верфь4 физически потребляет
4 класса BOM,24 energy, труд3 NPC и64800с. Expansion даёт второй стабильный world hull,
replacement повышает generation с predecessor receipt; лимиты2/комплекс и3 новых
корпуса не позволяют бесконечный рост. Cargo mission создаётся лишь после выбора
свободного корпуса и пилота. Клиент/live не менялись.
Полная производственная цепочка до Ковчега:1/1 PASS за431,8с.

## 2026-09-15 — M09/M13/M17/M35 PH5-Q: эксплуатация и расследование

Backend LOCAL: грузовая mission получает предварительный grid-energy reserve по
round-trip route; нет энергии — нет mission/cargo/pilot. Departure списывает заряд,
acknowledgement один раз применяет wear к точному hull. Порог0,8 запускает физическое
пополнение repair kit,0,65 — часовое обслуживание с maintenance45 и4 energy,0,05 —
grounding.

Destroyed receiver создаёт telemetry loss. После120с единый finite investigator летит
180с и выдаёт authority receipt только при совпадении wreck/hull/generation; до этого
G2+ shipyard order запрещён. External schedulers медицины, капсул, genome growth и
W-bridge сверяют маршрутные резервы. Проверено34/34+26/26; raw→W/Nd→Ark1/1 за418,2с.
Live/client не менялись.

## 2026-09-15 — M09/M13/M17/M35 PH5-R: guarded inter-faction logistics

Backend LOCAL: broker-terminal mission/Shadow mainline manifest начинается только
после exact finite escort reservation. Empire делит один escort между expedition,
incident и торговыми рейсами; Shadows сверяет physical patrol14201/14301 и не может
занять destroyed/W-guarded/investigating asset. Нет guard — нет cargo/pilot/energy
reservation или station stock movement.

Departure/outcome/release receipts раздельны и replay-safe. Shadow last-mile требует
authority+reservation receipt до pickup; station-local civic handoff остаётся явным
исключением. Guard authority не mintит замену: hull generation меняется только через
exact investigated physical rebuild. Проверено60/60+60/60; live/client не менялись.
Сквозная цепочка до Ковчега после guard gate:1/1 PASS за413,4с.

## 2026-09-15 — M09/M13/M17/M35 PH5-S: expedition refueling

Backend LOCAL: `imperial_extraction_ship_01` расходует4 fuel за round trip и теперь
пополняется только через physical `fuel_gas_concentrate` из `imperial-water-storage`.
Тендер3904 имеет restored-hull receipt, stable combat identity, finite crew/capsule,
6-energy gate и этапы30+30+45+180+45с. Storage debit происходит при pickup, asset credit
только при transfer receipt; status `awaiting_refuel` исключает двойное использование.

Loss не делает refund: cargo остаётся в wreck, а два NPC возвращаются через capsule
recovery. Проверено19/19 refuel/world,122/122 world/escape,31/31 Imperial и26
последовательных экспедиций; raw→W/Nd→Ark1/1 за396,2с. Unity presentation пока использует общий world-entity renderer; отдельный
клиентский sprite/UI в этом срезе не публиковался. Live/APK не менялись.

## 2026-09-15 — M09/M13/M17/M35 PH5-T: refuel tender G+1 rebuild

Backend LOCAL: destroyed tender сохраняет generation-safe wreck и через120с вызывает
общий finite investigator на180с. Exact source/loss/hull/generation evidence и capsule
recovery открывают доставку BOM на shipyard4. Steel6, mechatronics2, repair2, cells4,
24 energy, три workers60/55/50 и64800с создают G+1; G2 IDs4004/39004. Upsert может
заменить destroyed world-row только при более высокой generation и commissioning receipt.
Focused9/9, combined27/27, Imperial31/31 PASS; live/client/APK не менялись.

## 2026-09-15 — M09/M13/M17/M35 PH5-U: physical security fleet foundation

- M09/M13: escort и investigator получили exact G1 hull/world/combat identity,
  HP180/150, fuel100/80 и anti-resurrection world projection;
- M17: четыре resident identities закреплены двумя committed crew receipts;
- M35: registry target84, initial residents50, physical restoration34 через17 конвоев;
- следующий PH5-V закрывает combat wreck, capsule recovery и material G2 rebuild.

## 2026-09-15 — M09/M13/M17/M35 PH5-V: security fleet loss and G2

- оба служебных combat type разрешаются в authoritative world combat;
- exact wreck + hull-specific pod + recovered roster обязательны;
- surviving counterpart проводит120+180с investigation;
- shipyard4 потребляет physical BOM/fuel,26/30 energy,3 workers и72000/86400с;
- G2 IDs4902/39902 и4903/39903, старый wreck сохраняется.

## 2026-09-15 — M16/M17/M29 PH5-W: player workforce contracts

- Backend LOCAL: imperial citizen + adult active character + fresh exact-station presence;
- mastery gates T0–T6: 1/10/25/45/65/80/90;
- 900s shift сокращает remaining labor на 300–600s, общий cap 25%;
- treasury reservation → verified wallet/reputation/service/profession receipt;
- исчезнувшая job возвращает резерв казне без награды;
- общий authority ledger готов для faction-specific adapters.

## 2026-09-15 — M04/M13/M16/M17 PH5-X: dynasty shared factory

- 243 количественных non-ship рецепта T0–T6 доступны игроку по technology+mastery;
- личный cargo становится provenance lot общего input-склада комплекса;
- owner склада `dynasty:<id>`: все персонажи рода и нанятые служащие используют его;
- input/output allowlist строится из рецептов комплекса; посторонний lot отклоняется;
- deposit/withdraw работают только у exact facility; start использует shared free lots
  раньше личного cargo и не видит активные reservations;
- output остаётся на станции до physical claim и переживает cargo-full;
- 8 player slots/facility и 3 running/account идут параллельно NPC-производству;
- grid energy, duration, exact inputs и receipts обязательны; direct ship mint запрещён.

## 2026-09-15 — M13/M16/M17/M35 PH5-Y: hired factory workforce

- authority найма — current captain roster, не stale character row;
- profession+tier, health/conscious/fit и food/rest/hygiene≥20 обязательны;
- persistent travelling 60–600с → working 900с → completion/cancellation;
- один active assignment/worker и один hired worker/order;
- вклад только во время material-backed order, cumulative cap 20%, no mint/no teleport;
- четыре industrial apprentice profiles mastery 1 создают T0 кадровую основу.
# PH5-Z — автономный диспетчер промышленного персонала (2026-09-15, Backend LOCAL)

- Наёмные персонажи рода автоматически назначаются на старейшие подходящие идущие
  заказы каждые 15 секунд, включая офлайн владельца.
- Профессия, mastery T0–T6, HP/сознание/fit-for-duty, food/rest/hygiene и занятость
  проверяются до создания физического пути и 900-секундной смены.
- Диспетчер не создаёт lots, энергию или output и не превышает предел ускорения 20%.
- Специализированный склад принимает только inputs/outputs рецептов своего комплекса.
- Перед назначением применяется существующий payroll; личный зарплатный долг блокирует
  новую смену, а best-fit выбирает минимально достаточное mastery.
# PH5-AA — физическая межкомплексная логистика рода (2026-09-15, Backend LOCAL)

- Output одного комплекса становится input другого только через exact lot shipment.
- Конечный hauler получателя требует verified shipyard commissioning receipt.
- Оплаченный hired-пилот проходит profession, health, needs и busy gates.
- Server-time стадии: dispatching, empty flight, loading, loaded flight, unloading.
- Cancel не телепортирует транспорт; loaded loss сохраняет cargo во wreck.

## 2026-09-15 — M09/M13/M17/M35 PH5-AB5: осадный резерв и Контрольный центр

- Backend/Unity LOCAL: гражданские резервы еды, воды, кислорода, медицины, гигиены
  и ремонта жилья теперь масштабируются от текущего населения и суточного расхода.
- Норматив составляет 3 суток в обычном режиме, 7 при подтверждённом риске и 14
  при осаде; route losses/blocked sources повышают режим с трёхсуточным hysteresis.
- Топливо, ремонтные комплекты и energy cells имеют отдельные минимумы; резервы
  приоритетнее капитального флота, а экспорт при elevated/siege откладывается.
- В секторе1 установлен developer-only Контрольный центр с server-authoritative
  запасами, днями покрытия, fleet targets и проекцией controlled/adjacent sectors.
- `+/-` флота и физическое усиление сектора остаются следующим срезом: UI честно
  не создаёт кнопок до появления developer-only endpoints и конечного deployment.
- U `DLWImperialControlCenterRuntime.cs`, `DLWImperialIndustryRuntime.cs`;
  B `imperial-industrial-civilization.js`, `dynasty-route-graph.js`;
  [сектор1](../sectors/01-imperial-citadel.md).

## 2026-09-15 — M09/M17/M30/M33 PH5-AB6: Стратегический Синклит Теней

- Backend/Unity LOCAL: Союз Вечных Теней получил отдельную developer-only проекцию
  физических запасов, W, энергии, проектов, флота T1–T6 и route presence.
- Норматив гражданского резерва масштабируется от конечного населения: 3 суток,
  7 при дефиците/нарушении снабжения и 14 при атаке/осаде; защищённый минимум W
  берётся из действующего barter-контракта.
- Новый объект36 использует отдельный цельный top-down корпус и точный канонический
  медальон Теней отдельным слоем. Окно построено по общему object-window contract.
- Управление отражает covenant council: пять голосующих мест, quorum3 и Хранитель
  как исполнитель. Developer-запрос `±1` адресуется точному blueprint, проходит
  шестичасовое голосование4/5 и сохраняет deliberation/intent/votes/mandate.
- Одобрение изменяет только target; `+1` создаёт slot G1 и one-to-one persistent
  physical project с пустым складом и exact blueprint BOM, но не корпус.
- W-barter planner видит эти demands; физический товар проходит охраняемый путь32→36
  и last-mile carrier. Только точная unload-квитанция наполняет проект, replay-safe.
  Полная BOM переводит его лишь к ожиданию workforce/energy/crew.
- U `DLWEternalShadowsStrategicSynodRuntime.cs`;
  B `eternal-shadows-strategic-control.js`, `dynasty-route-graph.js`;
  [сектор36](../sectors/36-ant-nest.md).

## 2026-09-16 — M03/M04/M11/M20 PH5-AB26AJ: bounded Imperial route-security growth

- Два последовательных expansion slots (`escort-02/03`) используют общий executor.
- Final stationing consume-ит exact shortage evidence, устанавливает cooldown watermark
  и запрещает replay; следующий slot требует fresh authoritative deficit.
- Каждый hull получает отдельные treasury/BOM/energy/crew receipts и проходит
  `4→11→3`; максимум дополнительных корпусов равен2.
- План населения50→86 включает будущий экипаж в cryo archive и Academy pipeline.
- B `imperial-security-expansion-policy.js`, `imperial-route-security-capacity.js`,
  `imperial-industrial-civilization.js`, `imperial-industrial-world-bridge.js`.

## 2026-09-16 — M03/M04/M11/M20 PH5-AB26AK: long-horizon Imperial security proof

- Реальные concurrent reservations измеряют capacity `1→2→3→2→3`.
- Одна treasury sequence `235k→100k` оплачивает два expansion и один replacement.
- Один pre-produced stock покрывает exact BOM трёх hull cycles и 41 Academy course.
- Loss оставляет wreck/capsule, investigation открывает distinct G2; все hops `4→11→3`
  имеют `teleportAllowed=false`, population86 не mintится.
- B `simulate-imperial-route-security-reinvestment.js`;
  [решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-route-security-long-horizon-proof-ph5ab26ak-2026-09-16.md).

## 2026-09-16 — M03/M11/M19/M31 PH5-AB26AL: cargo-bounded raw fuel closure

- Каждый expedition source имеет positive batch≤miner cargo100.
- Clathrate добывается двумя рейсами по100, физически едет на refinery и становится
 160 fuel только после720с/8 energy и receiver delivery.
- Pending supply включает active expedition и inter-complex mission cargo; duplicate
  mining во время перевозки запрещён.
- B `imperial-industrial-civilization.js`, policy JSON;
  [решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-cargo-bounded-raw-fuel-closure-ph5ab26al-2026-09-16.md).

## 2026-09-16 — M02/M05/M09/M16/M17/M19/M30/M33/M35 PH5-AB26AF: long-horizon Shadow reinvestment

- Surplus W открывает обычное голосование Совета, а не готовый корпус.
- Третий miner отдельно получает physical BOM/training deliveries, finite workers,
  role gates piloting35/mining40, energy, needs, timers и hop route 36→142.
- G1 доставляет12 W; hostile loss создаёт wreck, survivor capsule и одного deceased NPC.
- Patrol+aid tender расходуют support charge; same-slot G2 повторяет fresh BOM,
  обучение и deployment, затем доставляет ещё6 W.
- Итог симуляции: 123/123 W conserved, SOL=0; 317/317 linked tests passed.

## 2026-09-16 — M09/M16/M17/M19/M35 PH5-AB26Y: обучение кадрового резерва

- Persisted shortage exact stationing role после 6 наблюдений/1 часа становится
  заявкой существующей Академии20, а не spawn нового NPC.
- Один finite resident проходит повторные 6-часовые курсы +5 одного deficit skill.
- Каждый курс требует local typed life-support lots, energy cell,12 grid energy и
  exact instructor; физическая доставка replacement остаётся за shuttle сектора23.
- Injury, medical state, death и потеря instructor ownership прерывают выпуск.
- Public read model редактирует identity/casualty/assignment/lot/receipt IDs.
- Backend `imperial-industrial-civilization.js`; [сектор20](../sectors/20-lanter-spaceport.md),
  [сектор23](../sectors/23-imperial-garrison.md),
  [решение](../../../symbiosis-backend/docs/kdn/library/decisions/imperial-fleet-reserve-academy-response-ph5ab26y-2026-09-16.md).

## 2026-09-15 — M09/M16/M17/M19/M35 PH5-AB14: recovered crew в G2-верфи

- `crewDefinition(generation)` выдаёт отдельную native assignment identity каждому
  поколению Стража, поэтому G2 не может подписаться квитанцией G1.
- `openReplacementCycle` переносит exact NPC IDs, captain ID и native recovery receipt
  из физической капсулы в новый цикл.
- G2 authorization резервирует и commits именно этот roster через оба кадровых ledger;
  aggregate720 и новый случайный экипаж не являются fallback.
- Новый корпус по-прежнему требует свежие BOM, ритуальные lots, энергию, нужды и21 день.
- B `eternal-shadows-covenant-shipyard.js`,
  `eternal-shadows-fleet-personnel-adapter.js`;
  [контракт](../../../symbiosis-backend/docs/systems/dynasty-civilization-engine.md).

## 2026-09-15 — M05/M09/M10/M13/M16/M17/M19/M30/M35 PH5-AB15: казармы резерва Теней

- 2026-11-11 Backend LOCAL. Казармы сохраняют паузу обучения при утрате
  допуска, лечении или смене назначения. После восстановления того же
  состава срок курса продлевается на время паузы. Тест подтверждает
  восстановление паузы из сохранённого состояния и единственный выпуск.

- Полностью снабжённый expansion-проект с кадровым дефицитом открывает одну exact
  учебную группу T1-T5, а не материализует экипаж напрямую из aggregate720.
- Медицинский концентрат, repair kits и standard energy cells поступают через
  W-barter planner, охраняемый mainline и physical last-mile unload.
- Старт атомарно резервирует конечные resident IDs, fuel-backed energy и
  food/water/hygiene; tier-scaled подготовка занимает 6ч–4 суток server time.
- Выпуск переводит те же именованные NPC в qualified reserve. Expansion-верфь
  резервирует и commits exact captain/crew roster через native и shared ledgers.
- Освобождение assignment не возвращает исчерпанный unmaterialized resident slot;
  повторный ID и 721-й житель из когорты720 запрещены.
- B `eternal-shadows-reserve-training-barracks.js`,
  `eternal-shadows-fleet-expansion-projects.js`, mainline demand/bridge/last-mile;
  [контракт](../../../symbiosis-backend/docs/systems/dynasty-civilization-engine.md),
  [сектор36](../sectors/36-ant-nest.md).

## 2026-09-15 — M01/M02/M07/M16/M17/M19/M33/M35 PH5-AB16: физическое развёртывание флота Теней

- Expansion hull создаётся у верфи36 как `commissioned_docked`; doctrine home sector
  больше не используется как начальная точка и не создаёт скрытый teleport.
- Один Council-bound order фиксирует commissioning receipt, mandate, exact hull/crew
  digest, source, destination и deterministic BFS route только по mutual edges.
- Каждый leg занимает7200с server time; location меняется только по physical hop receipt.
- Arrival создаёт stationing receipt. Изменённый/разрушенный hull, roster mismatch,
  forged evidence, one-way/invalid route и второй active order fail closed.
- Transit hull входит в общую силу флота, но не в sector presence/activeFleetCount.
- Модуль зарегистрирован в `DynastyCivilizationEngine` с зависимостью от кадрового
  резерва Теней; отключение сохраняет его versioned state.
- B `eternal-shadows-fleet-deployment.js`, `eternal-shadows-fleet-expansion-projects.js`,
  `eternal-shadows-strategic-control.js`, `dynasty-civilization-runtime.js`;
  [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-fleet-deployment.md),
  [сектор36](../sectors/36-ant-nest.md).

## 2026-09-15 — M05/M07/M09/M12/M13/M16/M17/M19/M30/M33/M35 PH5-AB17: автономное реинвестирование W

- Совет рассматривает рост только при normal civic/energy reserve, физическом W выше
  защищённых10 и отсутствии другого vote/project/deployment.
- Stable priority: W miner → food/water/fuel collectors → patrol → caravan → support →
  Guardian. T6 остаётся отдельной apex-программой.
- Один выбор открывает существующее голосование4/5 на21600с; следующий autonomous review
  не раньше604800с. Approval создаёт пустой project, но не hull и не товар.
- Planning threshold не является W budget: tungstenReserved/tungstenSpent равны0 до
  exact market quote, physical courier и authoritative settlement.
- Построенный bonegnawer начинает добычу только после stationing receipt. Его exact
  named roster, fuel-backed allocation, конечная жила и central-storage deposit обязательны.
- B `eternal-shadows-strategic-control.js`, `ant-nest-tungsten-extraction.js`,
  `eternal-shadows-industrial-w-barter-settlement.js`, `eternal-shadows-fleet-deployment.js`;
  [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-autonomous-reinvestment.md),
  [сектор36](../sectors/36-ant-nest.md).

### 2026-09-16 — M02/M09/M16/M17/M19/M30/M33/M35 PH5-AB26AE: loss→G+1 expansion fleet

- Каждый autonomous T1–T4 hull получает deterministic combat identity; destruction
  оставляет exact wreck, survivor-only ritual capsule и authoritative casualties.
- Погибшие уменьшают finite population и создают demographic recovery demand; survivors
  возвращаются теми же identity через физическую капсулу.
- Patrol и aid tender расходуют конечный support charge, проходят6ч решение Синклита,
  перелёт, inspection и return. До outcome receipt rebuild запрещён.
- Fleet target не повышается: exact slot получает generation+1 и новый line/entity/combat
  ID. G+1 заново проходит W-barter, mainline, fresh BOM, finite professions/crew,
  energy, needs, construction timers и hopwise deployment.
- T5 Guardian и T6 Ark сохраняют отдельные specialized rebuild pipelines.
- B `eternal-shadows-fleet-expansion-loss.js`, `eternal-shadows-fleet-expansion-projects.js`,
  `eternal-shadows-crew-casualty.js`, `dynasty-world.js`;
  [решение](../../../symbiosis-backend/docs/kdn/library/decisions/eternal-shadows-expansion-fleet-loss-rebuild-ph5ab26ae-2026-09-16.md).

## 2026-09-15 — M05/M09/M13/M16/M17/M19/M30/M33 PH5-AB18: расширяемый гражданский флот Теней

- Commissioned expansion nutrient/water/propellant ship начинает снабжение только
  после физического stationing в секторе своего источника.
- Exact crew7 проверяется по нативному assignment receipt и immutable hull/crew digest;
  legacy civic crew6 не перезаписывается.
- Один цикл7200с переносит одну конкретную output lot party после расхода
  physical-logistics grid allocation. Replay, transit, destroyed hull, forged receipt,
  empty output и full depot сохраняют материю и sequence.
- Water hauler оставляет30 water ice, propellant tender —3 ammonia propellant для
  следующего reciprocal production cycle.
- Runtime module `eternal_shadows_union:dynamic_civic_sustainment_fleet` зависит от
  `fleet_deployment` и позволяет добавлять новые blueprint policy без изменения ledger.
- B `eternal-shadows-civic-fleet-sustainment-adapter.js`,
  `ant-nest-civic-sustainment.js`, `dynasty-civilization-runtime.js`;
  [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-dynamic-civic-sustainment-fleet.md),
  [сектор36](../sectors/36-ant-nest.md).

## 2026-09-15 — M05/M09/M10/M13/M17/M30/M33/M35 PH5-AB19: адаптивный резерв и конечные склады Теней

- Actual `totalResidents` масштабирует двухчасовой расход food/water/ammonia; новый
  житель больше не питается из статической нормы720.
- Persisted reserve policy задаёт normal3/elevated7/siege14 суток, immediate escalation
  и recovery hysteresis12/24ч по подтверждённым supply/combat facts.
- Discretionary workforce stages сохраняют reserve floor; resident consumption не
  блокируется и при нехватке пишет unmet need.
- Factory input/output stores и civic import hub конечны. Overflow и full output не
  claim/consume input, W или energy.
- Capacity deficit не обрезает target и требует будущего physical construction project.
- Power Heart fuel не считается второй раз в гражданском ammonia reserve.
- B `eternal-shadows-civic-reserve-policy.js`, `ant-nest-civic-sustainment.js`,
  `ant-nest-civic-input-logistics.js`, `eternal-shadows-strategic-control.js`,
  `dynasty-civilization-runtime.js`, `dynasty-world.js`;
  [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-adaptive-civic-reserve.md),
  [сектор36](../sectors/36-ant-nest.md).

## 2026-09-15 — M05/M09/M10/M17/M30/M33/M35 PH5-AB22: замкнутый fuel/energy loop Теней

- Power Heart:12 cycles/2ч,12 fuel,1440 gross,1140 essential,300 discretionary energy.
- Max civic shifts требуют36; hardware expansion не обоснован и не mintится.
- Ammonia reserve включает resident demand + exact grid fuel burn.
- 720 жителей требуют2 ammonia shifts; 1200 —3, сохраняя положительный net reserve.
- Siege target5376 против capacity2520 создаёт настоящий depot capacity project.
- В `eternal-shadows-power-grid.js`, `eternal-shadows-civic-reserve-policy.js`,
  `ant-nest-civic-sustainment.js`;
  [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-closed-loop-energy-economy.md),
  [сектор36](../sectors/36-ant-nest.md).

## 2026-09-15 — M05/M09/M10/M13/M17/M30/M33/M35 PH5-AB21: адаптивные производственные смены Теней

- Population и reserve deficit определяют1–3 смены food/water/ammonia factories.
- Каждая surge shift имеет отдельный finite roster и profession receipt.
- Каждый batch отдельно сохраняет input, energy, staff и output evidence; незапущенная
  смена ничего не списывает.
- Mainline planner и local factory carrier используют общий warehouse-bounded input target.
- Power Heart не масштабируется автоматически и остаётся физическим bottleneck.
- В `ant-nest-civic-sustainment.js`, `ant-nest-civic-input-logistics.js`,
  `eternal-shadows-mainline-demand-planner.js`, `dynasty-civilization-runtime.js`;
  [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-adaptive-civic-production.md),
  [сектор36](../sectors/36-ant-nest.md).

## 2026-09-15 — M05/M09/M10/M13/M16/M17/M30/M33/M35 PH5-AB20: физическое расширение depot Теней

- Capacity deficit создаёт шестичасовое council deliberation и mandate4/5, но не
  меняет склад.
- Exact BOM проходит W-barter, physical station lot, guarded mainline и last-mile.
- 18 конечных работников, food/water/hygiene и fuel-backed energy обслуживают три
  стадии общей длительностью72ч.
- Completion receipt увеличивает только одну persisted capacity; inventory не mintится,
  replay и неверная разгрузка не дают прироста.
- В `eternal-shadows-civic-depot-expansion.js`, `ant-nest-civic-sustainment.js`,
  mainline planner/freight/last-mile/bridge, runtime и scheduler;
  [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-civic-depot-expansion.md),
  [сектор36](../sectors/36-ant-nest.md).

## 2026-09-15 — M09/M13/M16/M17/M30/M33 PH5-AB9: физическая сборка флота Теней

- После exact unload полной BOM проект назначает distinct работников, капитана и
  экипаж только из конечной resident-когорты; одна личность не занимает две роли.
- Три server-time стадии 50/35/15 отдельно резервируют fuel-backed energy и
  food/water/hygiene. Нехватка любого ресурса не запускает стадию и не оставляет
  частичного списания второго ledger.
- T1-T4 после полного цикла потребляют BOM и создают ровно один persistent hull с
  class HP, капитаном, crew roster и commissioning receipt `freeSpawnAllowed=false`.
- T5 после сборки блокируется на `awaiting_expansion_berth_capacity`: капитальный
  корабль нельзя выпустить без отдельного физического причала. T6 expansion запрещён
  доктринным limit1.
- B `eternal-shadows-fleet-expansion-projects.js`, `dynasty-world.js`;
  [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-strategic-control.md),
  [сектор36](../sectors/36-ant-nest.md).

## 2026-09-15 — M09/M16/M17/M19/M30/M35 PH5-AB10: ядро модулей и кадровые резервы

- `DynastyCivilizationEngine` хранит runtime topology: stable module ID, owner,
  contract/state-schema versions, dependencies и capabilities.
- До исполнения проверяются missing dependencies и cycles; downgrade и changed
  same-version contract запрещены, schema upgrade требует migration.
- Отключённый модуль получает `preserved_inactive`, его save-state не удаляется.
- Общий `FactionFleetPersonnelReserve` подключён двумя policy: Командование резерва
  Солариса в секторе23 и Костяной резерв Завета в секторе36.
- Резерв видит только именованных persistent NPC родного population registry и
  различает available/assigned/training/medical/missing/captive/deceased. Aggregate
  population не материализуется; commit требует bound faction assignment receipt.
- B `dynasty-civilization-engine.js`, `faction-fleet-personnel-reserve.js`,
  `dynasty-civilization-runtime.js`, `dynasty-world.js`;
  [контракт](../../../symbiosis-backend/docs/systems/dynasty-civilization-engine.md),
  [сектор23](../sectors/23-imperial-garrison.md), [сектор36](../sectors/36-ant-nest.md).

## 2026-09-15 — M09/M16/M17/M19/M35 PH5-AB11: резерв в имперской верфи

- Crew-stage Имперской военной верфи резервирует один exact roster одновременно в
  общем fleet reserve и `ImperialPopulationIdentityRegistry`.
- Stage-start failure и hull loss освобождают оба ledger; завершение обучения сначала
  commits native population assignment, затем bound reserve receipt.
- G2 повторно использует только вернувшихся и medically fit ветеранов; погибший NPC
  остаётся погибшим, недостающее место берётся из доступных restored citizens.
- Именные капитаны будущих fleet goals не входят в generic replacement pool.
- Корабль хранит `populationAssignmentReceipt` и `fleetReserveCommitReceipt`.
- B `imperial-industrial-civilization.js`, `faction-fleet-personnel-reserve.js`;
  [контракт](../../../symbiosis-backend/docs/systems/dynasty-civilization-engine.md),
  [сектор23](../sectors/23-imperial-garrison.md).

## 2026-09-15 — M09/M16/M17/M19/M35 PH5-AB13: нативный резерв и потери Теней

- Новый adapter связывает `eternal_shadows_population_registry` и общий
  `eternal_shadows_fleet_reserve` только по exact named NPC IDs.
- Aggregate capacity720 не материализуется через reserve API; пустой named pool даёт
  кадровый дефицит.
- Commit создаёт родную assignment receipt с `mintedNpcCount:0` и затем bound receipt
  общего движка.
- Авторитетная потеря Стража переводит тот же экипаж17 в физическую капсулу; прибытие
  возвращает только exact survivor roster в `recovered_reserve`.
- Подмена ID, погибший или раненый персонаж отклоняются.
- B `eternal-shadows-fleet-personnel-adapter.js`,
  `eternal-shadows-guardian-operations.js`, `ant-nest-civic-population-registry.js`;
  [контракт](../../../symbiosis-backend/docs/systems/dynasty-civilization-engine.md),
  [сектор36](../sectors/36-ant-nest.md).

## 2026-09-16 — M02/M09/M16/M17/M19/M30/M33/M35 PH5-AB26BA: W-патруль как живой hull

- T2 `shadow_stinger` после exact stationing receipt сохраняет entity/combat ID,
  generation и finite crew и начинает 900-секундный локальный patrol.
- Исходные и построенные патрули входят в один finite reservation pool: mainline escort,
  faction response, W escort и incident mission взаимно исключаются.
- Межсекторная реакция идёт только по mutual edges и оставляет hop receipts;
  `teleportAllowed=false`, no-contact не снижает hostility.
- Loss во время patrol/response закрывает старую mission, сохраняет exact wreck/capsule
  и запускает общий investigation → fresh G+1 без resurrection или free spawn.
- Public fleet state включает living expansion ships; Unity создаёт top-down visual по
  server-owned `objectId`, повторный snapshot не создаёт дубль.
- B `eternal-shadows-fleet-deployment.js`, `eternal-shadows-mainline-demand-planner.js`,
  `world-faction-enforcement.js`, `eternal-shadows-fleet-expansion-loss.js`,
  `eternal-shadows-fleet.js`; U `DLWAntNestRuntime.cs`;
  [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-reinvestment-patrol.md),
  [решение](../../../symbiosis-backend/docs/kdn/library/decisions/eternal-shadows-reinvestment-patrol-ph5ab26ba-2026-09-16.md).

## 2026-09-16 — M02/M09/M16/M17/M19/M30/M33/M35 PH5-AB26BC: sustainment W-патруля

- Шесть установленных cells дают exact T2 `shadow_stinger` конечные24 onboard energy;
  каждый 900-секундный patrol cycle расходует1 energy и condition.
- Charge4 или condition80 запускает физический mutual-hop return в сектор36. Service
  атомарно требует repair+mechatronic kit, fuel-backed recharge, needs четырёх finite
  workers и7200с; дефицит оставляет hull в доке.
- После service тот же entity/generation/crew возвращается к прежнему патрулю.
- Faction response резервирует onboard energy на outbound+return; физический возврат
  оставляет receipts, а loss имеет приоритет над expiry/return.
- Влияние: M02 движение, M09 логистика, M16 damage/loss, M17 finite population,
  M19 professions/workforce, M30/33 решения фракции, M35 identity/capsule.
- B `eternal-shadows-fleet-deployment.js`, `eternal-shadows-patrol-rebuild.js`,
  `ant-nest-civic-sustainment.js`, `world-faction-enforcement.js`;
  [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-patrol-sustainment.md),
  [решение](../../../symbiosis-backend/docs/kdn/library/decisions/eternal-shadows-patrol-sustainment-ph5ab26bc-2026-09-16.md).

## 2026-09-16 — M02/M09/M16/M17/M19/M30/M33/M35 PH5-AB26BD: fixed fleet sustainment

- Костяной Караван, два исходных Жала и Ткач Жил имеют role-specific onboard energy,
  reserve, cycle cost и condition wear; legacy state мигрирует без ретроактивного долга.
- Threshold запускает mutual-hop return в док36. Serialized service требует physical
  repair/mechatronic и role cargo, fuel-backed recharge, needs4 workers и7200с.
- Тот же entity/generation/crew возвращается к прежнему location/route offset; shortage
  оставляет hull в доке, reserved inputs при loss не возвращаются.
- Response назначается после fleet sustainment tick, оплачивает outbound+return energy
  и не может занять reserve или обслуживаемый hull.
- Влияние: M02 движение, M09 mainline/service logistics, M16 damage/wear, M17 finite
  crew, M19 service professions, M30/33 faction scheduling, M35 identity/loss.
- B `eternal-shadows-fleet.js`, `eternal-shadows-fleet-deployment.js`,
  `eternal-shadows-patrol-rebuild.js`, `world-faction-enforcement.js`, `dynasty-world.js`;
  [контракт](../../../symbiosis-backend/docs/systems/eternal-shadows-fixed-fleet-sustainment.md),
  [решение](../../../symbiosis-backend/docs/kdn/library/decisions/eternal-shadows-fixed-fleet-sustainment-ph5ab26bd-2026-09-16.md).
### 2026-09-21 — PH5-AB26CK: W-обязательство гражданского импорта Теней

- Backend LOCAL: назначенная точная W-оплата жизненно важного civic input теперь
  защищена от параллельного расхода заводскими перевозчиками.
- Runtime читает обязательство из платёжного курьера на стадии `loading`;
  continuation adapter принимает тот же контракт через
  `civicProcurementWCommitment`.
- Проверено `14/14` тестов input logistics; live/DB/Unity/APK не менялись.
- Далее: раннее обязательство из urgent planner quote и полный повторный цикл
  cryo → W barter → caravan → factory → ammonia → mining.
### 2026-09-21 — PH5-AB26CL: аммиачный обмен и caravan backhaul

- Backend LOCAL: повторная cryo-закупка оплачивается из физически добытых W, затем
  reciprocal sale `6 ammonia → 7 W` даёт чистые `+6 W` после расхода одного W на
  логистику.
- Отдельный конечный караван физически везёт аммиак `36 → 32` для обслуживания
  изношенного каравана; линия раскрывает восемь канонических hull и 32 NPC экипажа
  с `freeSpawnAllowed:false`.
- Проверено 19 связанными тестами. Live/DB/Unity/APK не менялись.
- Далее: paid station32 unload → physical lot ledger → caravan service BOM →
  guarded cryo delivery → factory fuel.
### 2026-09-21 — PH5-AB26CM: paid caravan service станции 32

- Backend LOCAL: ammonia backhaul проходит market settlement и physical lot
  ledger, после чего единым receipt списывается `repair + mechatronic + 3 ammonia
  + food + water`.
- Через два игровых часа ремонт завершает тот же hull с теми же NPC; бесплатный
  ремонт, replay и неоплаченная выгрузка не принимаются.
- Проверено 1 длительным continuity и 20 смежными тестами.
- Далее: repaired guarded caravan → cryo arrival → last mile → factory → fuel.
### 2026-09-21 — PH5-AB26CN: общий civic/caravan clock

- Backend LOCAL: ammonia trade, backhaul и двухчасовой caravan service теперь
  продвигают то же время, что population needs, factories и input carriers.
- Custody: `10 W + 6 W net trade - 2 W civic logistics = 14 W`; коммерческий
  ammonia outflow также входит в физическое сохранение топлива.
- Длительный continuity test проходит без unmet food/water/fuel.
- Далее: guarded cryo departure/arrival → last mile → factory → tender fuel.

### 2026-09-21 — PH5-AB26CO: recovery cryo и предрейсовый fuel runway

- Backend LOCAL: исправный резервный caravan со станции32 забирает paid cryo,
  пока изношенный hull остаётся в ожидании ремонта; критический import получает
  адресный one-W drawdown и приоритет над local water relay.
- Ammonia export использует normal two-cycle floor и временный one-cycle recovery
  floor только до восстановления W10. Остаток3 допускает физический partial trip.
- Grid↔civic fuel не телепортируется: 120-секундный pipeline хранит in-transit
  cargo и receipt; обеспеченный factory input drawdown не опускает grid ниже
  canonical black-start floor10.
- Перед ammonia backhaul считается runway на route + dock +7200s service. При
  дефиците миссия fail-closed ждёт следующего физического cryo cycle.
- Проверено 54 связанными тестами и длинным recovery scenario; live/DB/Unity/APK
  не менялись.
- Далее: автономный повтор procurement/production до достаточного runway, затем
  backhaul и ремонт exact hull/crew.
## PH5-AB26CP — аварийный W-контур восстановления Теней (2026-09-21)

- Backend LOCAL: точный заказ `ammonia_cryo_ice` может временно опустить резерв
  Теней с `10 W` до recovery floor `7 W`; authority ограничена планом, ресурсом,
  суммой `≤3 W`, сроком и civic import hub.
- W физически перевозит существующий курьер; после settlement он получает
  receipt, освобождает грузовой hold и возвращается домой.
- Imperial `life_support_consumables` стал физическим запасным рационом
  каравана: заменяет `food:1`, но не отменяет `water_ice:1`.
- Длинный контур доказан до восстановления `10 W` через cryo production и
  reciprocal ammonia trade. `42/42` связанных тестов зелёные.
- Следующая граница: третий cryo/fuel cycle для профицита W, затем ammonia
  backhaul и точный ремонт изношенного hull/crew.

## PH5-AB26CQ — кредит восстановления и обнаружение сервисного тупика (2026-09-21)

- Backend LOCAL: Free Meridian выдаёт только подтверждённый физическим lot
  аварийный кредит на `ammonia_cryo_ice`; один конечный перевозчик доставляет
  один реальный W для заводской логистики, а точный план/lot защищены hash и replay claims.
- Аварийный долг ограничен количеством W, которое может добыть купленное топливо.
  Рыночную скидку и один логистический W Meridian учитывает как конечную инвестицию,
  а не как новый долг; mint, teleport и бесплатный товар запрещены.
- Частично успешный двухсменный цикл больше не считается полным простоем: если
  первая смена выпустила продукт, ранняя поставка второй смены не переносит весь
  следующий цикл. Полный простой по-прежнему начинает новый честный таймер.
- Сквозной прогон доказал physical forecast → credit → guarded caravan → last mile
  → factory input → `15 ammonia`; следующая выявленная граница — оба W-добытчика
  одновременно достигли condition80 и ждут `repair_kit + mechatronic_kit +
  thermal_coolant`.
- Синклит теперь может большинством 3/5 изъять один exact комплект из конечного
  докоррозионного utility recovery reserve. Решение расходует реальные предметы,
  открывает replacement debt и не разрешает произвольный target. Первый miner
  действительно проходит 7200-секундный service до condition100/energy24, но
  текущая реактивная заявка оставляет его на обратном маршруте уже после fuel
  depletion. Следующая граница — профилактический forecast до двойного износа.
- Read-only maintenance forecast считает полный горизонт `service + physical return
  + first W delivery`, отдельно resident/workforce/grid fuel и фактические запасы
  depot/grid/tender/factory output. Для текущего checkpoint он требует две
  физические партии cryo (`20`). Подписанный forecast напрямую ограничивает
  recovery-credit capacity; подмена required fuel или quantity ломает hash.
- Focused проверки forecast/credit/planner: `31/31` PASS; прежний 97-секундный
  repeat-cryo continuity test также PASS. Live/DB/Unity/APK не менялись.

## PH5-AB26CR — трёхлотовое восстановление добычи W (2026-09-21)

- Backend LOCAL: forecast включает физический lead time `credit → 32→36 → last
  mile → factory relay → production`; checkpoint требует `30 cryo`, а не `20`.
- Signed facility финансирует три разных physical lot по `10`; четвёртый draw
  запрещён. Plan, receipt, contract, payment и manifest остаются раздельными.
- Манифесты одного convoy делят конечный физический escort; он занят до release
  последнего reservation. Бесплатный патруль не создаётся.
- Три реальных W сверх резерва оплачивают три заводских рейса. Три партии дают
  `15 + 15 + 15 ammonia_propellant`; резерв `10 W` не расходуется.
- Решение Синклита 3/5 вводит 90% пищевое нормирование. Экономия фиксируется как
  `foodRationingDebt`, поэтому потребность не исчезает бесплатно.
- Первый новый W добыт и физически возвращён Meridian как частичный платёж.
  Storage остаётся `10 W`; остаток `5 W` погашается долгосрочно без голодания.
- Новый end-to-end scenario PASS; focused suite `29/29` PASS. Live/DB/Unity/APK
  не менялись.

## PH5-AB26CS — полный топливно-пищевой recovery-конвой Теней (2026-09-21)

- Backend LOCAL: профилактический forecast теперь покрывает одновременно топливо
  ремонта/возврата добытчиков и питание населения. Один физический convoy везёт
  ровно `120/120`: `40 ammonia_cryo_ice + 80 carbonaceous_rock`.
- Имперский target cryo поднят до `50`; после предшествующего расхода остаются
  четыре отдельные партии по `10`. У каждой свой lot, контракт, платёж и manifest,
  но все используют один конечный escort.
- `40 cryo` дают `60 ammonia_propellant`. Физические receipt: `15 + 15 + 15 + 3
  + 12`: три единицы остаются reciprocal reserve водной линии, двенадцать доходят
  жителям. Ресурс не телепортируется и не создаётся из таймера.
- `80 carbonaceous_rock` дают `160 food`. Еда физически поступает в depot и сначала
  погашает rationing debt. Остаток долга ограничен `4`, поэтому режим нормирования
  честно остаётся активным до следующей поставки.
- Подписанный food-runway authority разрешает ровно один временный W drawdown:
  стратегический запас кратко падает `10 → 9`, затем добыча возвращает `10`; первый
  новый W физически отправлен Meridian как начало погашения recovery debt.
- Полный сценарий PASS за ~129 секунд; итоговая смежная регрессия `90/90` PASS.
  Live/production DB/Unity/APK не менялись.
- Следующая граница: автономно заказать вторую пищевую партию, закрыть последние
  четыре ration units и продолжать очередь погашения без ручного сценарного шага.

## PH5-AB26CT — автономное продовольственное восстановление и W-репеймент (2026-09-22)

- Backend LOCAL: пищевое восстановление отделено от ремонта добытчика. Подписанный
  прогноз видит `foodRationingDebt`, физическую еду в depot, output lots и груз
  существующего пищевого корабля; после ремонта hull он всё равно может запросить
  следующую exact партию `80 carbonaceous_rock`.
- Канонический server planner теперь сам выпускает краткоживущее разрешение,
  сохраняет его на плане и передаёт промышленной закупке. Кредитный контракт,
  source lot, market quote, manifest и finite escort остаются связанными; обычный
  W-courier не перехватывает recovery-заказ.
- Recovery-credit и его единственный Meridian carrier стали постоянной world entity.
  `advanceResourceWorld` seed/advance двигает funding и погашение в общей транзакции.
- Repayment scheduler гасит контракты по `createdAtUnix, contractId`, перевозит не
  более `1 W` за рейс, использует только реально добытый после выдачи контракта W
  и никогда не опускает стратегический запас ниже `10`.
- `foodRationingDebt` теперь является явным сигналом reserve policy и входит в
  recovery target. Даже истечение hysteresis не снимает elevated mode, пока долг
  не погашен физической пищей.
- Целевой suite `57/57` PASS. Более широкий station-32/utility прогон подтвердил
  28 прежних цепочек; обновлённая физическая timing-проверка последней цепочки также
  PASS. Live/production DB/Unity/APK не менялись.
- Следующая граница: серверный end-to-end с двумя последовательными carbon lots и
  фактическим обнулением rationing debt; выход policy после нулевого долга и
  здорового hysteresis уже закрыт. Затем тот же persisted coordinator для cryo
  maintenance authority.

## PH5-AB26CU — повторяемое двухцикловое пищевое восстановление (2026-09-22)

- Backend LOCAL: добавлено исполняемое доказательство двух последовательных
  автономных recovery-циклов. При исходном долге `200` две физические партии по
  `80 carbonaceous_rock` производят и доставляют по `160 food`, закрывая
  `200 → 40 → 0` и оставляя ровно `120 food` — один цикл питания 720 жителей.
- Каждый проход заново получает signed forecast и distinct authorization,
  recovery contract, source lot, manifest, hub unload, factory input, production
  и freighter delivery receipt. Replay credit/manifest/hub receipt не создаёт
  второй товар и не повторяет списание.
- Persisted factory carrier выбирает exact contract-bound carbon lot и атомарно
  расходует по `1 W`; carbon станции меняется `160 → 0`, стратегический W
  `12 → 10`. После второй поставки forecast становится `food_recovery_complete`
  и не разрешает третью партию.
- Новый integration test `1/1`, связанный suite `63/63`, syntax checks PASS.
  Live/production DB/Unity runtime/APK не менялись. Следующая граница — preventive
  cryo coordinator и длительный конкурентный world-clock.

## PH5-AB26CV — профилактический cryo runway Сердца Энергии (2026-09-22)

- Backend LOCAL: новый независимый forecast заранее вычисляет, хватит ли физического
  ammonia на полный путь station32→hub→factory→fuel ship→Power Heart tender и ещё
  один civic reserve cycle. Исправность или ремонт W-добытчиков больше не является
  условием предупреждения энергетического дефицита.
- Depot, grid buffer, tender/grid-transfer cargo, output lots и ship cargo считаются
  готовым топливом. Только парные `10 cryo + 30 water`, уже находящиеся в factory,
  hub или carrier custody, считаются будущими `15 ammonia`; бумажный заказ не входит.
- При buffer48 и пустом pipeline authority измеряет `30 cryo`. Persisted planner
  автоматически подписывает этот объём, поэтому elevated policy не урезает заказ
  до generic `10`. Дальнейший путь остаётся обычным recovery-credit/guarded-freight/
  physical-production контуром без mint, teleport или free spawn.
- Новый suite `4/4`, связанный recovery suite `83/83` PASS. Live/production DB/
  Unity runtime/APK не менялись. Следующая граница — accelerated no-blackout proof.

## PH5-AB26CW — физическое защитное окно Power Heart (2026-09-22)

- Backend LOCAL: signed cryo forecast замкнут через exact station32 lots,
  recovery credit, guarded freight, last mile, factory inputs/production, crewed
  ammonia delivery и автономный Power Heart tender. Все реальные grid cycles
  внутри signed horizon проходят без shortage; поздний хвост честно требует
  следующего rolling forecast.
- Одноразовая signed authority разрешает tender физически потратить только `1 W`
  из резерва `10→9` при подтверждённом fuel deadlock. Reserve debt запрещает
  повтор до физического восстановления `9→10`; pickup/repayment имеют receipts.
- Persisted planner устанавливает authority на Power Heart в DB-транзакции.
  Никакие W, fuel, cargo, hull или NPC не создаются бесплатно.
- Влияние: M05 production, M09 physical logistics, M10 energy, M13 trade/W custody,
  M17 finite population needs, M30/M33 autonomous faction decisions.
- Проверено: long `1/1`, focused `52/52` PASS. Live/DB/Unity/APK не менялись.
  Следующая граница — второй distinct rolling cryo cycle без post-horizon blackout.

## PH5-AB26CX — station-safe handoff при pending service (2026-09-22)

- Backend LOCAL: last-mile carrier с `utilityServiceMission.awaiting_inputs` может
  завершить один exact manifest, уже прибывший на station36 для civic input hub.
  Crew, timed load/unload, custody и replay guards обязательны; route energy,
  provisions и wear не списываются, потому что destination физически на станции.
- Второй handoff, remote target и активный `servicing` не обходят ремонт. После
  передачи service mission остаётся открытой.
- Выполненный civic W commitment очищается из active state и сохраняется один раз
  в audit history с plan/carrier/release reason/actual W spent.
- Влияние: M05 production, M09 physical logistics, M10 energy, M13 W custody,
  M16 wear/service, M17 finite crew, M30/M33 autonomous scheduling.
- Проверено: `15/15` focused и repeat-cryo `1/1` PASS. Live/DB/Unity/APK unchanged.

## PH5-AB26CY — перекрывающийся rolling forecast Power Heart (2026-09-22)

- Backend LOCAL: signed forecast теперь различает раннее обновление
  `renewAtUnix` и точный конец защиты `protectedUntilUnix`. Между ними всегда
  остаётся полный срок физической поставки, поэтому второй заказ стартует до
  истечения первого окна, а не после blackout.
- Capacity authorization истекает вместе со своим forecast и не даёт провести
  позднее финансирование по старому расчёту.
- Исполняемый расчёт: начальные `12 fuel` требуют `40 cryo`; физические
  `40 cryo + 120 water` оставляют новый заказ `20 cryo`; суммарные
  `60 cryo + 180 water` дают статус ready без третьего заказа.
- Влияние: M05 production, M09 physical logistics, M10 energy, M13 trade/W
  custody, M30/M33 autonomous planning.
- Проверено: quick `53/53`, full physical recovery `1/1` PASS. Live/DB/Unity/APK
  не менялись. Следующая граница — второй distinct lot/credit/manifest/convoy в
  одном долгом world-clock прогоне.

## PH5-AB26CZ — второй физический rolling procurement (2026-09-22)

- Backend LOCAL: первый convoy сохраняет настоящий checkpoint в `renewAtUnix`.
  После фактического расхода воды и топлива остаточный прогноз требует `30 cryo`,
  а не идеальные unit-test `20`.
- Империя производит новые physical lots с raw/production/export provenance.
  Scoped экспорт завершает уже прибывшие customs acknowledgements, освобождая
  конечный транспорт, но не создаёт посторонних новых заказов.
- Station-32 source claims становятся долговечными FIFO-списаниями lot-ledger,
  сохраняя replay evidence. Три свежих source receipts получают три distinct
  W-credit contracts и freight manifests на суммарные `30 cryo`.
- Аварийное восстановление W допускает только signed physical `9→10`; в полном
  прогоне добытчики успели восстановить резерв сами, поэтому лишний emergency W
  не был потрачен.
- Влияние: M05 production, M09 physical logistics, M10 energy, M13 W custody,
  M16 transport/service, M30/M33 autonomous planning.
- Проверено: rolling `1/1`, base long `1/1`, linked `33/33` PASS. Live/DB/Unity/
  APK не менялись. Следующая граница — caravan 32→36, last mile, `30+90→45 fuel`
  и доставка Power Heart внутри второго окна.
## PH5-AB26DA — физическая rolling delivery Power Heart (2026-09-22)

- Existing Free Meridian caravan autonomously carries three distinct manifests
  from station 32 to station 36; the scenario does not force or spawn a hull.
- Last-mile receipts preserve every 10-unit cryo lot into the civic hub.
- Each blocked hub→factory trip may receive one physical W top-up bound to one
  goods contract; external W import reconciles custody and cannot replay.
- The controller observes the world at most every 300 game seconds so reserve
  blockers are handled before essential needs are exhausted.
- Causal lineage proves `30 cryo → 45 ammonia_propellant`; depot delivery plus
  protected factory output reserve must equal 45.
- First causal fuel lands inside the signed Power Heart window and no shortage
  occurs through completion. Backend LOCAL only; no Unity/APK/live mutation.

## PH5-AB26DF — первый физический образец T5 research (2026-09-22)

- `6 standard_energy_cell` проходят M05 Imperial production, M09 Station 32 /
  caravan / last mile, M13 physical W custody и попадают в M20 T5 research.
- Freight target требует live research state и ограничивает груз открытым deficit;
  статический allowlist не разрешает переполнение.
- Неполный комплект остаётся inventory, technology receipts = 0.
- Один finite caravan, escort и carrier переиспользуются; teleport/mint отсутствуют.
- Проверено `33/33 PASS`. Backend LOCAL; live/DB/Unity/APK unchanged.
- Следующая граница: остальные T5 samples, workforce/energy/needs и timed completion
  без model `payAndDeliver`.

## PH5-AB26DG — автономное финансирование T5 через рост добычи (2026-09-22)

- M13 market/W custody оценивает payable T5 plans; M30/M33 Synod сравнивает их
  с free W над стратегическим резервом.
- При `155 required / 87 reachable` система не ослабляет цену и не создаёт W.
  Balanced growth уступает Council vote за следующий M07 `bonegnawer_miner`.
- Proposal хранит required/shortfall/plan IDs, но `tungstenSpent=0`; hull, project
  и crew появляются только после последующей физической цепочки.
- Focused `3/3`, linked `16/16 PASS`. Backend LOCAL; live/DB/Unity/APK unchanged.
- Следующая граница: approval → physical miner BOM → timed build/deployment →
  дополнительная добыча → полный доступный research bundle.

## PH5-AB26DH — поэтапный капитал нового добытчика (2026-09-22)

- M07/M13/M17/M30/M33 теперь различают голый порог miner `96–99 W` и полный
  безопасный envelope `133–136 W`.
- Capital program не mint/escrow: он задаёт порядок transport service23 → hull56–57 →
  crew training30–32 → operations14 при отдельном reserve10.
- M13 procurement оплачивает service transports до expansion hull, поэтому добыча
  может продолжаться между этапами и весь капитал не обязан лежать одновременно.
- M12 finite guarded route больше не считает одинаковый recurring demand общим
  convoy; shared escort разрешён только signed recovery authorization.
- M13 будущий ammonia-works demand создаёт measured hold, а station32 outbound
  расходует собственные Meridian lots до foreign export provenance; это сохраняет
  exact feedstock будущей физической стадии без общего warehouse lock.
- Linked `107/107` и long reserve-training `1/1 PASS`; live/DB/Unity/APK unchanged.
- Следующая граница: единый executable proof до deployment142 и первой W-партии G+1.

## PH5-AB26DO — Power order → Imperial production (2026-09-26)

- M10/M30 persisted Power Heart order продолжает тот же blackout через M05:
  Imperial raw expeditions, recipes, inter-complex logistics и finite export
  transport создают новую order-bound партию на станции 32.
- M09 provenance continuation учитывает crew route/service consumption и обычные
  caravan market loads относительно immutable checkpoint receipt IDs.
- Order достигает `station_fulfilled` только после exact physical unload; stock,
  W, energy, hull и NPC не создаются планировщиком.
- Quick `2/2`, полный `3/3 PASS`, long `211.4 s`. Backend LOCAL; live/Unity/APK
  unchanged. Следующая граница — M13 W settlement и 32→36→factory→tender.

## PH5-AB26DP — lineage rolling-заказа (2026-09-26)

- M05→M09→M13 physical lot сохраняет `rollingOrderId` и generation через station
  ledger, procurement plan, W-bound manifest, delivery receipt и hub.
- M09→M06 factory input и production output сохраняют нормализованный
  `sourceRollingOrders`; подмена lineage меняет request hash и отклоняется.
- Проверено `68/68`, `67/67` и real-order long `3/3` (`211.6 s`) PASS.
  Backend LOCAL; live/Unity/APK unchanged.

## PH5-AB26DQ — rolling-order → W procurement (2026-09-26)

- M10 persisted order хранит подписанную пару cryo/water recovery authorizations,
  связанную с exact M30 forecast и его сроком.
- M13 mainline planner раскрывает authorization только после реальной M05
  order-bound выгрузки и статуса `station_fulfilled`; active/expired/mismatched
  order остаётся заблокированным.
- Старые сохранения без rolling-order entity совместимы. Мост не создаёт W,
  inventory, transport, energy, hull или NPC.
- `35/35` focused и `137/137` linked PASS. Backend LOCAL; live/Unity/APK unchanged.

## PH5-AB26DR — persisted order → Power Heart cycle (2026-09-26)

- M10→M05→M13→M09→M06→M30 один persisted generation проходит без reset:
  Imperial production, station32 lot, signed W settlement, восемь guarded
  manifests, civic hub, factory custody/production, tender и consuming grid tick.
- Имперский upstream и Shadow civic needs идут по общему clock; только exact
  `station_fulfilled` обновляет bounded downstream authorization.
- `60 fuel` сохраняются в depot/factory/reciprocal custody; `9 fuel` в carrier
  учитываются как физический in-transit груз.
- `65/65` focused и независимый full-cycle `1/1 PASS` (`233.2 s`). Backend LOCAL;
  live/DB/Unity/APK unchanged.

## Live civilization observer + scheduler recovery (2026-10-04)

- Developer Unity observer читает `GET /dynasty/world/civilization/live-status` и
  показывает только authoritative durable state Империи Соларис и Союза Вечных Теней.
- Backend observer и маршрут LIVE; Unity source LOCAL/compiled, APK unchanged.
- Station 32 не расходует numeric stock без spendable lot provenance: караваны ждут
  физическую оплаченную еду вместо rollback world tick.
- Раненые Shadow NPC сохраняют личности; fixed fleet, mainline carrier и W miners
  переходят в `understaffed`/`crew_missing`, не mint-ят замену и не останавливают мир.
- Live подтверждение: `tick_sequence 11626 -> 11630`, `consecutive_failures = 0`,
  `last_error = ''`.
- Длинный LOCAL accelerated scenario дошёл до `gameUnix=247255` и выявил следующий
  отдельный conservation blocker: `paused mining fuel or hygiene was minted`.

## MINER fresh-receipt service-needs escrow (2026-10-07)

- Dependency delta для существующей civic/miner-service цепочки: физический
  collector unload → surplus выше live floor → exact owner/job/yard sub-custody
  → canonical kit/energy admission → 7200-second service. Новых M ID не вводится.
- Backend `services/eternal-shadows-service-needs-escrow.js` подключён к
  `ant-nest-civic-sustainment`, `ant-nest-tungsten-extraction` и существующему
  `dynasty-world.advanceResourceWorld` transaction/advisory lock160016.
- `SHADOW_MINER_SERVICE_NEEDS_ESCROW` default off; JSONB v1 additive/lazy без
  backfill/opening-stock/synthetic receipt. Только два canonical W-miners,
  fresh receipt replay guard, atomic reserve/consume/cancel, drain rollback.
- Targeted final-code189 PASS и relevant17-file PASS; реальный PostgreSQL
  BEGIN/TEMP/ROLLBACK smoke остаётся deployment gate. LOCAL, live enable не
  выполнен; courier procurement, Unity runtime/assets и APK не входят в срез.
- KDN/manifest: backend
  `docs/kdn/library/decisions/shadow-miner-live-service-needs-escrow-2026-10-07.md`.

## Courier kit local-return ownership (2026-10-07)

- LOCAL runner dependency delta: original paid kit/source/manifest authorization
  → physical yard unload → same carrier/task prepaid empty return → exact return
  receipt retirement. Goods delivery alone no longer drops route ownership.
- Existing allow-set guard remains unchanged; no late manifest admission, new W,
  reassignment or teleport. Owner/source/payment/return tamper and competing-route
  regressions pass with targeted8-file/relevant18-file suites.
- Fresh passed346033/360215, then courier job2 completed355062 after7200s.
  Next terminal360291 broker34→35 was proved as canonical1W recovery repayment
  (pickup360141/load360186/unload360291, conserved source); funding now uses the
  existing strict receipt/no-decrease verifier instead of stale equality.
  Final fresh continuation/horizon379238 remains unproved. Courier procurement is not
  a live deployment slice. No Unity code/assets or APK change.
- Evidence and scope: backend
  `docs/memory/shadow-courier-kit-local-return-ownership-2026-10-07.md`.

## Emergency medical bootstrap (2026-10-07, LOCAL/default-off)

- Dependency: finite Station-32 Gene Archive clinicians (remote information only)
  + exact existing aid-tender onboard cells → timed Shadow infirmary recovery.
- No NPC transfer, medicine stock mint, free healing or teleport is permitted.
  Every completed course creates a negative obligation that later physical receipts
  repay before normal availability. Live deployment requires a fresh baseline audit.
- M35 dependency closure uses existing M17/M30/M32 physical systems: signed demand and
  quote fix `2 medicinal_concentrate = 1 W`; one exact Station32 provenance lot is
  reserved against competing routes; one existing live four-crew caravan plus one
  existing combat-ready escort perform timed load, canonical transit and depot unload.
  Stock0 is `blocked_upstream`; neither depot stock nor settlement exists before unload.
- Exact arrival repays bootstrap medicine principal before residual depot availability.
  Its immutable W principal is physically repaid once through existing courier3603;
  foreign/tamper/replay/competing evidence fails closed. Neodymium bridge semantics are
  unchanged. Backend hooks: `free-meridian-eternal-shadows-medical-broker-bridge.js`,
  `free-meridian-station-32-lot-ledger.js`, `eternal-shadows-w-payment-courier.js`,
  `dynasty-world.js`. Unity runtime/assets remain unchanged.
- Evidence: backend `docs/memory/shadow-emergency-medical-bootstrap-local-2026-10-07.md`.

## Shadow emergency civic water last mile (2026-10-11, LIVE)

- M17/M30/M32 dependency closure: an already paid and physically unloaded
  `water_ice` lot at `ant-nest-civic-import-hub-36` may be diverted to the
  empty civic sustainment depot only during a zero-water emergency.
- The existing `ant-nest-civic-input-carrier-03` performs timed load45,
  outbound180, unload45 and return180; no new hull or NPC is spawned.
- Each trip spends exactly 1 physical W above reserve10 and 2 installed energy
  units transferred from the existing mainline carrier while preserving its
  reserve4. Hub lot, cargo and depot stock remain mutually conserved.
- Replay-safe receipts bind the exact upstream receipt/claim, W debit, energy
  transfer and depot unload. Mission identity uses deterministic field order so
  PostgreSQL JSONB key reordering cannot invalidate custody.
- LIVE proof: first lot30 left the hub, depot water rose `0→30`, cumulative
  delivered water `30660→30690`, W `1801→1800`, carrier energy `20→18`; the
  empty carrier entered the physical return leg. Active image:
  `game-backend:shadow-emergency-water-last-mile-fix2-20261011`.
- Backend evidence: `docs/memory/shadow-emergency-water-last-mile-live-2026-10-11.md`.
### 2026-10-12 — фракционный флот Теней в живом read-model

Боевой `GET /dynasty/world/eternal-shadows/state` теперь передаёт в Unity реальные
сохранённые корпуса курьера лазарета, W-курьера и снабженца Ковчега. Это read-only
проекция существующих сущностей с серверными координатами, HP и статусом; корабли,
груз и ресурсы не создаются. Следующий визуальный пробел — эскорты Свободного
Меридиана и несколько имперских mobile entity types в общем heartbeat.
### 2026-10-12 — мобильные силы фракций в Unity

Unity heartbeat отображает 32 реальных эскортных катера Свободного Меридиана по
серверному доковому/походному строю, с persistent капитанами и HP. Также подключены
имперский конвой населения, транспорт переброски личного состава и экспедиционный
заправщик. Никакой клиентский декоративный spawn не используется; отсутствующая,
уничтоженная или неразмещённая сущность не рисуется. Backend contract выпущен live,
Unity source проверен сборкой с нулём ошибок.
### 2026-10-12 — флот жизнеобеспечения Теней

Три конечных судна пищи, воды и аммиачного топлива теперь входят в live read-model
секторов 36/142/143 и отображаются существующим спрайтом сборщика Завета. Их 18
закреплённых NPC сейчас действительно находятся без сознания в canonical population
registry, поэтому суда видимы, но честно помечены как ожидающие медицинского
восстановления. Автоматического лечения или подмены экипажа не добавлено.

### 2026-10-12 — фракционная реабилитация транспортного резерва Империи (LOCAL)

Три существующих пилота `003–005`, которые в live имеют 0 HP, получили persisted
follow-on priority. Он не смешивает фракционные кадры: identity scope остаётся
`empire_solaris`, передача другой организации запрещена. После завершения основной
аварийной линии пациентов по одному принимает существующий `ImperialResidentClinicalCare`:
общая скорая, transport binding, койка, physical supplies, рыночная закупка, grid,
таймер и государственный medical debt не дублируются. Priority завершается только
при успешном canonical clinical outcome и authoritative 100 HP/fit-for-duty. Backend LIVE
в fix25; строка priority ожидаемо не создана до завершения основной emergency lane.
Unity/APK unchanged. Evidence: backend
`docs/kdn/library/decisions/imperial-transport-reserve-medical-recovery-2026-10-12.md`.

### 2026-10-12 — совет маршрутов Свободного Меридиана (LOCAL)

Дефицит двух готовых эскортов теперь создаёт persisted faction-level решение и
исполнительный мандат. При боевой потере он привязан к точной генерации корпуса,
обломкам, спаскапсуле и lifecycle incident; при обслуживании использует существующий
корпус. Совет не создаёт корабль, экипаж или ресурсы: расследование, спасение,
лечение, складской BOM, механик, один стапель, время и G+1 остаются физическими.
Возврат двух готовых эскортов закрывает мандат route-release receipt. Backend LIVE
в образе `game-backend:free-meridian-strategic-control-fix26-20261012`,
Unity/APK unchanged. Evidence: backend
`docs/kdn/library/decisions/free-meridian-strategic-control-2026-10-12.md`.

### 2026-10-12 — физический сервис Солнечного Вектора (LOCAL)

После перехвата корабль Вектора не получает автоматическое пополнение: sector-114
service depot публикует hull-bound demand на 2 energy cells, 3 ammunition и один
repair kit. Существующий капитан спасательного судна обслуживает один корпус 600
секунд; входы допустимы только по sealed physical load/unload provenance. Destroyed
hull не лечится, replay не удваивает поставку, пустой склад остаётся пустым. Следующий
слой — физический снабженческий рейс до 114. Backend LIVE в образе
`game-backend:solar-vector-physical-service-fix27-20261012`, Unity/APK unchanged.
Evidence: backend
`docs/kdn/library/decisions/solar-vector-physical-service-2026-10-12.md`.

### 2026-10-12 — имперское снабжение базы Солнечного Вектора 114 (LIVE)

M09/M12/M17/M21/M33/M34: hull-bound demand сервисного депо теперь создаёт точные
внутренние Imperial logistics missions только для `standard_energy_cell`,
`basic_defensive_ammunition` и `repair_kit`. Конечный receiver базы 114 летит от
своего узла к центральному складу и возвращается по каноническому route graph;
lot резервируется, грузится, перевозится, выгружается и подтверждается существующим
industrial ledger. Только после acknowledgement lot выводится из имперского custody
и превращается в sealed delivery receipt сервисного депо. Station32, mint, free spawn,
teleport и повторное зачисление исключены. Exact-image focused/adjacent `22/22 PASS`;
production `game-backend:solar-vector-industrial-supply-fix28-20261012` имеет HTTP200,
restart0 и persisted finite receiver в114; supply missions сейчас0, потому что все
четыре корпуса Vector исправны и demands честно пусты. Unity/APK не изменены. Evidence: backend
`docs/kdn/library/decisions/solar-vector-imperial-industrial-supply-2026-10-12.md`.

### 2026-10-12 — физическая замена потерянного корабля Солнечного Вектора (LIVE)

M09/M12/M17/M19/M21/M33/M34/M35: один подтверждённо destroyed корпус Вектора
открывает один persisted replacement order. Имперская военная верфь4 должна получить
и списать exact physical BOM, зарезервировать энергию и квалифицированных работников,
а `imperial_fleet_reserve` — конечных подходящих капитана и инженера из реестра
населения. Старый hull остаётся health0/destroyed; после build time создаётся отдельный
G+1 hull с unique ID и commissioning receipt. Он проходит только mutual hops
`4→11→24П→16→114`, сохраняя receipt каждого перехода, и становится доступен лишь
на базе114. Нулевые BOM/energy/personnel, collision и replay fail closed; mint,
revive, free spawn и teleport запрещены. Локально focused+adjacent `91/91 PASS`,
exact-image backend-only `20/20 PASS`; два Unity asset/source assertions закономерно
не исполняются внутри backend-only Docker context и прошли локально. Production
`game-backend:solar-vector-replacement-fix29-20261012`: HTTP200, restart0, четыре
исправных foundation hull в114 и честный idle program с0 orders. Unity/APK не изменены. Evidence: backend
`docs/kdn/library/decisions/solar-vector-physical-replacement-2026-10-12.md`.

### 2026-10-12 — боевая потеря Солнечного Вектора (LIVE)

M16/M17/M21/M23/M33/M34/M35: `solar_vector_service_ship` получил детерминированную
server combat identity и доступен как цель только будучи видимым live NPC hull в
явной зоне риска. Player combat, доведший HP до0, необратимо сохраняет старый hull,
один exact-cargo `ship_wreck` и sealed loss evidence. Весь конечный экипаж, включая
капитана, эвакуируется через существующую имперскую escape capsule той же identity;
offline/player inventory исключён. Combat transaction не строит замену — следующий
обычный scheduler tick передаёт подтверждённую потерю LIVE replacement-program.
Replay не дублирует wreck/pod, проекция мира не оживляет hull. Focused lifecycle
`21/21 PASS`, расширенный adjacent локально `138/138 PASS`. Production
`game-backend:solar-vector-combat-loss-fix30-20261012`: HTTP200, restart0, scheduler
75952/failures0; все4 исправных hull получили persisted combat profiles, ни один не
был искусственно уничтожен. Unity/APK не изменены. Evidence: backend
`docs/kdn/library/decisions/solar-vector-authoritative-combat-loss-2026-10-12.md`.

### 2026-10-12 — physical-execution ledger фракций (Backend LIVE)

M17/M21/M33/M34: общий faction intent ledger получил backward-compatible managed
execution contract: immutable payload/hash, instance, canonical executor binding,
expected outcome, progress и sealed execution receipt. Один confirmed Solar Vector
loss generation создаёт один deterministic intent, связанный с уже существующим
replacement order; blocker/build/commission/hops лишь обновляют `executing`, а
`fulfilled` разрешён только exact `stationed_at_114` receipt с вложенными sealed
commissioning и всеми hop evidence. Тот же ID с другим payload, cross-generation,
подменённый receipt и terminal regression fail closed. Тени больше не могут
переписать fulfilled/failed/cancelled обратно в approved. Ресурсы и hull state не
дублируются в ledger. Focused linked `44/44 PASS`, полный relevant run `65/65 PASS`,
exact-image `44/44 PASS`. LIVE image
`game-backend:faction-execution-ledger-fix31-20261012`: HTTP200, restart0,
PostgreSQL schema migration подтверждена; сохранены `718 fulfilled` и `1 approved`,
scheduler `76020→76021`, failures0. Backup SHA-256
`35b7fca37dd25ea1410ca11d3ed5b053e23e6cc70fff2ef83625cbb7d0de1152`.
Unity/APK не изменены. Evidence: backend
`docs/kdn/library/decisions/faction-physical-execution-ledger-2026-10-12.md`.

### 2026-10-12 — решение Совета Теней → физический флот (Backend LIVE)

M12/M17/M19/M21/M30/M32/M33/M34: существующий approved intent Совета для
положительного fleet target детерминированно связывается с уже открытым Shadow fleet
expansion project, а не создаёт второй project, W, BOM, NPC или hull. Execution
progress отражает реальные W-barter/BOM demands, finite workforce/captain/crew,
timed energy/needs-backed stages и existing deployment order с mutual route/hops.
`fulfilled` выдаётся только по sealed receipt exact stationed hull: вложены sealed
commissioning, stationing и все hop evidence; incomplete BOM, transit, loss или
подмена остаются `executing`. Legacy approved intent принимается только при полном
совпадении identity, затем immutable payload конфликтует при изменении. Terminal
state не bind-ится повторно, а Council approval больше не откатывает executing/
terminal. Focused+adjacent `65/65 PASS`, exact-image changed-path `52/52 PASS`,
полный PostgreSQL rollback smoke PASS. LIVE image
`game-backend:shadow-faction-execution-fix32-20261012` (digest
`sha256:41b3a6385ddff3ef51958f5e4688ff22175516d30878d5bd082394f3e090be74`):
HTTP200, restart0, scheduler `76101→76103`, failures0. Intent третьего
`bonegnawer_miner` теперь `executing` и ждёт physical BOM `0/11`, затем 3 работников
и 7 crew; execution receipt отсутствует, бесплатного результата нет. Backup SHA-256
`8f18cc7c6bed8c466c019231582d57b61e539a30f234f9a392a2aa1cbdecdca6`.
Unity/APK unchanged. Evidence: backend
`docs/kdn/library/decisions/eternal-shadows-faction-physical-execution-2026-10-12.md`.

LIVE observation 2026-10-12 03:42 UTC: project BOM `0/11` ждёт не W, а имперского
export pilot. Марен (75 HP) проходит 4/4 timed treatment до 04:08:48 UTC; два
резервных пилота 0 HP/unconscious. Export hull, Shadow 1794 W и last-mile исправны,
Station32 lots пяти нужных компонентов пока0. Система оставлена проходить физическое
лечение; обход logical time/HP/finite NPC не добавлялся. Linked chain `142/142 PASS`.

### 2026-10-12 — согласование длинной физической логистики Теней (Backend LOCAL)

M05/M09/M12/M17/M30/M32: continuation больше не теряет authoritative physical
evidence из-за устаревших derived-полей. Подписанный roster Power Heart восстанавливает
только отсутствующий `staffActive`, но не явный медицинский ноль; явный
`reservedBy:null` окончательно освобождает finite Imperial escort. Экспортный док32
исключён из generic HUB-surplus поиска, поэтому выгруженный lot не возвращается на
центральный склад до customs acknowledgement. Исчерпанный research sample повторно
запускает canonical Imperial raw→production→transport→Station32 upstream и принимает
только новые export receipts. Mint, spawn и teleport не добавлены. Exact `3/3 PASS`,
adjacent `69/69 PASS`, full composed `2/2 PASS`; deploy/Unity/APK не выполнялись.
Evidence: backend
`docs/kdn/library/decisions/shadow-long-logistics-reconciliation-2026-10-12.md`.
Срез LIVE на backend image `game-backend:shadow-logistics-reconciliation-fix33-20261012`:
HTTP 200, restart 0, scheduler без ошибок. Stale Power Heart roster, security reservation
и export-dock custody больше не блокируют длинную цепочку; текущий честный live blocker —
нулевое имперское производство пяти компонентов физического BOM теневого добытчика (0/11).

Единая проекция армий фракций LIVE: authenticated read-only endpoint
`GET /dynasty/world/factions/armed-forces` различает боеготовые корпуса, транзит,
ремонт/повреждения, физическую очередь постройки, корабли без экипажа и потери, а также
finite personnel reserve Империи и Теней. Отсутствующие источники остаются `unknown`,
не нулём. Решение:
`docs/kdn/library/decisions/faction-armed-forces-projection-live-2026-10-12.md`.

2026-10-12 Backend LIVE: эта же проекция теперь отдельно показывает 32 физических
эскорта Вольного Меридиана и 15 патрулей Инквизиции. Торговые караваны не считаются
боевым флотом; очередь Меридиана берётся только из escort job/incident станции32.
Отсутствующие кадровый резерв Меридиана и кадровый/строительный контур Инквизиции
остаются `unsupported/null`, без синтетических нулей. Решение: backend
`docs/kdn/library/decisions/faction-armed-forces-meridian-inquisition-2026-10-12.md`.

Кадровый контур Чёрной Орбиты LIVE: семь действующих и семь резервных поимённых
капитанов приняты в конечный authoritative registry без создания новых NPC. Потеря
рейдера, спаскапсула, возвращение, плен и назначение на физически построенный корпус
сохраняют одну личность; новый корпус не становится боеспособным без точного капитана.
Общая проекция армий показывает этот резерв и состояние `captive`. Решение:
backend `docs/kdn/library/decisions/black-orbit-finite-personnel-live-2026-10-12.md`.

Капитаны Солнечного Вектора LIVE: четыре уже существовавших G1 NPC приняты в общий
Имперский population registry подписанной идемпотентной миграцией без mint. Каждый
корабль связан с точным roster/assignment; потеря корпуса переводит того же капитана в
спаскапсулу. Финальная сверка после всех Imperial-state writers защищает миграцию от
same-tick overwrite. Общая проекция армий показывает Вектор как подмножество
Имперского finite reserve: четыре корпуса и четыре назначенных капитана. Решение:
backend `docs/kdn/library/decisions/solar-vector-imperial-personnel-adoption-live-2026-10-12.md`.
# 2026-10-12 — Shadow faction emergency medical recovery

Союз Вечных Теней сохраняет finite assignment 32 медиков даже при массовом
`medical_hold`. Один receipt-bound живой и находящийся в сознании медик с
`medicine >= 40` теперь поддерживает ровно одну аварийную лечебную линию; полная
мощность не возвращается до восстановления штата. Курсы остаются физическими:
1800 секунд, энергия, нужды смены и `medicinal_concentrate`. Пустой склад
публикует `medicinal_concentrate_unavailable`, не создавая лекарство.

# 2026-10-12 — Faction force composition

Общий read-only контракт вооружённых сил schema v2 сохраняет `ships` как все
флотские активы и дополнительно публикует `combatShips` и `supportShips`. Для
Теней патрули/стражи отделены от каравана, aid tender и трёх ресурсных судов; для
Чёрной Орбиты ударные роли отделены от cargo/salvage, для Солнечного Вектора —
interceptor/escort от rescue. Все счётчики выводятся только из физических world
entities и не меняют состояние мира.

2026-10-15 Unity LOCAL: `DLWFactionArmedForcesRuntime` подключает schema v2 к
ландшафтной панели «СИЛЫ» (3×2 карточки) и показывает все шесть контуров:
Империю, Союз Теней, Чёрную Орбиту, Солнечный Вектор, Вольный Меридиан и
Инквизицию. UI использует только authenticated server-authoritative counters,
разделяет combat/support, readiness/transit/service/uncrewed/lost и сохраняет
`unknown`/`unsupported` вместо выдуманного нуля. Hardcoded визуальный патруль не
является доказательством боеготовности; например, корпус без капитана остаётся
`uncrewed`. Bootstrap: `DLWOnlineWorldRuntime`; статическая проверка:
`Tools/Tests/Test-DLWFactionArmedForcesRuntime.cjs`.

Тот же runtime теперь фоново публикует freshness-bounded heartbeat (45 секунд) по
шести scopes. `DLWImperialPatrolRuntime` относит корабли Инквизиции к
`imperial_inquisition`, остальные legacy-имперские патрули к `empire_solaris` и
обратимо скрывает визуалы/коллизии при offline, unknown, устаревшей сводке либо
`combatReady=0`. Число показанных кораблей не превышает подтверждённый сервером
combat-ready count; C# build завершён без ошибок. Это агрегатная привязка: exact
ship-ID heartbeat добавлен следующим срезом: backend schema v2 теперь публикует
additive `identities` по ready/transit/service/uncrewed/lost. Unity сопоставляет
визуалы Инквизиции с физическими `inquisition-patrol-300…314` и показывает только
ID из `combatReadyEntityIds`. Для старых имперских визуалов без доказанного canonical
соответствия остаётся ограниченный агрегатный fallback — ложные ID не синтезируются.

# 2026-10-12 — Shadow immutable W obligation and physical refund

W-заказ Теней фиксирует dispatch-time котировку, exact source lot и сумму W;
рыночный tick во время полёта больше не меняет уже принятое обязательство. Если
точный товарный lot физически исчерпан до settlement, сервер не подменяет его
другим stock: курьер возвращает тот же W-груз по времени маршрута, склад получает
его только после receipt, старый план отменяется, а planner выбирает новый lot.
Live proof: 21 W `1794 -> 1815`, courier cargo `21 -> 0`, новый water plan ordinal 4
на другом receipt-bound lot. Backend decision:
`docs/kdn/library/decisions/shadow-w-immutable-obligation-and-physical-refund-2026-10-12.md`.

# 2026-10-12 — Shadow W exact-lot hold LIVE

Отправка W Союза Вечных Теней теперь атомарно удерживает точную товарную партию
Station 32. Рынок, производство и параллельный заказ не могут забрать её во время
полёта курьера. Успешный settlement переводит hold в физический freight claim;
неуспешный освобождает его только после receipt обратной доставки того же W.
Production fix44: exact image `45/45`, длинные physical цепочки `36/36`, HTTP 200,
restart 0, scheduler failures 0. Mint, teleport, free spawn и подмена lot запрещены.

# 2026-10-14 — Inquisition finite personnel demand LIVE

15 физических патрулей Инквизиции больше не считаются боеготовыми без капитанов:
все получили `crewRequired=1`, честный `uncrewed` и устойчивые требования в
Имперскую академию резерва (`piloting 10`, `investigation 10`). Академия использует
только конечных resident, физические припасы, энергию, инструктора и реальное время.
Live: 15/15 demand observing; допустимые кандидаты пока medical hold/unavailable,
поэтому NPC не созданы и корабли не активированы. Backend decision:
`docs/kdn/library/decisions/inquisition-finite-personnel-demand-live-2026-10-14.md`.

# 2026-10-14 — Black Orbit finite shipwrights LIVE

Семь механиков Чёрной Орбиты больше не являются числовым параметром тайника. Это
семь persistent NPC с HP, здоровьем, профессией `raider_shipwright`, точным
назначением и физическим присутствием в секторе 102. Отсутствие, плен или болезнь
останавливают конечное рабочее время строительства; до допуска механика сырьё не
списывается. Старые тайники мигрируют без потери груза. Live: 7/7 механиков и 7/7
тайников подтверждены, scheduler failures 0. Backend decision:
`docs/kdn/library/decisions/black-orbit-finite-shipwrights-live-2026-10-14.md`.

# 2026-10-15 — Imperial external clinical support LIVE

Два существующих специалиста Свободного Меридиана физически доставлены из
сектора 32 в имперскую клинику существующей скорой по маршруту
`4 → 11 → 24П → 16 → 32 → 16 → 24П → 11 → 4`. Локация пассажиров хранится в
manifest миссии/транспорта и не изменяет sealed Gene Archive. После высадки оба
специалиста участвуют в одной канонической лечебной операции; первая скорая уже
выехала за конечным пациентом `npc_imperial_restored_citizen_003`. Backend
decision:
`docs/kdn/library/decisions/imperial-external-clinical-support-live-2026-10-15.md`.

# 2026-10-15 — Agricultural medicine → Imperial clinic bridge LIVE

Физический `medicinalConcentrate` сельскохозяйственного склада сектора 3 теперь
атомарно списывается выше резерва 100 и входит в industrial ledger как exact
receipt-bound lot; клиника всё ещё обязана забрать его реальным receiver-owned
transport. Shipment, reserve и недоступные custody lot не считаются доступным запасом.
Первая live партия 12 создана без mint, но доставка выявила честный фракционный
блокер: все четыре конечных имперских промышленных пилота медицински непригодны.
Следующий ответ проектируется через временный rescue-мандат существующему капитану
Солнечного Вектора, без нового NPC, teleport или ручного лечения.
# 2026-10-15 — M32/M35: живая очередь имперской клиники (LIVE fix72)

`ImperialResidentClinicalCare` больше не блокирует регистрацию всех следующих
пациентов одной активной операцией. Очередь ограничена 40 активными случаями по
физической ёмкости госпиталя, но запись `queued` не резервирует койку, клинициста,
пациента, припасы или транспорт. Перед отправкой операция атомарно проверяет одну
существующую скорую `imperial-clinical-transport-4002`; поэтому одновременно возможен
только один физический рейс, а следующий пациент ждёт без teleport/free spawn.

Live после fix72: `active=3`, `queued=2`, `treating=1`, занята1 из40 коек, скорая
свободна и без ложного mission binding. Новый фактический throughput-блокер — конечное
число здоровых квалифицированных медицинских команд. Backend evidence:
`../../../symbiosis-backend/docs/kdn/library/decisions/imperial-clinical-queue-throughput-live-2026-10-15.md`.

# 2026-10-15 — M32/M35: capacity-aware clinical triage (LIVE fix73)

После продвижения уже активных физических рейсов очередь госпиталя динамически
сортируется по текущему отношению HP. Только среди пациентов одинаковой тяжести
существующий квалифицированный имперский клиницист получает priority перед общими
workforce/genome blockers. Это не лечит бесплатно и не сокращает таймер: используются
та же скорая, койка, external team, физические supplies и canonical treatment.

Live Селена Вард имеет 0/100 HP и `medicine72/diagnostics64`, уже стоит в persisted
queue. Текущий курс Арена Таля заканчивается в обычном server time, после чего Селена
будет следующей среди equally critical пациентов и после лечения станет первой
собственной полной медкомандой Империи. Evidence:
`../../../symbiosis-backend/docs/kdn/library/decisions/imperial-clinical-capacity-triage-live-2026-10-15.md`.

# 2026-10-15 — M32/M35: operational workforce truth (LIVE fix74)

Кадровый прогноз различает сохранённую профессию и реально доступную мощность.
Пост закрывают только здоровые resident identities; внешние консультанты,
раненые/бессознательные/умершие и worker-only записи не считаются постоянным штатом.
После лечения тот же NPC автоматически возвращается в qualified count — навыки не
стираются. Live medicine теперь честно показывает shortage2/actionable при clinical
queue32. Следующий dependency: отдельный physical clinical-team graduate должен иметь
medicine60+diagnostics50; junior medicine30 остаётся отдельной ролью.

## 2026-10-16 — авторитетная видимость мобильных NPC

Общий Unity-слой транспорта сверяет сектор сущности с текущей online-локацией из
heartbeat, а не с потенциально устаревшим сохранённым entry node. Каталог орбитальных
узлов остаётся offline fallback. Это сохраняет scene-scoped физическое отображение и
не дублирует специальные рендереры сектора 16 и отдельных производственных маршрутов.

## 2026-10-16 — M09/M13/M17/M32: физический топливный цикл security fleet (LIVE fix90)

Guarded extraction теперь списывает конечный onboard tank exact имперского эскорта
один раз; shortage блокирует вылет до workforce/energy reservations. Вернувшийся в
сектор 3 корпус может пройти 300-секундную доковую операцию: exact fuel-vault lots,
два специалиста `energy45 + mechanics45` и шесть единиц сетевой энергии резервируются,
затем потребляются одной receipt-bound операцией. Physical/logical tank синхронны;
empty vault, remote/reserved/destroyed hull не получают топлива. Сам vault продолжает
снабжаться конечным receiver-owned транспортом из HUB, поэтому межстанционный ресурс
не телепортируется. Backend live fix90; Unity использует существующую world-проекцию
корпуса и статуса.

Связи: M13 fuel vault/energy → M32 guarded extraction → M09 route threat → M17 exact
world hull visibility. Реализация: B `imperial-security-fleet.js`,
`imperial-industrial-civilization.js`; решение:
`../../../symbiosis-backend/docs/kdn/library/decisions/physical-security-fuel-cycle-live-2026-10-16.md`.

## 2026-10-16 — M09/M13/M17/M32: физический маршрут эскорта (LIVE fix91)

Guarded extraction использует durable mission точного имперского эскорта. Корабль
видимо проходит каждый mutual route hop из сектора 3, остаётся у добытчика, затем
возвращается и проходит docking. При подтверждённой гибели добытчика уцелевшая
охрана не зависает у обломков и не освобождается удалённо: она получает обратный
маршрут. Погибший эскорт остаётся lost и проходит отдельный lifecycle расследования
и материального восстановления. World projection читает mission независимо от
terminal-статуса экспедиции.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/physical-security-route-lifecycle-live-2026-10-16.md`.

## 2026-10-16 — M13/M17/M32: физический abort-return добытчика (LIVE fix92)

При route failure добывающий корабль не исчезает из удалённого сектора и не становится
мгновенно доступным на базе. Backend сохраняет exact hull, капитана и crew занятыми,
показывает обратный маршрут, затем домашнюю стыковку. Только после неё миссия terminal
failed, а корпус доступен снова. Cargo отсутствует, уже списанное топливо не возвращается,
mining energy без выполненной добычи не расходуется.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/physical-extraction-abort-return-live-2026-10-16.md`.

## 2026-10-16 — M09/M13/M17/M32: durable hop-миссия добытчика (LIVE fix93)

Extraction ship теперь движется по канонической backend-миссии exact корпуса:
persisted mutual-edge path, current hop, фактический location и уникальные receipts
каждого прибытия. Fuel считается по всем переходам туда и обратно. Добыча открывается
только после прибытия к source, разгрузка и повторное использование корпуса — только
после физического возвращения в home sector. Unity world projection читает текущий
persisted hop и не вычисляет примерную траекторию заново.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/physical-extraction-hop-mission-live-2026-10-16.md`.

## 2026-10-16 — M09/M17/M32: боевая потеря durable miner (LIVE fix94)

Уничтожение extraction ship в world combat атомарно замораживает exact persisted hop.
Обломки сохраняют hull generation, сектор, interrupted edge, cargo evidence и combat
receipt; G2/G3 не перезаписывают G1. Спасательная капсула связана с тем же wreck/loss,
а назначенная охрана начинает физический возврат. Игрок и NPC могут увидеть следствие
события в мире, но политическое подтверждение, усиление маршрута и replacement идут
через отдельное timed investigation.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/physical-extraction-combat-loss-live-2026-10-16.md`.

## 2026-10-16 — M17/M32: commissioned G2+ виден у дока (LIVE fix95)

Физически построенный replacement extraction miner больше не скрыт до первого рейса.
После BOM, energy, treasury и finite-crew commissioning Unity world получает exact
hull generation, HP, fuel, crew и dock position сектора3. Destroyed G1 заменяется
только при полном совпадении completed incident, production/material/commissioning
receipts и более нового generation; forged evidence fail-closed. Отдельный wreck G1
не изменяется.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/physical-extraction-docked-replacement-live-2026-10-16.md`.

## 2026-10-16 — M17/M32: restored foundation G1 виден у дока (LIVE fix97)

Unity world теперь получает первоначальный extraction miner как физический G1 hull
сектора3: `visible`, `docked`, HP100, fuel40, капитан Элиан Восс и два exact crew.
Это конечный восстановленный корпус из post-Corrosion mothball ledger, не бесплатный
spawn и не новое производство. Backend требует каноническую restoration receipt,
immutable claim/receipt, exact production order и committed population assignment.
Подделка или destroyed G1 скрывают объект; G2+ по-прежнему строятся из физического BOM.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/physical-extraction-foundation-restoration-live-2026-10-16.md`.

## 2026-10-16 — M13/M17/M32: export transport G1 виден у дока 32 (LIVE fix98)

Unity world получает существующий high-tech export transport между рейсами:
sector32, docked, HP100, ship4199, persistent pilot Марен Вельт. Видимость требует
отдельный immutable restoration ledger, exact G1 hull/order, canonical receipt и
committed one-person population assignment. `freeSpawnAllowed=false`; destroyed G1
и forged evidence скрыты. Во время заказа тот же объект продолжает физический маршрут
32→источник→32 с грузом, а G2+ возможен только после материальной перестройки.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/hightech-export-foundation-restoration-live-2026-10-16.md`.

## 2026-10-16 — M13/M17/M32: restored receiver fleet (LIVE fix99)

Unity world получает 14 доказанных G1-транспортов снабжения у их комплексов в
секторах 3, 16, 20, 26, 37 и 114. Idle hull отображается у дока без фиктивного
капитана и ждёт конечный pool; active hull использует persistent NPC-пилота и
показывает реальный маршрут/груз. Ledger принимает только exact canonical receipts,
`freeSpawnAllowed=false`; destroyed и unproven vehicles не видимы. Первый live-срез:
12 docked и 2 физических рейса с экипажами, scheduler failures0.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/restored-logistics-fleet-live-2026-10-16.md`.

## 2026-10-16 — M19/M32: лечение кандидатов транспортной Академии (LIVE fix100)

При устойчивом дефиците пилотов backend создаёт запросы лечения на exact persistent
кандидатов, а не новых NPC. Лиора Венн и Кайр Ном поставлены в физическую очередь
клиники с санитарным транспортом, койкой, персоналом, запасами и временем. После
выздоровления profession не выдаётся: ресурсы Академии, энергия и полный timed session
остаются обязательны. Live сохраняет 90 жителей и 4 пилота, scheduler failures0.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/transport-candidate-clinical-bridge-live-2026-10-16.md`.

## 2026-10-16 — M13/M19/M32: приоритет физической медицинской поставки (LIVE fix101)

Когда клинике или лечению спасённой капсулы не хватает реального запаса, exact
transport demand получает класс `critical_medical_supply`. Летящие рейсы не
прерываются; обычная заявка не забирает последнего естественно освободившегося пилота.
Приоритет не заменяет корпус, энергию, охрану, маршрут, погрузку или время и исчезает
по TTL без подтверждаемого спроса. Live концентрат ×12 ждёт конечного пилота без spawn.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/critical-medical-transport-priority-live-2026-10-16.md`.

## 2026-10-16 — M13/M19/M32: медицина выше export relief (LIVE fix102)

Отдельный high-tech export bridge больше не обходит общий медицинский приоритет:
при свежем `critical_medical_supply` он не занимает последнего здорового пилота
finite pool временной экспортной арендой. Активные полёты не отзываются. Live
Арен Таль после естественного завершения рейса получил физическую миссию доставки
12 medicinal concentrate в Имперский лазарет; request resolved, blockers пусты.
Live continuation: `delivery_acknowledged`, остаток11 после физического расхода1,
инженер автоматически вошёл в timed treatment с пятью supply receipts.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/clinical-priority-over-export-relief-live-2026-10-16.md`.

## 2026-10-16 — M19/M32: восстановление обученных транспортных пилотов (LIVE fix103)

При `sustained_shortage` клиническая сортировка учитывает уже обученных раненых
пилотов раньше необученных кандидатов Академии. Штатный export pilot включается
только при живом `export_pilot_unavailable` и валидной physical hull binding.
Срочность по здоровью остаётся выше производственного приоритета; лечение не
ускоряется, расходники и время обязательны, активные рейсы не отзываются.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/operational-transport-pilot-clinical-priority-2026-10-16.md`.

## 2026-10-16 — M11/M12/M17/M30: заказы реконструкции станции 32 (LIVE fix104)

Только подписанный и полностью проверенный `station32-upstream:*` дефицит может
открыть производственный buffer во время `survival_recovery`. Внутренний резерв плюс
одна партия ограничивают target; emergency/capital priority, рецепты, профессии,
энергия, конечный транспорт, охрана и customs acknowledgement не обходятся. Пять
канонических компонентов третьего теневого добытчика перешли live из
`deferred_restoration` в `open` без ручного stock.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/station32-survival-reconstruction-orders-live-2026-10-16.md`.

## 2026-10-16 — M08/M09/M13/M19: автономное производственное ученичество (LIVE fix105)

Повторяющийся profession blocker теперь создаёт server-authoritative кадровый demand.
Существующий persistent resident летит в своей имперской тело-капсуле по mutual route,
виден в world state и не телепортируется. Заблокированный комплекс получает физические
food/water/cell lots в собственный typed warehouse; шестичасовой курс и энергия дают
ровно +1 уровень, затем тот же NPC возвращается и только после этого освобождается.
Недостающие identity, путь, припасы или энергия не заменяются spawn/mint. Live первый
processing50→55 ученик начал маршрут3→11.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/imperial-autonomous-workforce-apprenticeship-live-2026-10-16.md`.

## 2026-10-16 — M08/M13/M19: аварийный экспорт энергии Теням

Открытый мандат Синклита на пять ячеек удерживает следующего свободного finite-пилота, но
уступает имперской медицинской поставке. Доставка остаётся видимой физической цепочкой
`сектор 26 → HUB → станция 32`, с партиями `4 + 1`, энергией, охраной и временем. Временный
рейс корабля раненого капитана теперь задерживает его клиническую очередь, а не уничтожает её.

Источник решения:
`../../../symbiosis-backend/docs/kdn/library/decisions/shadow-emergency-cell-export-pilot-recovery-2026-10-16.md`.


## M36 Радио Dynasty: Legacy — 2026-11-10, LOCAL

- Сектор 14: отдельный передатчик `ImperialRadioStation14`, навигационная цель,
  препятствие и информационное действие через общий runtime.
- HUD: глобальный полноэкранный приёмник, быстрый слот, две волны и общий
  для клиента проигрыватель между секторами. Видимый приёмник блокирует
  игровые действия через `DLWGameplayModalGuard`. Фоновая музыка уступает радио.
- Backend: существующая статическая раздача `/downloads/radio/solaris.wav` и
  `/downloads/radio/turkiye.wav`. Оба файла — оригинальные тестовые циклы.
- Дальнейший объём: заявка, аренда и выкуп, плейлисты, загрузка и проверка
  треков, выход ведущего в эфир.
- [Сектор 14](../sectors/14-imperial-arena.md).

2026-11-10, M36 Unity LOCAL. Станция получила спрайт, штатную стыковку и окно оператора с карточками аренды и выкупа радиоволны. Серверное оформление договора остаётся следующим срезом.

2026-11-10, M03 Unity LOCAL. Выбор слота Google в
`Assets/Scripts/Profile/ProfileSetupUI.cs` проверяет наличие
`ProfileBootstrap` до расходования одноразового запроса. При повторном
показе экрана сохраняется активный Google-сценарий. Кнопка продолжения
ведёт к `/auth/google/complete-profile`, а форма обычного входа не
отправляет создание слота с пустыми учётными данными. Нужна проверка
выбора занятого и создания свободного слота на новой Android-сборке.

2026-11-10, голосовая связь Unity LOCAL. При ошибке
`DLWProximityVoiceRuntime.cs` пишет этап подключения и тип исключения
без токенов. Для HTTP-отказов сохраняется код ответа. Боевая конфигурация
Vivox включена, запросы доходят до голосового маршрута. Телефон в ADB
не обнаружен, поэтому причина отказа на Android и звук не подтверждены.

2026-11-10, пользователь подтвердил передачу звука в обе стороны
между Unity на ПК и Android на сборке Voice Retest. В следующем
локальном клиенте нажатие на микрофон продолжается после выдачи
Android-разрешения только в прежнем голосовом канале и после
возврата фокуса. Это изменение ещё не проверено на телефоне.

2026-11-10, голосовая связь LIVE. Сервер увеличил дальность Vivox
с 20 до 40 единиц, зону разговора без дистанционного затухания с 1
до 12. При клиентском масштабе 32 это 1280 и 384 мировых единицы.
Конфигурация канала и подписываемый URI используют одни значения.
Клиенты получают их при новом подключении к каналу. Субъективная
громкость на устройствах после выпуска ещё не проверена.

2026-11-10, Android TEST APK. Сборка `Dynasty-Legacy-Google-Voice.apk`
с правками Google-слотов и продолжением нажатия после разрешения
микрофона успешно собрана. Проверены подпись v2, `RECORD_AUDIO` и
Vivox arm64. Хеш SHA-256
`38ff16e3871fb18c4d5a84510de3de734e642bb1872f34d97898781e9b1716e4`.
Проверка Google-слотов и микрофона на новой сборке ещё нужна.

2026-11-11, M01 Unity LOCAL. После `stale-sequence` клиент сверяет
номер последнего принятого пакета со своей записью в ответе
текущего сектора. Следующий heartbeat продолжает с номера выше
серверного. Лимиты скорости и проверка соединения сохраняются.
Причину остановки капсулы после перехода нужно подтвердить в Play Mode.

2026-11-11, голосовая связь Unity LOCAL. Подключение Vivox в новом
секторе ждёт свежего снимка мира. При повторном вызове установки
используется уже созданный экземпляр. Журнал Unity подтвердил исключение
при повторной регистрации канала в Vivox после ошибки авторизации.
Сценарий повторного входа в канал требует проверки в Play Mode.

### 2026-11-11 · M12 · Переход катеров сопровождения

Backend LOCAL. `free-meridian-escort-wing.js` записывает смену сектора
катеров в строю при смене сектора каравана. Проверены сохранение позиции,
ревизия и отсутствие повторного события запуска. 20 целевых тестов.

2026-11-11, LIVE. Исправление перехода катеров выпущено через
`docker-compose.meridian-escort-crossing-20261111.yml` поверх прежнего образа.
Изменился один серверный модуль. Compose подтвердил запуск; SHA-256 модуля
`16d6fdfb84c5240387c946ea6d61c5d14dc506f12c5abb3851b7652429ec47fb`.

2026-11-11, LOCAL. Медицинский W-брокер передавал квитанцию погашения
в courier.applySettlement без planId и tungstenPaid. Воспроизведён
bound-atomic-w-settlement-required. Квитанция теперь содержит точный ID
плана и физически доставленный principalW в ожидаемых полях.
24 проверки брокера, кредита и приоритета лечения прошли.
Дополнительный тест порядка route-readiness в dynasty-world.js падает
и требует отдельной проверки. Боевой выпуск этой поправки ещё не выполнен.

2026-11-11, LIVE. Исправление полей квитанции медицинского W-брокера
выпущено через docker-compose.medical-w-receipt-20261111.yml.
Сравнение с боевым исходником подтвердило изменение только двух полей.
SHA-256 da20bf92a3475ac0cf5e4624981aa3647f7128ee434d4d617e6916e478976ab9.
Запуск контейнера подтверждён. Реальное погашение W после выпуска
пока не наблюдалось. Локально 24 целевые проверки прошли.
Падение проверки порядка readiness устранено уточнением имени
advance(, которое ранее совпадало с advanceStation32ServicesAfterSettlement.
Тик 130378: шаттл загрузил 9 энергоячеек и направился к получателю.

2026-11-11, LOCAL. Клиника распознаёт ремонтника по назначению, корпусу,
поколению и месту работы. На время эвакуации ремонт держит резервы и
возобновляется при передаче работника на месте. Отменённое возвращение
освобождает резервы и допускает новый ремонт с отдельным ID.
Прошли 63 проверки клиники и возврата, затем 4 целевые проверки ремонта,
включая отменённое возвращение живого работника. Боевой выпуск впереди.
На боевом тике 130379 караван 323608 состыковался со станцией 36,
шаттл начал разгрузку 9 энергоячеек в секторе 4.

2026-11-11, LIVE. Эвакуация ремонтников выпущена через
docker-compose.transport-clinical-20261111.yml. Кандидат собран из боевых
исходников и десяти целевых правок, с новым модулем клиники.
Четыре целевых теста прошли в изолированном контейнере боевого образа.
Compose подтвердил готовность backend. Эвакуация с приостановкой ремонта
после выпуска ещё не наблюдалась. На тике 130380 подтверждена разгрузка
9 энергоячеек в секторе 4, квитанция
deliver:clinic-meridian-aid:000180:68613d0691a9f0696323.

2026-11-11, LOCAL. Боевой тик 130380 показал караван 323608 на
станции 36 и четыре пристыкованных катера в секторе 126. Когда тик
заканчивался у другого причала, смена сектора пристыкованных катеров
не сохранялась. Исправление учитывает штатную стыковку и остановку
на маршруте. Прошёл 21 тест сопровождения и жизненного цикла.
Кандидат проверен сравнением с боевым модулем и подготовлен к выпуску.

2026-11-11, LIVE. Правка стыковки катеров выпущена через
docker-compose.meridian-escort-docking-20261111.yml. Backend готов.
Хэш модуля 025ce80e18ca661554348d9bef62dec97ac2e5ae4e07fa2aa43e61b04556097c.
На тике 130381 клиника распознала ремонтника, который ещё был занят
ремонтом. Вместо неизвестной локации осталась очередь к врачу.
Первый тик со свежей правкой стыковки ещё ожидается.

2026-11-11, LIVE. Тик 130382 подтвердил разгрузку 28 единиц
metal_ore с каравана 323608 (рейс 234) на станции 36, а также
завершение ремонта у кислородного склада. После разгрузки караван
перешёл в awaiting_crew_supplies. Исправление стыковки расширено
на штатные ожидания у причала. Прошёл 21 тест. Выпуск
docker-compose.meridian-escort-docking-waits-20261111.yml запущен,
SHA-256 3c954a28c16a50d1e296c4a73b8e20669df2b4cca86d3e628f38a534a96f3ce4.
Сходимость секторов катеров проверяется на следующем боевом тике.

2026-11-11, LOCAL. Рейс льда подключён к тикам после диспетчера
клинического снабжения. Используется существующий шаттл и его
эксклюзивное назначение. Проверка проходит погрузку, 15 переходов,
разгрузку, повторный вызов без двойной доставки и 15 переходов обратно.
Потеря шаттла передаёт подтверждённый лёд в штатный контур обломков.
9 целевых проверок прошли. Боевой выпуск ещё не выполнен.

2026-11-11, LIVE. Рейс льда 32 → 36 выпущен через
docker-compose.meridian-water-20261111.yml. Кандидат перенёс четыре
участка world-кода и одну правку реестра поверх действующих файлов.
Три проверки в боевом образе прошли. На копии боевого состояния
подтверждена погрузка 8 льда за 4 ячейки и нулевой склад назначения
до прибытия. Контейнер готов, хэш нового модуля
7d11590f4b8f7fbb71d0b4f4d329a869498b03146fd1d009f80405f7460ce68f.
Первый тик с живым рейсом ещё ожидается.

2026-11-11, LIVE, тик 130393. Шаттл с 8 льда перешёл из сектора 32
в сектор 16. Квитанция погрузки сохранилась, склад 36 ещё пуст.
У энергетика старый адрес заявки относился к дежурству на тендере.
Текущее назначение относится к ремонту корпуса у «Ауриона».

2026-11-11, LOCAL. До выезда санитарного транспорта заявка теперь
обновляет маршрут при подтверждённом назначении с дежурства на ремонт
или завершении точной работы и возврате к месту проживания.
9 проверок очереди и эвакуации прошли. Выпуск впереди.

2026-11-11, LIVE. Обновление адреса эвакуации выпущено через
docker-compose.clinical-pickup-route-20261111.yml. Сборка включает
одну правку функции обработки очереди поверх боевого исходника.
Backend подтвердил готовность, SHA-256 модуля
079ba4304918098fa1ac1ea787a3d574ee4099c0749f6d2e19a49339a28102a7.
Переназначение реальной заявки после выпуска ещё не наблюдалось.
На тике 130394 шаттл с 8 льда вошёл в сектор 114, переход 2 из 15.

2026-11-11, LIVE, тик 130396. Шаттл с 8 льда в секторе 116,
переход 4 из 15. На станциях 32 и 36 и в буфере энергоузла Теней
аммиак отсутствует. Курьер W ожидает сервис с одним repair_kit и
одним mechatronic_kit, текущий блокер ant-nest-workforce-needs-shortage.

2026-11-11, LOCAL. Перед назначением ледового рейса проверяется
наличие льда и ячеек одновременно на складе и в свободных партиях.
Перед погрузкой условия проверяются снова. Три теста прошли,
включая отказ от назначения при наличии только трёх ячеек.

2026-11-11, LIVE. Проверка запасов до назначения рейса выпущена
через docker-compose.meridian-water-preflight-20261111.yml.
Три проверки с текущим образом и боевой версией реестра прошли.
Backend готов, SHA-256 модуля
59bc294d24c0bb93a70756f0af4f873fde8e85180b298a8a7b1bae3717165e28.
После запуска сохранены погрузочная квитанция, 8 льда на борту
и позиция 4 из 15 в секторе 116. Разгрузка ещё не произошла.

2026-11-11, LOCAL. При назначении следующего рейса льда целевой
остаток станции 36 учитывает зафиксированные нужды караванов и
8 льда для подтверждённой заявки восстановления персонала Теней.
Размер партии ограничен свободными титулами, складом и вместимостью
шаттла. Подделанная заявка не увеличивает партию. 16 тестов прошли.
Правка пока не выпущена, уже погруженный рейс не меняется.

2026-11-11, LIVE. Расчёт ледового снабжения с подтверждённой
заявкой восстановления выпущен через docker-compose.meridian-water-demand-20261111.yml.
Три проверки прошли на текущем боевом образе. Контейнер готов.
Текущий груз 8 льда сохранён в секторе 118, переход 6 из 15,
тик 130398. Расчёт следующей партии подтвердится после возврата
существующего шаттла и назначения нового рейса.

2026-11-11, LIVE, тик 130408. Станция 36 приняла 8 единиц льда.
Квитанция meridian-water-relief:fm-imperial-nd-shuttle:g1:1:unload.
Шаттл начал обратный рейс. Восемь караванов ещё стоят на 36,
их следующий расчёт нужд проходит после завершённой приёмки.
Санитарный транспорт взял энергетика и возвращается в клинику.

2026-11-11, LIVE. Курс энергетика ожидает гигиену. На складе
imperial_military_infirmary_4 было 3,66 единицы, все зарезервированы
мисcией ImperialMilitaryInfirmary → ImperialGenomeBiocamera12:66601.
Кислород, вода, лекарство и ячейки доступны. Миссия биокамеры уже
дошла до стадии погрузки, действующий резерв не изменялся.

2026-11-11, LOCAL. Обычная промышленная перевозка проверяет
минимум клинического склада из действующей политики закупок при
выборе источника и перед резервированием. Излишек остаётся доступен.
33 целевых проверки прошли, включая точное воспроизведение запаса 3,66.
Боевой выпуск впереди.

2026-11-11, LIVE. Защита минимального клинического запаса выпущена
через docker-compose.clinical-stock-floor-20261111.yml. Точный
регрессионный тест прошёл в текущем боевом образе. Backend готов,
хэш модуля 73120f676fc8d41f8b475b54c2aa99452c849c8f9d27891af1b57351e5bebf78.
Биокамера уже везёт свою ранее зарезервированную партию 3,66.
Клиника везёт встречную партию 8,34 гигиены рейсом
clinical-replenishment:clinical-market:000093:hygiene_supply.
Подтверждена стадия returning_loaded, приёмка ещё ожидается.

### M32. Восстановление сорванной перевозки Теней, 2026-11-11

Боевой планировщик `eternal-shadows-mainline-demand-planner.js` с 14:44:37 UTC сохраняет терминальный статус сорванного рейса. Для повторного заказа требуется доступная физическая партия и отдельная квитанция расчёта. Версия включает эскорт «Тихого дозора». Проверку боевых записей ведём по [журналу физической торговли](../../../symbiosis-backend/docs/kdn/library/decisions/physical-trade-chain-live-trace-2026-11-11.md).

2026-11-11. Боевой `free-meridian-route-readiness.js` учитывает катера в построении для их каравана при точном совпадении корпуса и поколений. Минимум для выхода из 32 составляет два исправных катера. Назначение трёх партий каравану 323608 подтверждено по журналу манифестов.

2026-11-11. На бою расчёт снабжения и обслуживания караванов на станции 32 опирается на свободные партии журнала. Лёд под контрактами остаётся зарезервирован. При нехватке свободного запаса рейс ждёт поставки с указанием дефицита.

2026-11-11. Подтверждённый дефицит водяного льда у экипажа в доке станции 32 поднимает приоритет физической поставки до 110. Приоритет не создаёт запас и не обходит защищённый минимум Солариса или уже начатый рейс. Реализация: `imperial-hightech-export.js`. Боевой выпуск подтверждён по хешу и /health.

2026-11-11. На бою включена выдача излишков на складе 16 и очередь физического льда для станции 32. При подтверждённой нехватке для экипажа следующий свободный приёмный транспорт Центрального склада может доставить объём до одной свободной единицы сверх защищённого минимума. Выдача излишков требует серверной проверки места и фактической партии. Вход по API без сессии закрыт. Первая покупка и фактический рейс льда ещё проверяются.

2026-11-11. При подтверждённой заявке экипажа Центральный склад удерживает одну единицу льда сверх защищённого минимума при новых внутренних перевозках. Действующие брони сохраняются. Покупка излишков теперь ограничивает ожидание PostgreSQL до 1500 мс и возвращает 503 с Retry-After при конфликте. Повтор сохранённой покупки возвращает исходную квитанцию. Оба модуля выпущены.

2026-11-11. Приёмка добычи склада 16 проверяет место для первой партии глобальной очереди чтением до захвата промышленной строки. При наличии места исходная проверка, подтверждение и зачисление партии выполняются под блокировкой. Модуль выпущен, производительность проверяется по боевым тикам.

2026-11-11. Для физического бартера W с Тенями или покрытия торгового спроса выпущена связка производственного заказа Nd, приоритет 68, целевой буфер у Меридиана 40. Заявка закрывается по снятию торгового спроса. Источник, складские резервы, профессии и рейсы остаются обязательными. Проверка фактической заявки и доставки открыта.
2026-11-11 — M30, LOCAL: серверная приёмка пожертвований у производственных объектов Теней. Зависимости: присутствие, груз персонажа, входные партии и вместимость завода. Списание и приёмка атомарны. См. [Муравейник](../sectors/36-ant-nest.md).

## M37 Универсальные дроны аварийной логистики — 2026-11-12, план

Резервные грузовые дроны Империи Соларис и Союза Вечных Теней обслуживают аварийные заявки при отсутствии доступного экипажа. Сервер закрепляет за одной заявкой максимум один существующий исправный дрон и ограничивает дрон одной активной заявкой. Если свободного дрона или доступной партии нет, заявка остаётся в очереди.

Рейс использует свободную физическую партию с указанного склада, резерв места на складе получателя, заряд дрона и существующий маршрут. Этапы: вылет к источнику, погрузка, перелёт, разгрузка и возврат. Списания и поступления подтверждаются квитанциями. Межфракционная покупка и допуски маршрута проверяются штатной логистикой. Дефицит партии не разрешает создавать груз или дрон.

Для Солариса проверить расширение `imperial-industrial-logistics.js` и допуска экипажа в `imperial-industrial-transport-crew-pool.js`. Для Теней сверить `eternal-shadows-civic-emergency-last-mile.js` и существующие автономные рейсы лазарета. Минимальная проверка реализации: два тика видят одну заявку, один дрон забирает ровно одну свободную единицу, второй дрон и обычный транспорт не получают её повторно. Дополнительно проверить отсутствие экипажа, заряд, переполненный склад и восстановление рейса после перезапуска.

[Спрайты и проверка PNG](../art/dlw-craft-memory.md#универсальные-дроны-аварийной-логистики--2026-11-12). В игре маршрутизация M37 пока не активна.


2026-11-12, M37 Unity LOCAL. Сетевой снимок распознаёт тип emergency_logistics_drone. Отрисовщик использует спрайт фракции, собственные размеры корпуса и зоны выбора, грузовую подпись и координаты серверного движения. Профиль капитана для автономного дрона не создаётся. Серверная диспетчеризация и появление дронов в боевом мире пока не подключены.
2026-11-12, M01/M02, Unity LOCAL. DLWCapitalSpaceportDockingRuntime помечает парковку Лантера через DLWNavigationTarget. Дистанция прибытия выводится из радиуса стыковки (490 минус 50). Проверка воздействия: подлёт из ворот порта 17, появление действия стыковки, ручное подтверждение, выход из ангара, сохранение коллизии. См. [сектор 20](../sectors/20-lanter-spaceport.md).

## 2026-11-12 — M19 «Пропавший ребёнок» (Unity LOCAL)

Добавлена цепочка разговоров и улик 12/26/11/35/115, сопровождение через 26→12, завершение в Жилой зоне с выбором правды или лжи. Использует M19, подлёт и межсекторные переходы, окно диалога и журнал. Прогресс хранится на клиенте. [Контракт и статус](quest-journal.md).

2026-11-12 Backend LOCAL. Первый вход основного персонажа использует Трущобы 34 вместо fallback жилых Сот. Источник: imperial-residency.js, loadOwnerGameCharacter. Вход существующего персонажа использует сохранённое состояние.

2026-11-12 — M31, Backend LOCAL. Кадровый резерв флота Теней учитывает активный курс и clinicalRestUntilUnix при резервировании и закреплении экипажа. Клиническая блокировка использует действующий реестр граждан и протокол сверки кадрового резерва; прежние квитанции закрепления сохраняются. Проверки: reserve, commit, окончание отвода, замена экипажей T5/T6 и казарма. Реализация: services/eternal-shadows-fleet-personnel-adapter.js.

2026-11-12 Unity LOCAL · M19. Последовательные диалоги «Куда возвращаться» и «Семейный бизнес» в секторе 34, отдельные карточки журнала, локальный прогресс по персонажу. [Карточка Трущоб](../sectors/34-shadows-sector.md).

2026-11-12, 08:56 UTC — M31 Backend LIVE. Медотвод при подборе и закреплении экипажей Теней выпущен; SHA a038378c… подтверждён в game_backend. Проверка нового назначения в боевом мире ещё ожидается.
2026-11-12 — Backend LOCAL. imperial-industrial-transport-hull-capacity.js считает отдельные тики ожидания грузовика. Повторное открытие заявки и истечение окна доказательств начинают отсчёт заново. Пороги и физические условия строительства проверены набором из 32 тестов.
2026-11-12 — M31 Backend LOCAL. Аварийная доставка воды может взять энергию из сети при недоступном или защищённом заряде 3602. Списание по канонической квитанции сети сохраняется вместе с рейсом; рейс требует физической партии воды и расходует W. Проверено в eternal-shadows-civic-emergency-last-mile.test.js.

2026-11-12 · M19. Шпионские поручения связывают Трущобы 34, Жилую зону 12, Академии 8, тюрьму 29, ARGUS PRIME 15 и ARGUS VITA 24Л с личным инвентарём, фракционной репутацией и серверным расписанием звена «Завет». [Журнал](quest-journal.md).

2026-11-13 · M19 Unity LOCAL. Вкладка заданий в информации о секторе читает
текущие цели сюжетной цепочки, поручений шпионов и обучения из существующих
состояний и передаёт цель штатному автопилоту. Маркеры вкладки используют
`DLWObjectActionRuntime.BindQuestTab`. Проверки включают смену этапа без
переоткрытия окна, доступные и активные задания и маршрут внутри сектора.

2026-11-13 · M19 LOCAL. В Трущобах изменение позиции гильдии через редактор
учитывают серверные проверки поручений и покупки Покрова. Возврат из гильдий
и выход из ульев привязаны к позиции и повороту их объектов. Проверять вход,
выход и выдачу поручения после перемещения и повторной загрузки сектора.
2026-11-12, 09:37 UTC — M31 Backend LIVE. Резервное питание аварийного водного рейса установлено; подтверждён активный SHA 4182bf1f…. Первый рейс с фактической партией ожидается.

2026-11-12 Unity LOCAL · M19. «Готов к вылету» связывает шесть объектов Лантера с журналом. Прогресс локальный. Ваучер на заправку запланирован.
2026-11-12 — Backend LOCAL. Экспорт Солариса в Меридиан (imperial-hightech-export.js) читает покупки станции 32 и физически принятые клинические заказы за 24 часа. При двух независимых покупках и объёме от обычной партии добавляет одну партию к цели, повышает приоритет производства до 72. Увеличенная отправка доступна при нормальном гражданском резерве с целевым покрытием. Срочные и точные поставки сохраняют собственные допуски. Проверены защита резерва, граница спроса и физический экспорт, 55 тестов.

## M38 Личное судно Императора — 2026-11-12, Unity LOCAL

«Эон Солариса» представляет Темпориана Аргемира в секторе №1. Один объект
на загрузку DLW_ImperialPalace, фиксированная стоянка, орбитальная коллизия и
карточка истории по выбору корабля. Зависимости: DLWImperialPalaceRuntime,
DLWOrbitalObstacle, DLWObjectWindowUi, Resources/DynastyLegacy/dlw_emperor_aeon_v2.
Проверки влияния: границы карты, проходимость Цитадели и переходов, закрытие
карточки и возврат управления. [Паспорт сектора](../sectors/01-imperial-citadel.md).

### M38 — Имперский совет в секторе №1, 2026-11-12 (Unity LOCAL)

2026-11-13, рабочая копия. Донесение Кассиана передаёт действующие назначения кораблей из `shipAssignments` в `reports.marshal.facts.fleetAssignments`. Контрольный центр показывает корабль, флот, задачу и базу. Фильтрация закрытых назначений проверена серверным тестом. Боевая выкладка и выпуск клиента ожидаются.

2026-11-13. Донесение Селесты получает `populationGrowth.programStatuses` из реестров программ и заданий роста. На боевом тике `1794524762` сводка показала действующее задание `growth-logistics-01` и ожидающую программу Рена Каса с причиной `growth_waiting_for_active_program`. Отображение стадии, срока и причин ожидания подготовлено в Unity. Выпуск клиента ожидается.

2026-11-13. На боевом тике `1794523142` сервер подтвердил `populationGrowth.supplyReview.pilotCapacity.instructorAssignment` с заданием и плановым сроком окончания. Отображение в Контрольном центре добавлено в рабочей копии Unity. Выпуск клиента ожидается.

2026-11-13. Донесение Селесты передаёт назначения транспортных пилотов через `populationGrowth.supplyReview.pilotCapacity.assignedPilots`. На боевом тике `1794517622` подтверждены шесть назначений с судами, рейсами, текущими этапами и сроками окончания этапов. Отображение в Контрольном центре подготовлено в рабочей копии Unity. Выпуск клиента ожидается.

2026-11-13. Сервер передаёт причину остановки набора через `populationGrowth.supplyReview.pilotCapacity.academyBlockers`. Боевой тик `1794517322` подтвердил лимит 6 из 6, 0 свободных квалифицированных пилотов и 9 активных кадровых заявок. Отображение этих данных в Контрольном центре подготовлено в Unity. Выпуск клиента ожидается.

Три персональные капсулы рядом с флагманом, каждая открывает карточку своего
советника. Общие зависимости DLWImperialPalaceRuntime, DLWOrbitalObstacle,
DLWObjectWindowUi и канонический медальон Солариса. Проверять уникальность объектов,
проходимость стоянок и соответствие капсулы карточке.
[Паспорт сектора](../sectors/01-imperial-citadel.md).
2026-11-12, M38 Unity LOCAL. Карточка маршала открывает существующий Контрольный центр на вкладке «Сектора» после проверки сессии. Путь использует действующие проверки, флотский приказ и аудит. Проверить доступ с подтверждённой сессией и отказ без неё.
2026-11-12, M38 Unity LOCAL. Добавлены входы из карточек казначея в «Запасы» и канцлера в «Персонал». Проверить выбор вкладки, отказ без сессии и повторное открытие разных карточек.
2026-11-12, M38 Unity LOCAL. Флагман открывает «Сводку» по тому же пути, что карточки Совета. Проверить открытие из карточки флагмана и отказ без сессии.

## Синклит Завета — 2026-11-12

Муравейник 36 → штаб `EternalShadowsStrategicSynod01` → портфели
экономики, флота и гражданских служб → донесения и журнал приказов.
[Канон и границы полномочий](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-synclit-representation-2026-11-12.md).
2026-11-12, M38 Unity LOCAL. Раздел «Персонал» выводит результаты лечения и препятствия закупок из clinicalCare; проверить отображение сводки с данными и без них.

Записи мира (склад, производство, сеть, население, казармы и лазарет) питают
донесения. Маршрут 142 → 36 использует штатный конечный патруль. Проверка
маршрута, корпуса, экипажа и бортового резерва → назначение → физическая
миссия → квитанция возврата → закрытие приказа в журнале.

2026-11-12. Станция 32 и импортный склад → остатки медицинского груза →
диспетчер Меридиана → причина задержки в донесении гражданских служб.
Боевой тик 131315 сохранил `clinical_payload_cells_upstream_missing`.

2026-11-12. Миссия обслуживания патруля → этап, причина ожидания и список
материалов в серверном статусе приказа охраны. Боевой тик 131326 подтвердил
`awaiting_inputs` и потребность в одном комплекте каждого типа
(`repair_kit`, `mechatronic_kit`).

2026-11-12. Свободная партия станции 32 → приоритет обслуживания флота
перед конкурирующими заявками на строительство → расчёт через брокера →
физическая поставка верфи. На боевом тике 131394 подтверждено выделение
одного ремонтного комплекта в план закупки.

2026-11-12. Медицинский заказ → квитанция импортного склада → распределение
по исходным партиям → квитанция лазарета в защищённом статусе Синклита.
Боевой тик 131398 подтвердил связь по заказам № 12 и № 13.

2026-11-14. Цикл восстановления в Муравейнике связывает `eternal-shadows-infirmary-treatment.js`, `eternal-shadows-quiet-hearth.js` и реестр жителей. Боевой сервер подтвердил рейс раненого во время курса, бесплатное пополнение потребностей до 40, возврат в лазарет и работу после выписки. Резервная автоматика лазарета допускает до пяти курсов в пределах физических запасов и коек. Пять одновременных курсов проверены локально.

2026-11-14. Экспорт Солариса на станцию 32 учитывает объёмы, защищённые для закупок, при расчёте дополнительного запаса на экипажи караванов. `imperial-hightech-export.js` использует расчёт `protectedProcurementQuantities` из `free-meridian-market-dispatcher.js`. Выпуск `shadow-route-provisions-20261114` опубликован. На тике 132558 подтверждён расчёт дефицита, вылет каравана с оплаченной едой для Муравейника ещё не подтверждён.

2026-11-13. Последняя квитанция лазарета → текст донесения гражданских
служб → существующий экран Командного центра Теней. Серверный результат
подтверждён на боевом тике 131604.

2026-11-13. Склад обслуживания верфи и ремонтные задания в стадии
`awaiting_inputs` → остатки и потребность в донесении флота.
Боевой тик 131611 подтвердил 0 из 2 комплектов каждого типа.

2026-11-13. Имперское состояние транспорта и адресная заявка станции 32 →
донесение флота в мировом тике → Командный центр Теней. Тик 131652
сохранил готовность транспорта и причину `awaiting_imperial_production`.
2026-11-12, M38 Unity LOCAL. Сводка казначея выводит capitalPriorityPlanner из статуса Империи. Проверить отображение фаз и совместимость со снимком без этого поля.
2026-11-12, M38. Backend LIVE сохраняет донесения Совета в ходе тика; защищённый маршрут council-briefings отдаёт последнее донесение каждого советника. Unity LOCAL показывает их во вкладке «Совет». Проверить вход, обновление и отказ доступа после разрешения на клиентскую сборку.
2026-11-12, M38 Unity LOCAL. Автообновление донесений действует только на видимой вкладке «Совет», без параллельных запросов; проверять остановку при закрытии и очистку при смене сессии.
2026-11-12, M38. Контрольный центр читает доставки через council-briefings. Подтверждение разгрузки берётся из delivered shipment, приём — из deliveryAcknowledgedAtUnix. Backend LIVE, Unity LOCAL.
2026-11-12, M38. Backend LIVE сохраняет `chancellor.facts.staffingPriority` в донесении Селесты. Источник — `clinicalCare.practitionerHoldCount`; кадровый реестр использует ту же проверку дефицита. Боевой тик `1794484502` подтвердил запись без активного дефицита. Локальный тест подтверждает появление приоритета при дефиците и снятие после его устранения. Назначение по кадровому запросу в разработке.
2026-11-12, M38. Backend LIVE: донесение Селесты читает серверную сводку `populationGrowth`. Боевой тик `1794486542` подтвердил стадию выращивания логиста и отдельные поля `executionBlockers` и `planningBlockers`. Вкладка «Совет» в Unity LOCAL показывает стадию, профессию, дефицит, мандат и риски; сводка доступна в исходниках и при отсутствии данных клиники. Клиентская проверка отложена до сборки. Выдача поручений по прогнозу снабжения остаётся в разработке.
2026-11-12, M38. Backend LIVE: прогноз снабжения создаёт запрос Аврелии `supplyReview`, подтверждённый тиком `1794486962`. Донесение связывает действующие заявки Архива генов с результатом промышленного планировщика по циклу и материалу. Этот путь подтверждён локальным тестом; боевой тик `1794487142` показывает выращивание без действующих заявок. Вывод заявок и статусов в Unity LOCAL.
2026-11-12, M38. Backend LIVE: запрос Аврелии указывает объём пополнения и склад прогноза. Боевые снимки `1794487562` и `1794487862` подтверждают эти поля. Поиск склада с достаточным свободным запасом и пути к нему выложен, сценарий с найденным поставщиком подтверждён локальным тестом. Вывод кандидата и маршрута в Unity LOCAL. Выдача распоряжения на перевозку остаётся в разработке.
2026-11-12, M38. Боевой тик `1794488042` подтвердил поставщика энергоячеек в секторе 26 и маршрут 3 → 11 → 26. Тик `1794488342` подтвердил работу подбора транспорта с результатом `candidateVehicleId: null`. Диагностика маршрута, доступности и вместимости судна, а также число квалифицированных пилотов выложены. Сохранение диагностических полей после выкладки ещё не подтверждено. Отображение причины отказа в Unity LOCAL.
2026-11-12, M38. Боевой тик `1794488642` подтвердил диагностику: один свободный пилот, судно Центрального склада недоступно. Тик `1794489002` подтвердил список действующих рейсов. Backend LIVE содержит правило автопополнения стандартных энергоячеек с повторной проверкой дефицита, доступности судна и пилота и проверкой отсутствия действующей перевозки. Локальный тест подтвердил назначение одного рейса без дубля на следующем тике. Боевой снимок `1794489122` показывает возврат судна со сталью и дефицит 9 энергоячеек. Боевой автозапуск ещё не подтверждён.
2026-11-12, M38. Боевой тик `1794490202` подтвердил автозапуск рейса `68697` за 9 энергоячейками после приёмки предыдущего груза. Тик `1794490742` подтвердил совпадение стадии в распоряжении Аврелии и грузовом реестре. Время подтверждения приёма пока отсутствует. Отображение стадии и приёма в Unity LOCAL.
2026-11-12, M38. Backend LIVE: логистика сохраняет исходный план и фактические отметки этапов новых рейсов Совета. Подтверждённое опоздание создаёт задачу Аврелии с отклонениями по этапам при наличии полного плана и факта. Локальные тесты проверяют сумму этапов и расчёт отклонений; боевой тик подтвердил выдачу задачи по рейсу 68595 с общим опозданием 240 секунд. Для проверки поэтапного расчёта нужен новый рейс с полным планом. Отображение в Unity LOCAL.

2026-11-12, M35. Backend LIVE с 13:58:24 UTC, Unity LOCAL. Выпускник Солариса покидает
Архив генов в постоянной капсуле `imperial_workforce_capsule`, летит по
связанным секторам и занимает рабочее место после подтверждения прибытия.
Клиент применяет снимок через `DLWOnlineWorldRuntime` и
`DLWImperialEscapePodRegistry`. Проверки затрагивают видимость, скрытие при
ожидании допуска, постоянный ID капсулы и расход энергии по завершении.
Наблюдение первого перелёта на бою и проверка Play Mode впереди.
[Серверный контракт](../../../symbiosis-backend/docs/systems/imperial-population-growth.md).

2026-11-12. В штабе Муравейника доступны данные трёх руководителей по
изменившимся фактам мирового тика и диагностика планировщика. Поручение по еде
связывает «Стол Завета», аварийный шаттл и гражданский склад. Отчёт показывает
норматив, физический остаток и груз в пути. После приёмки груз учитывается только
в остатке склада. Новый подтверждённый приход и достижение норматива закрывают
поручение.

2026-11-13. Защищённый GET /dynasty/world/eternal-shadows/synod/status возвращает exportService со статусом экспортного транспорта станции 32, этапом и сроком ремонта, дефицитом мехатронных комплектов и идентификаторами назначенного и блокирующего рейсов. Эти данные читаются при запросе, а reportTick относится к сохранённым донесениям. Выпуск shadow-synclit-command-center-export-20261113 запущен на боевом backend, запрос без сессии вернул 401. Локально прошли 16 тестов Синклита. Ответ новой версии под авторизованной игровой сессией ещё не подтверждён.

2026-11-13. На боевом backend опубликован shadow-synclit-fleet-procurement-20261113. Защищённый статус Синклита возвращает fleetProcurement: до 20 последних планов закупки расходников флота, их статус, причины задержки, время обновления и идентификатор манифеста. Локально прошли 17 тестов. На сервере проверены запуск контейнера, SHA-256 модуля и ответ 401 без сессии. Поля авторизованного ответа ещё не проверены.

### 2026-11-14 — межсекторное назначение специалистов (локально)

Если смене нужны разные специалисты, кадровый планировщик проверяет, закрывает ли свободный гражданин из другого сектора недостающую роль. При устойчивой заявке гражданин летит существующей капсулой по маршруту с резервированием энергии. После прибытия сервер регистрирует отдельную квитанцию и может назначить гражданина на смену. Тест проверяет заявку, рейс и комплектование смены без записи о выпуске из академии. Боевой выпуск не подтверждён.


2026-11-13. Боевой выпуск shadow-synclit-kit-demand-20261113 добавил в защищённый статус Синклита режим производственной заявки и идентификатор обслуживания. Авторизованный ответ за тик 131691 подтвердил exact_scoped для каравана 323604 на станции 32. Закупка флота проходит по отдельному плану. Этап и срок блокирующего рейса передаются в blockingMissionStage и blockingMissionStageEndsUnix, класс приоритета в blockingMissionPriorityClass. У рейса 134 класс отсутствовал. Сквозное назначение патруля в боевом мире ещё не подтверждено.

2026-11-13 UTC, M31. Закупщик Теней проверяет список допустимых эскортов для конкретной заявки до отправки W; список формирует грузовой планировщик. Гражданские партии еды и воды могут использовать готовый эскорт Меридиана, обычные заказы верфи требуют эскорт Теней. Боевой выпуск 00:36:09 UTC, 82/82 тестов; первый платёж после выпуска ещё не подтверждён.

2026-11-13 UTC. Боевой выпуск 00:43:55: готовый после полевой зарядки пустой караван у станции 32 уступает один цикл назначения медицинскому брокеру при наличии физических входов. База и установленный SHA подтверждены; HTTP и БД исправны. Сравнение 48 тестов: 34 успешных, 14 одинаковых с боевой базой падений. Медицинская отправка после выпуска ещё не подтверждена.

2026-11-13 UTC. С 01:07:26 планировщик не переводит подходящего местного специалиста на другую площадку, пока коллега летит комплектовать смену. 87/87 тестов на точной боевой базе, установленный SHA, синтаксис и HTTP/БД проверены. Уже назначенные рейсы продолжаются по своим маршрутам. Выпуск серебра ещё не подтверждён.

2026-11-13. Боевой Командный центр показывает рабочий запас и аварийный резерв верфи, состояние платёжного курьера и доступность охраны для закупок флота. На тике 131730 для задачи Водосбор — Муравейник подтверждены ожидание двух комплектов обслуживания, отказ по экипажу и запас энергии 4 при требуемых 6. Боевой приказ ещё не зарегистрирован. Сквозной HTTP-тест подтверждает принятие приказа, охрану, возвращение и квитанцию.

2026-11-13 LOCAL, M35. Новая стадия криопрограммы Солариса ждёт
подтверждённого сектора 12 у специалистов. Межсекторная поездка использует
кадровую капсулу и существующий маршрут, списывает энергию и оставляет
квитанцию прибытия. Неизвестный сектор блокирует отправку. Старые уже
начатые стадии продолжают действующий порядок расчёта. Промышленная смена
и лечение учитываются перед отправкой; назначение на действующий рейс
запрещает перевод. Локальная проверка 3→11→26→12 подтверждает списание
энергии, единственную квитанцию при повторном запросе и допуск после
прибытия. Статус боевого выпуска не подтверждён. Backend: imperial-population-growth.js и imperial-industrial-civilization.js.

2026-11-13 LOCAL, M35. Когда восемь партий уже на месте либо следующая
стадия ждёт старта, криопрограмма публикует список требуемых специалистов.
Диспетчер квалифицированных переводов пропускает этих работников при
новых отправлениях. Уже начатые маршруты завершаются штатно. Это устраняет
наблюдавшийся конфликт, когда инженер biotechnology50 отправлялся на
сторонний перевод из сектора 12 до назначения на первую стадию.

2026-11-13 01:37:43 UTC LIVE, M35. Выпущены два модуля допуска
специалистов к биокамере и приоритета кадровых поездок. Сохранена правка
trainingEndsAtUnix параллельного выпуска. Повторный прогон на точной
боевой базе 18/18. Проверены контрольные суммы, синтаксис и HTTP/БД.
Действующий job logistics-001:g1 сохранил growing, двух работников,
энергетический резерв и срок 2026-11-15 06:41:03 UTC.

2026-11-13 LOCAL, M35. Завершённый рейс ремонтного тендера сохраняет
фактический сектор высадки в реестре его экипажа. Отмена посадки не
меняет сектор. Тест проверяет маршрут тендер → отдых → кадровая капсула
3→11→26→12 → стабилизация с отдельным расходом энергии.

2026-11-13 01:43:23 UTC LIVE, M35. Модуль ремонтного тендера
с фиксацией места высадки установлен на боевой сервер. Проверены
контрольные суммы, синтаксис, HTTP/БД и 36 тестов на точной копии
боевого модуля. Тик 131747 завершён до выпуска без ошибок, 131748
в обработке после выпуска. Ранее завершённые рейсы не изменялись.

2026-11-13 01:50 UTC LIVE. После обнаружения пропажи правила удержания
смены оно восстановлено поверх точного актуального модуля. Регрессионный
тест воспроизводит ошибочный рейс 000003 на прежней версии и подтверждает
сохранение местного работника на новой. Проверены SHA, синтаксис, HTTP и БД.
В Мнемосе имеются исторические производственные задания Nd, Pr и Dy.
Перед выпуском новая смена ждала processing55 и прибытие materials45.

2026-11-13 LOCAL. Тик 131754: оба патруля 14201/14301 требуют по
repair_kit 1 и mechatronic_kit 1, crewRequired=4, crewCount=0.
Ремкомплект ждёт расчёта, мехатроника — запаса станции 32.
Разрешён конечный эскорт Меридиана только для этих двух позиций
fleet-support с назначением на склад обслуживания патрулей.
Используются общие проверки готовности и резервирования эскорта.
Новый корпус и остальные позиции сохраняют прежние допуски.
67/67 профильных тестов на локальном коде. Боевого выпуска нет.

2026-11-13 02:00:17 UTC LIVE. Допуск готового эскорта Меридиана
для ремонтных и мехатронных комплектов склада патрулей установлен.
67/67 профильных тестов на точной боевой базе, контрольные суммы,
синтаксис, HTTP и БД подтверждены. На предвыпускном тике 131755
32 зарегистрированных эскорта Меридиана имели статус unavailable.
Фактическое назначение охраны и доставка пока не подтверждены.

2026-11-13 LOCAL. Рабочая стажировка использует запас на площадке
и доступную энергию для 1–3 ступеней за одну сессию. Ограничение
три ступени выбрано для поэтапной подготовки кадров. Время, еда,
вода, ячейки и резерв энергии умножаются на число ступеней.
Старые сессии без trainingLevels дают одну ступень. Целевой тест
проверяет 50→52 за 12 часов с 16 энергии и без начисления до срока.

2026-11-13 02:11:38 UTC LIVE. Многоступенчатая стажировка установлена.
22/22 проверок на точном боевом модуле. SHA, синтаксис, HTTP и БД
проверены. На 131764 курс 000031 сохранил статус training, старый
формат без trainingLevels и срок 07:20:02 UTC. Первый новый курс
с несколькими оплачиваемыми ступенями пока не подтверждён.

2026-11-13 LOCAL. Для срочной обеспеченной заявки мехатроники
редкоземельный сплав может подтягивать доступные независимые входы,
пока предыдущий вход ждёт кадров. Регрессия: нет смены для Nd,
имеется Pr на центральном складе, создаётся физический рейс Pr
в Мнемос. Три целевых сценария прошли. На боевом тике 131769
положительных лотов Cu/Ag/Nd/Pr/Dy ранее не наблюдалось, эффект
проверен на локальном сценарии.

2026-11-13 02:23:43 UTC LIVE. Независимые входы сплава Мнемоса
установлены поверх точной боевой версии промышленного модуля.
Четыре целевых теста, SHA, синтаксис, HTTP и БД подтверждены.
До выпуска рейс 000036 в секторе 35, экспорт мехатроники blocked.
Первая новая заявка на доставку входа сплава ещё не подтверждена.

2026-11-13 LOCAL. Если актуальная доступная по маршруту вакансия с более высоким порогом той же профессии прямо указала работника кандидатом, диспетчер не отправляет его на более низкую роль только из-за накопленного счётчика. Проверены четыре кадровых сценария, включая конфликт 55 против 40 при 2059 наблюдениях низкой заявки. Боевого выпуска пока нет.

2026-11-13. В боевом донесении Синклита раздел экономики показывает готовые комплекты Упаковочной Завета и дефицит сырья на одну партию по физическим остаткам. На тике 131860 подтверждены четыре позиции дефицита. На тике 131878 подтверждена стадия клинического рейса общего аварийного шаттла. Продовольственный груз считается в пути после подтверждённой погрузки.
2026-11-13. На боевом тике 132204 подтверждено, что экономическое донесение Синклита показывает статус учёта кислорода Муравейника. Складской остаток и расход кислорода не учитываются, поэтому запас и дефицит неизвестны.
2026-11-13. Боевой выпуск `shadow-synclit-kit-outbound-20261113` показывает в защищённом статусе Синклита исходящие рейсы по сырью станции мехатроники. На тике 132213 подтверждены вывоз одной медной шины на верфь Ауриона рейсом 70153 и назначение рейса 70158 за сплавом в Мнемос. Свободный остаток шины составлял 0. Погрузка сплава на этом тике ещё не подтверждена.
2026-11-13. На боевом сервере станция мехатроники защищает сырьё на одну партию от вывоза при активной точной заявке каравана и нехватке готовых комплектов. После исправления имени политики мировой тик 132216 успешно записан. Регрессионный тест подтвердил защиту последней шины локально. На тике 132217 рейс 70171 ещё шёл на верфь Ауриона за шиной, поэтому срабатывание защиты в боевом мире не подтверждено.
2026-11-13 LOCAL — M17/M31/M35. При нехватке аммиака пищевой завод и сборщик могут оплатить питание и воду физическими запасами на текущее окно. Квитанция не даёт зачёта аммиака в гражданском учёте или расчёте вреда здоровью. Старые квитанции и их хеши сохраняются. Читатели четырёх модулей должны выпускаться вместе. 42 профильных теста прошли.
2026-11-13. Авторизованный боевой ответ Синклита на тике 132228 подтвердил выдачу кадровых заявок станции мехатроники. Для профессии «Материалы», уровень 60, реестр показывает дефицит, ноль кандидатов и отсутствие активного учебного курса. Потребность в производственнике уровня 55 закрыта. В ответе передаётся число кандидатов.
2026-11-13 LOCAL. M17/M31. Для подтверждённой заявки ремонта каравана сектора 32 промышленный тик проверяет готовую мехатронику сразу после освобождения грузовозов. Если открытый контракт можно покрыть доступной партией, грузовоз центрального склада получает заявку до обычного снабжения. Действующие рейсы, физическая бронь, экипаж, энергия и защищённые запасы учитываются штатным диспетчером. 90 промышленных тестов прошли. На сервере правка не установлена.

2026-11-13. Защищённый статус Синклита показывает последнюю причину задержки ремонта экспортного транспорта станции 32, если судно требует обслуживания и ремонтный рейс не назначен. На боевом сервере авторизованным запросом подтверждено поле exportService.repairBlocker с причиной noqualifiedperson. Локально прошли 25 тестов Синклита.
2026-11-13 LOCAL, M35. Если готовый ремкомплект и энергия обеспечены, но местная смена тендера неполная, допускается кадровый рейс одного свободного специалиста, который комплектует смену. До прибытия ремонтный рейс не запускается, кадровое плечо резервирует энергию и не дублируется. 20 профильных тестов.

2026-11-13. На боевом тике 132265 подтверждён прогноз выпуска еды, водяного льда и аммиачного топлива в экономическом донесении Синклита. Для работающей партии с актуальным прогнозом выводится nextProductionUnix в UTC. Поступление на гражданский склад подтверждается отдельно по квитанции приёмки. Локально прошли семь тестов экономического донесения.
2026-11-13 LOCAL, M17/M31/M35. Пайки только для сборщика после энергоузла идут к нему напрямую. Полный маршрут двух получателей и требования к физической разгрузке сохраняются. 17 профильных тестов.

2026-11-13. В защищённом донесении Синклита по закупкам воды поле eligibleEscorts показывает допущенные к заявке корабли, их статус, резервирование и целостность корпуса. Боевая проверка заявки на 29 единиц льда показала патрули 14201 и 14301 с целыми корпусами, без резервирования, в статусе unavailable. Оплата ждёт доступной охраны. Локально прошли 25 тестов Синклита.

2026-11-13. На боевом сервере подтверждено поле eligibleEscorts для продовольственной заявки на 12 единиц еды. Патрули 14201 и 14301 имеют целые корпуса, свободны от резервирования и недоступны для назначения. Платёж ждёт охраняемого маршрута, грузовая накладная отсутствует. Локально прошли 25 тестов Синклита.

2026-11-13. На боевом тике 132275 подтверждено отображение этапа топливного тендера и топлива на борту в экономическом донесении Синклита. Тендер ожидал у Сердца Завета с нулевым грузом. Локально прошли семь тестов экономического донесения.

2026-11-13. На боевом тике 132279 подтверждены четыре точки профилирования гражданского цикла Союза. Тик занял 100,035 с. Пересчёт резервов и снабжения после прироста занял 1,360 с, учёт потребностей и здоровья 0,400 с, восстановление персонала и лечение 0,749 с. Интервал 5,991 с от окончания грузового этапа до отметки прироста охватывает 15 вызовов, поэтому длительность самого расчёта прироста ещё не выделена.

2026-11-13. На боевом тике 132285 гражданское донесение Синклита подтвердило общий показатель годности к работе и службе по реестру: 2 из 531 живого жителя. Показатель учитывает явный допуск, сознание и положительное здоровье. Локально прошли 25 тестов Синклита.

2026-11-13. На боевом тике 132288 экономическое донесение Синклита подтвердило остаток готовой еды на складе «Стола Завета» по остаткам выпущенных партий. Остаток завода, груз шаттла и запас гражданского склада отражаются отдельно. На проверенном тике заводской остаток и груз шаттла равнялись нулю. Локально прошли 25 тестов Синклита.

2026-11-14. Выпуск shadow-route-food-priority-20261114 поднимает приоритет еды для ожидающего припасов экипажа выше льда (111 и 110). Тик 132583 подтвердил оба значения. Действующий рейс №168 продолжал перевозку льда. Назначение рейса с едой ещё не подтверждено.

2026-11-15 · M19 LOCAL. «Первый шаг» открывается автоматически. Стыковка с ульем № 1 открывает окно награды; маршрут rada-quest сверяет присутствие в секторе 34 и выдаёт 50 SOL однократно по серверной квитанции персонажа. Диалог с Радой продолжает существующую цепочку.

2026-11-15 · M19. Репутация Трущоб подтверждается серверными этапами сдачи «Первого шага» (+1), «Куда возвращаться» (+5), «Семейного бизнеса» (+5) и «Нового дома» (+10). GET slums-reputation опубликован, Unity читает счёт в «Мир и игрок», обзоре сектора и окне работы. Повторяемые доставки пока не подключены.

2026-11-15. Склад Глухого шлюза использует permissions и транзакцию домашнего склада с отдельными ключами personalHangarStorage и personalHangarCashSolars, привязкой к DerelictHabitat_2 в секторе 34 и завершением «Нового дома». Backend LIVE, Unity LOCAL. Сборка судов пока не реализована.

2026-11-17. Backend LOCAL заменяет интерфейс склада Глухого шлюза на физический грузовой склад станции: `personalHangarCargo` принимает ресурсы только из активного трюма и возвращает их туда через revision- и transaction-guarded `home_storage`/`home_transfer`. Прежний `personalHangarStorage` не мигрируется и сохраняется скрытым, поэтому личные вещи не теряются. Два новых независимых физических места ангара имеют размеры `small`/`medium` и ремонт 200/1000 металлолома; металл списывается только из складского груза станции действием `hangar_slot_repair_deposit`. Зависимости: M12/M19, серверное присутствие у `DerelictHabitat_2`, активный корабль, `dynasty_player_cargo`, `imperial_hive_transactions`. Арендованный корабль и пять аккаунтных слотов не меняются. Backend/Unity deployment не выполнялся.

2026-11-17. Backend LOCAL, M12/M19: подготовлен изолированный сервис `services/personal-hangar-workshop.js` для личной мастерской Глухого шлюза. Три окна: перебор лома (`sort_scrap`: 8 лома → ремонтный комплект по существующей цене), крафт энергоячейки и сборка новых личных корпусов только по чертежам. Малый «Резак» `slums-personal-small-ship-01` (4 грузовых слота, 240 веса, 320 корпуса, скорость 520, без модулей) занимает готовое место 0; средний «Пресс» `slums-personal-medium-ship-01` (8, 600, 460, 580, 1 модуль) — место 1. Привязка `personalHangarBayShips[slotIndex] → instanceId` не допускает повторной сборки в уже занятом физическом месте. Обычная покупка этих IDs запрещена флагом `assemblyOnly`; всё списание/создание выполняется как одна вызывающая SQL-транзакция с ключом идемпотентности. Маршрут residency ещё должен вызвать сервис и атомарно сохранить `ui_state`, ангар и груз. Backend/Unity deployment не выполнялся.

2026-11-17. Backend LOCAL, M02/M03/M12/M19. Керем у Слепого маяка (`DerelictHabitat_3`) продаёт два уникальных серверно оценённых чертежа: малого корабля за 80 SOL и среднего за 160 SOL. Покупка требует физического присутствия у станции, свободной ячейки личной сумки и сохраняет предмет с отдельным спрайтом. Статус `hangar_parts_status` публикует каталог `blueprints.required` с ценой, размером и признаком владения; `hangar_part_purchase` использует те же transaction guards. Владение подтверждается не только предметом в сумке, но и серверной квитанцией, поэтому чертёж нельзя купить повторно после переноса или расхода. Это только локальный каталог/покупка: сборку корпуса он не запускает, deployment не выполнялся.

2026-11-15. Допуск к личному ангару сектора 34: hangar_repair проверяет присутствие у DerelictHabitat_2 и один раз сохраняет срок ремонта; hangar_status подтверждает готовность. Доступ к складу по истечении срока. Backend LIVE, Unity LOCAL.

2026-11-15 · M19. slums-logistics связывает SlumsHive02 и DerelictHabitat_3: выдача одного предмета квеста и сдача требуют свежего присутствия у соответствующей станции. Серверная транзакция подтверждает доставку, открывает логиста на первой сдаче, выдаёт SOL и записывает счётчик репутации без повторной выплаты. Backend LIVE, Unity LOCAL.

2026-11-16 Unity LOCAL. Сдача работ Сэма доступна через «Задания» в разговоре с получателем. «До конца смены» принимают Ася и Керем, «Пустые не гоняем» проходят через Раду и Сэма. Активная остановка отмечена жёлтым знаком вопроса. Доска работ оставляет принятие, прогресс, навигацию и повторное открытие окна невостребованной награды. Серверный контракт handoff сохраняется.

2026-11-16 Backend LIVE / Unity LOCAL. Работы Сэма постоянно отображаются на доске. Для каждого вида отдельный 15-минутный таймер с момента сдачи или просрочки. За один раз можно вести одну работу. Сервер сохраняет маршрут при выдаче и исключает маршрут предыдущего запуска того же вида: срочная доставка ведёт на две разные станции, возврат тары — на одну станцию и обратно к Сэму. Пул: Тёплый Шов, Медная Башня, Слепой маяк. Личный ангар исключён. Новый квестовый предмет sem-delivery-container заменяет груз в новых работах. Активные старые маршруты завершаются по прежним предметам. Модуль services/slums-logistics-work.js, проверки test/slums-logistics-work.test.js. После выкладки /health подтвердил доступность БД, статус работ без игровой сессии вернул 401.

2026-11-16. Каждый вид работ Сэма отдельно даёт +10 SOL за первую сдачу в сутки UTC на аккаунт. Сервер хранит отметку по (user_id, bonus_day, work_id), закрепляет бонус при сдаче и включает его в обычный и рекламный расчёт. Доска берёт сумму из соответствующего предложения и показывает золотую звезду слева от «İncele». В подробностях строка появляется только при доступном бонусе. Предыдущий общий бонус за текущие сутки переносится, если его вид можно определить по сохранённой сдаче. Проверка: test/slums-logistics-work.test.js.

2026-11-16. Клиент ставит название работы, завершение, обычную выплату, кнопку получения, кнопку с иконкой рекламы и полную рекламную выплату сверху вниз. Отсчёт до повтора находится в кнопке в списке и в подробностях. Сервер восстанавливает незабранную награду при потере присутствия или смене соединения после сдачи. Фоновая проверка раз в 30 секунд с двухминутной паузой от завершения использует тот же расчёт, транзакцию и блокировку аккаунта, что и ручное получение. SOL, репутация и логистика зачисляются напрямую, письмо от Сэма содержит итог и привязано к runId. Рекламная надбавка требует подтверждённого AdMob SSV. Контракт: services/slums-logistics-work.js. Тесты: test/slums-logistics-work.test.js.

2026-11-16 Backend LIVE / Unity LOCAL. Подтверждённая реклама в работах Сэма повышает базовую выплату SOL на 50% с округлением до целой монеты: 25 → 38 и 15 → 23. Дневной бонус +10 SOL добавляется после расчёта базовой суммы. Суммы в окне и в письме рассчитываются из одного серверного тарифа. Обычная и рекламная выплаты показаны крупными иконками в отдельных вертикальных блоках.

2026-11-16. В меню «Мир и игрок» остались вкладки «Мир» и «Игрок». Репутация открывается отдельным окном из раздела «Мир» и регистрируется в быстрых слотах как reputation. Внутренние разделы: «Персонажи», «Секторы», «Гильдии». Секторы показывают репутацию Трущоб, гильдии — имеющуюся репутацию Гильдии шпионов активного персонажа. Персональные значения пока не выводятся. Серверный маршрут guild-reputation читает сохранённое состояние без запуска событий шпионского контракта.

2026-11-16 Backend LIVE / Unity LOCAL. «Мутные дела» связывают репутацию Трущоб, диалог Льва, выход со станции, разлом, имперскую капсулу, квестовый инвентарь и репутацию гильдии. Серверный маршрут `services/spy-contracts.js` хранит принятие и вылет как отдельные действия; клиентская анимация завершается запросом `depart_intro`. Проверены порог 30, координаты связной, одноразовая выдача 100 SOL, повторный курьерский тариф и доступ к обучению. [Журнал заданий](quest-journal.md).

2026-11-16 Backend LOCAL / Unity LOCAL, M10. Отчёт по «Мутным делам» открывает «Агентурную работу». Успешный отчёт за рейс Льва и завершение одноразовой учебной практики дают +0,10. Изменение навыка сохраняется в транзакции задания, общий расчёт квалификации применяется также к другим источникам практики этого навыка. Начальный предел 10,00. Контракт: `services/spy-contracts.js`, `services/character-professions.js`. [Сектор 34](../sectors/34-shadows-sector.md).

2026-11-16 Backend LOCAL / Unity LOCAL, M10. Рекламная надбавка рейса Льва записывается по отдельной квитанции после Google AdMob SSV. Повтор подтверждения не начисляет новый бонус. На квалификационном пределе начисляются SOL и репутация. Контракт: `services/spy-contracts.js`, `services/slums-logistics-work.js`, `DLWSpyContracts.cs`.

2026-11-16 Backend LOCAL / Unity LOCAL, M10. Рейсы Льва ограничены 15 минутами до отчёта. Сервер фиксирует просрочку до обработки сдачи, удаляет футляр текущего рейса и применяет −2 репутации с нижней границей 0. Завершение вводного квеста сохраняется отдельно от текущей репутации. `services/spy-contracts.js`, `DLWSpyContracts.cs`.

2026-11-16 Backend LOCAL / Unity LOCAL, M10. Новый клиент открывает обязательный выбор награды «Мутных дел» после отчёта. Сервер хранит ожидание выдачи отдельно от завершения квеста. SSV подтверждает повышенную награду, ручное получение зачисляет одну выплату. `services/spy-contracts.js`, `DLWMissingChildQuest.cs`.

2026-11-16 Backend LIVE / Unity LOCAL, M10. Опубликована серверная часть ручной выдачи награды «Мутных дел» для совместимых клиентов. Проверены хеш, здоровье сервера и ответ 401 без авторизации. [Сектор 34](../sectors/34-shadows-sector.md).

2026-11-16 Backend LIVE / Unity LOCAL, M10. Пропуск «Тихого рейса» выдаётся для обеих веток и действует во время активной доставки. Срок до отчёта 5 минут. Просрочка отзывает допуск, аннулирует работу и применяет штраф −2 репутации до нижней границы 0. Контракт: `services/spy-contracts.js`, `DLWImperialTransitAccessRuntime.cs`. [Сектор 12](../sectors/12-residential-zone.md).

2026-11-16 Unity LOCAL, M10. Повторный рейс Льва использует имперскую капсулу, выбор «Мерки» и диалог Ирины. Подтверждение забора и передача футляра используют существующие серверные действия; сдача возвращается к Льву через «Задания». Клиент показывает получение сюжетной награды только при `introRewardPending`.

2026-11-16 Backend LIVE / Unity LOCAL, M10. «Тихий рейс» сохраняет серверный срок готовности через 15 минут после успешной сдачи. Обе ветки блокируются одним сроком, строка остаётся в списке с отсчётом. Контракт: `services/spy-contracts.js`, `DLWSpyContracts.cs`. [Сектор 34](../sectors/34-shadows-sector.md).

2026-11-16 Backend LOCAL / Unity LOCAL, M10. «Старая вывеска» связывает доску рынка Слепого маяка, квестовые диалоги Керема, Иллара и Миры, журнал, карту сектора и профессию `trade`. Серверная сдача начисляет 50 SOL и +5 репутации Трущоб один раз; торговые заявки отображают согласованные условия будущих сделок. Контракт: `services/slums-old-sign.js`, `services/imperial-residency.js`, `DLWMissingChildQuest.cs`. [Сектор 34](../sectors/34-shadows-sector.md).

2026-11-16 Backend LOCAL / Unity LOCAL, M12. Рынок Керема хранит общий запас металлолома и проводит сделки по 25 единиц. Единый учёт практики торговли суммирует выручку от продаж ресурсов за SOL по персонажу: +0,01 за каждые 100 SOL, начальный предел 25. Подключены Слепой маяк, Центральный рынок, торговые корабли, продажа из станционного склада и торговля у «Вольного Меридиана». Покупка и бартер не дают практику. Контракт: `services/trading-sale-reward.js`, `services/dynasty-world.js`, `DLWMissingChildQuest.cs`. [Сектор 34](../sectors/34-shadows-sector.md).

2026-11-16 Backend LIVE / Unity LOCAL, M12 / M19. Проверена публикация маршрута рынка Керема и доступность БД. Запчасти личного ангара покупаются у Керема за SOL, выдаются в личный инвентарь и устанавливаются у шлюза. Три установленные детали дополняют условия по металлолому и репутации, сервер сохраняет старые ремонты. Контракт — `services/imperial-residency.js`, действия `hangar_parts_status`, `hangar_part_purchase`, `hangar_part_install`. [Сектор 34](../sectors/34-shadows-sector.md).

2026-11-17 Backend LOCAL / Unity LOCAL, M19. Одно подтверждённое AdMob SSV вознаграждение до начала восстановления даёт на выбор порог репутации 90 либо до 100 единиц металлолома (общий предел 300). Списание репутации отсутствует. Контракт — `hangar_repair_ad_prepare` / `hangar_repair_ad_claim` в `services/imperial-residency.js`, существующий callback Asya Repair в `services/dynasty-world.js`, карточки требований и автопилот до Слепого маяка в `DLWMissingChildQuest.cs`.

2026-11-16 Backend LIVE / Unity LOCAL, M19. «Запас хода» связывает завершение «Нового дома» и 20 репутации Трущоб с испытанием сборщика Аси, грузом 2×2, журналом и навигацией. Сервер сохраняет этап и случайную южную точку контейнера через ангар, ограничивает полёт сектором 34 и начисляет износ по пройденному расстоянию. Контракт описан в `services/dynasty-world.js`, клиент реализован в `DLWMissingChildQuest.cs`. [Сектор 34](../sectors/34-shadows-sector.md).

2026-11-16 Backend LIVE / Unity LOCAL, M04 / M06. Дом Трущоб содержит ремонтный запас 100 единиц, 50 единиц из «Нового дома» хватает на 4 часа. Прочность восстанавливается при наличии запаса (+20 п.п./ч) и снижается после его исчерпания (−10 п.п./ч). Услуги блокируются сервером при прочности ниже 50% для гигиены и при 20% и ниже для отдыха. Пополнение списывает металл из активного трюма в транзакции `home_maintenance_refill`. [Сектор 34](../sectors/34-shadows-sector.md).

2026-11-16 Backend LIVE / Unity LOCAL, M04 / M06. Вместимость запасов дома растёт до 120/140 единиц за 50/100 металлолома с активного корабля. Материалы копятся отдельно от ремонтного запаса через `home_maintenance_deposit_upgrade`. Установка занимает 10/20 минут, а новый лимит применяется после сохранённого срока. Альтернативное пополнение стоит 1 SOL за единицу. Сервер проверяет порядок улучшений, цену, остатки и повтор запроса. [Сектор 34](../sectors/34-shadows-sector.md).

2026-11-16 Backend LOCAL / Unity LOCAL, M10. Сдача «Старой вывески» открывает выбор стандартной или рекламной выплаты. Google AdMob SSV подтверждает право на 75 SOL и +7 репутации; обычная выплата составляет 50 SOL и +5. Получение обоих вариантов использует одну серверную квитанцию. Контракт: `services/slums-old-sign.js`, `services/slums-logistics-work.js`, `DLWMissingChildQuest.cs`.

2026-11-16 Backend LIVE / Unity LOCAL, M10. Маршрут `slums-old-sign` и рекламный обработчик опубликованы поверх проверенных боевых модулей. После перезапуска проверено чтение состояния доступного предложения; проход и фактический показ рекламы на телефоне ещё не проверены.

2026-11-16 Backend LIVE / Unity LOCAL. Репутация секторов отображается карточками в две колонки. «Посмотреть» открывает данные Трущоб и условие восстановления Глухого шлюза. Серверный hangar_repair требует 100 текущих очков репутации Трущоб при запуске, использует тот же расчёт, что и /slums-reputation, и сохраняет уже начатый ремонт и открытый ангар. Прописка на карточке входа подтверждается серверной отметкой о полученном жилье в Трущобах (newHomePartsStage >= 9). Проверка порога, просроченного штрафа и уже начатого ремонта: test/imperial-residency.test.js.

2026-11-16 Backend LIVE / Unity LOCAL. Глухой шлюз принимает 300 единиц металлолома из активного трюма партиями. Сдача доступна при любой репутации. Ремонт начинается по отдельной кнопке после накопления 300 металлолома и 100 репутации Трущоб. Начатый ранее ремонт сохраняется. Маршрут: `new-home`, действие `hangar_repair_deposit`.

2026-11-17 Unity LOCAL, M19. У восстановленного Глухого шлюза штатная иконка входа и стыковка сразу в меню станции. Когда таймер заканчивается при открытом экране ремонта, клиент автоматически запускает стыковку. Готовность подтверждает `new-home` (`hangar_status` / `hangar_parts_status`); вход через `DLWStationEntryRuntime`, меню и проверка готовности в `DLWMissingChildQuest.cs`.

2026-11-16 Backend LOCAL / Unity LOCAL. Плата за восстановление сборщика Аси до 100% пропорциональна недостающей прочности, с округлением вверх от тарифов 35 SOL и 25 металлолома. Более высокая цена требует повторного подтверждения. Ремонт за рекламу использует одноразовый билет персонажа с подтверждением AdMob SSV. Контракт: `dynasty-world.js`, `slums-logistics-work.js`, `DLWMissingChildQuest.cs`.

2026-11-16 Backend LIVE. Луч сборщика Аси зачисляет не больше оставшегося места в лимите 50 металлолома. При 49/50 подбор трёх единиц зачисляет одну. Старые остатки выше лимита сохраняются, новый подбор при этом блокируется. Контракт: `dynasty-world.js`, `collect_asya_scrap`.

2026-11-16 Backend LOCAL / Unity LOCAL, M10 / M19. Пока активен сборщик Аси, персонаж не может принять новую почтовую работу, «Старую вывеску», «Новый дом», испытание Аси, задания и работы Гильдии шпионов и имперский рабочий контракт. Клиент также блокирует открытие нового задания Рады по кнопке принятия. Продолжение и сдача уже принятых заданий доступны. Код отказа: `asya-collector-quest-locked`. Сервер проверяет активный слот ангара внутри операции принятия.

2026-11-16 Backend LIVE / Unity LOCAL. Новый ремонт Глухого шлюза занимает 5 минут с момента запуска. Ранее сохранённый срок завершения сохраняется.

2026-11-16 Unity LOCAL, M10 / M19. После подтверждённой передачи или получения груза в «Тихом рейсе» «Мерка» отлетает за край сектора 12, после чего штатный автопилот ведёт к ARGUS PRIME. В секторе 12 право посещения станций определяется ответом `GET /imperial/residency`. До резидентства доступны контакт с «Меркой», осмотр объектов и выход к ARGUS PRIME. Клиент: `DLWSpyContracts.cs`, `DLWStationEntryRuntime.cs`, `DLWOrbitalTransitRuntime.cs`.

2026-11-17 Backend LOCAL. Собранные в личной мастерской корпуса выбираются только у восстановленного Глухого шлюза: `select_personal` проверяет присутствие активного персонажа, связь, расстояние, свободную капсулу и точное соответствие судна физическому месту ангара. `leave_personal` возвращает только это же личное судно в его место, сохраняя трюм на корпусе и переключая персонажа на капсулу. Сторонние корабли и штатные операции выбора/выхода не получают парковку в личном ангаре. Контракт: `services/dynasty-world.js`, правила допуска: `services/piloting-rules.json`.

2026-11-17. Backend LOCAL / Unity LOCAL, M12/M19. Сборка по чертежам на Глухом шлюзе требует готового сборочного цеха. `hangar_workshop` публикует `assemblyConstruction`; `deposit_assembly_scrap` принимает со склада до 200 единиц лома, `build_assembly` запускает 10 минут строительства. Серверная проверка цеха предшествует списанию компонентов корпуса. Клиент показывает вкладку строительства и обновляет состояние по окончании таймера.

2026-11-17. Backend LOCAL / Unity LOCAL, M12/M19. У переработки отдельное состояние `salvageConstruction` в `hangar_workshop`. `deposit_salvage_scrap` принимает 300 лома несколькими партиями, `build_salvage` активирует переработку. `sort_scrap` проверяет активацию до расходования сырья.

2026-11-17. Backend LOCAL / Unity LOCAL. Миран Сар в SlumsHive03 открывает processing и mechanics через `slums-processing-apprentice` и `slums-mechanics-apprentice` в profession-work-orders. Начало проверяет присутствие и материалы в трюме, а сдача атомарно открывает профессию и начисляет опыт. Клиент использует раздел «Разборочная» Медной Башни. Тесты: `test/profession-work-orders.test.js`.

2026-11-17. Backend LIVE / Unity LOCAL. Две практики Мирана опубликованы отдельной поставкой, серверный маршрут проверен после запуска. В Unity окно наставника проходит компиляцию.

2026-11-17. Backend LIVE / Unity LOCAL, M12/M19. Маршрут blind-beacon/trade возвращает запас и котировку игроку на капсуле у станции с requiresActiveShip=true. Торговые операции по-прежнему проверяют активный корабль. Локальный UI загружает свежую котировку при открытии и выводит причину недоступности сделки. Тесты blind-beacon-trade.test.js 6/6.

2026-11-17. Backend LOCAL / Unity LOCAL, M12/M19. Керем продаёт три устройства для цеха переработки через `hangar_part_purchase`. Сервер выдаёт отдельный `salvageEquipment`, записывает квитанцию и выдаёт устройство в сумку за одну транзакцию. Установка оборудования в цех относится к следующей операции.

2026-11-17. Backend LOCAL / Unity LOCAL, M12/M19. Новые устройства цеха Керем отгружает в активный трюм. Сепаратор, манипулятор и стенд имеют лимит стопки 1 и размер 1×1. Покупка проверяет ревизию груза и свободную клетку, расход SOL и зачисление груза сохраняются одной операцией. `hangar_workshop` устанавливает устройство из трюма, ранее приобретённые устройства можно установить из сумки. В Медной Башне обе практики Мирана открываются из «Работа и профессии → Профессии» и сохраняют серверные условия и награды.

2026-11-17. Backend LOCAL / Unity LOCAL, M12/M19. Миран Сар выдаёт практику по «Переработке сырья» или «Механике» за 1000 SOL либо бесплатно при 50 репутации Трущоб. Для каждой профессии отдельно хранятся принятие задания, сдача практики и состояние навыка. Получение награды открывает профессию, вариант с проверенной рекламой добавляет +5 к мастерству. Контракт находится в `services/profession-work-orders.js`, приём подтверждения AdMob использует маршрут `services/slums-logistics-work.js`.

2026-11-17. Backend LOCAL / Unity LOCAL, M12/M19. Обычный груз `repair_kit` выпускается переработкой в трюм. Сделки с Керемом по одной единице меняют общий запас рынка, баланс SOL и трюм через `services/blind-beacon-trade.js`. При пустом запасе принятая практика механика даёт доступ к покупке одной единицы непосредственно у Мирана, если активный трюм ещё не содержит комплекта. Условие проверяет сервер при самой сделке.

2026-11-17. Backend LIVE / Unity LOCAL, M12/M19. Выкладка `kerem-equipment-20261117` открывает покупку оборудования Керема. Выкладка `kerem-salvage-20261117` добавляет проверку трёх установленных устройств и профессии при переработке, а также грузовой склад с `cargoStorage:true`. Сборка и запуск личных кораблей остаются в локальной реализации. Обе выкладки проверили health и маршрут станции.

2026-11-17 Backend LOCAL / Unity LOCAL, M12/M19. Цех Глухого шлюза принимает металлолом прямо из активного трюма через hangar_workshop / deposit_salvage_scrap_from_cargo. Сначала расходуется складской лом, затем недостача из трюма до порога 300. services/personal-hangar-workshop.js проверяет ревизию трюма и квитанцию, services/imperial-residency.js сохраняет оба остатка в одной транзакции. В DLWMissingChildQuest.cs отображаются оба остатка. На боевом сервере ожидает разрешения на выпуск.

2026-11-17 Backend LIVE, M12/M19. Взнос лома в цех из активного трюма выпущен на DLSymbiosis. Проверены установленные версии двух сервисов, синтаксис server.js и публичный /health (приложение и БД OK). Игровой взнос персонажа после выпуска ещё не проверен.

2026-11-17 Backend LIVE / Unity LOCAL, M12/M19. Три модуля цеха Глухого шлюза можно устанавливать до внесения 300 лома. Взносы и запуск сохраняют установленные модули. Переработка требует запуска цеха и полного комплекта. Проверены ранняя установка, взнос и сохранение модуля при запуске, хеш боевого сервиса и /health.

2026-11-17 Backend LIVE / Unity LOCAL, M19. В «Последнем свете» звёздные кости, шоу и музыка добавляют 10, 20 и 30 общения при завершении, сверх существующего эффекта досуга. Начисление атомарное с завершением, предел 100, повторы не дают прибавку. Проверка PostgreSQL на временных таблицах и боевой /health прошли. Unity показывает иконки, описания и бонусы, воспроизводит звук обоих пайков, открывает потребности по аватару активного персонажа и повторяет чтение результата отдыха/гигиены при сбое.

2026-11-18 Unity LOCAL, M10/M19. При отчёте Льву по обоим вариантам «Тихого рейса» открывается общий экран награды: название работы, завершение, три иконки обычной выплаты, подтверждение уже зачисленной награды и отдельный блок полной выплаты после рекламы со штатной видеоиконкой. Используется существующий серверный report и SSV spy-run; базовые 40 SOL (+10 за первую работу дня), +1 репутации и +0.10 агентурной работы начисляются прежним серверным контрактом, рекламная надбавка +20 SOL/+2/+0.05 защищена квитанцией. Сервер не менялся; APK не выпускался. Клиент: DLWSpyContracts.cs.


2026-11-18 Unity LOCAL, M19. MonetizationService заранее поддерживает кэш всех текущих verified-рекламных наград DLW (SemWork: почта/шпионы/квесты/профессии, Tavern, AsyaRepair: ремонты). Старт при входе в DLW-сцену, возврате фокуса и фоновая проверка, общий предел предзагрузки раз в 60 секунд. Провайдер сохраняет свой кэш, защиту in-flight, TTL и повтор после показа. Предзагрузка не создаёт SSV-билеты и не начисляет награду. Backend без изменений; требуется обновлённый клиент. Рекламная доступность зависит от сети и AdMob.


2026-11-18 Unity LOCAL, M10/M19. Отчёт «Тихого рейса» из кнопки подробностей ожидает завершения status-запроса вместо потери на busy-guard. Успешный report закрывает подробности и явно активирует экран награды, включая ранее скрытое окно после передачи груза. Серверные выплаты без изменений.


2026-11-18 Backend LIVE, M19. Исправлена зависшая profession-work-order занятость сборщика Аси: обработчик ангара под блокировкой сверяет реальные running-заказы и снимает только устаревшие поля при успешной операции. Боевой ремонт приведён к пропорциональной цене клиента, добавлены prepare/SSV/claim рекламы; подбор и платный ремонт используют текущую locked ревизию.120/120+5 isolated PASS, backup/hash/server syntax/health OK. Реальная сдача/ремонт после выпуска ещё не наблюдались. Решение: symbiosis-backend/docs/kdn/library/decisions/asya-collector-stale-work-lock-2026-11-18.md.


2026-11-18 Backend LIVE / Unity LOCAL, M07/M12. Добавлены согласованные знакомства и отдельная дружба по парам персонажей, закрытый до знакомства профиль и раздел «Контакты» в «Мир и игрок». Неизвестные мужчина/женщина; известные: Имя (Ник профиля). Кружки controlled/auto/offline: зелёный/оранжевый/красный. P2P-бартер доступен во всех секторах при совместной свежей presence и дистанции1800.128/128+pg_temp SQL/compile/window guards PASS, финальный боевой SHA256 cd79e7e229d67781fb6aa282e515b65a598d8a494375ac54477b1e71dc3e9657. Экранная проверка двух клиентов и APK не выполнялись. Спецификация: Docs/ui/player-contacts-2026-11-18.md; KDN: player-acquaintances-and-barter-2026-11-18.md.



2026-11-18 LOCAL, M07/M12 — новое окно бартера и контактный тестовый пилот.
Окно `DLWBarterWindowView` использует общий object-window frame: ожидание приглашения,
свои предметы, своё предложение и предложение партнёра. Две кнопки-иконки переключают
личный инвентарь и трюм; у капсулы доступен только инвентарь. Возможности каждого
участника независимы. Поддержаны drag/drop и нажатие, SOL и до8 грузовых слотов.
Личные предметы передаются целыми экземплярами/стеками; экипированные и quest-предметы
не предлагаются. Сервер проверяет принадлежность, свободные места после встречного
обмена и неизменность активных персонажей; предметы/груз/SOL записываются одной транзакцией.
Смена сцены, сектора, персонажа или сессии отбрасывает старые ответы клиента.

Тестовый пилот `dlw-slums-contact-test` / `dlw-slums-contact-test-pilot` — капсула
в центре Трущоб34 `(0,0)`, отдельная закрытая служебная учётная запись без входа.
На дистанции650 предлагает настоящее знакомство, затем отдельную дружбу. После
дружбы принимает реальное приглашение к бартеру, но не подтверждает финальную
передачу вещей. Не выдаёт ресурсы и не сбрасывает имущество при рестарте.
Исходники backend: `services/player-barter-inventory.js`, `services/slums-contact-test-bot.js`,
`services/dynasty-world.js`. RU/EN/TR/DE для окна. C# compile и оба UI guard PASS;
139/139 backend tests PASS. Визуальная проверка и APK не выполнялись.
Релизный статус уточняется отдельной записью после проверки боевого файла.


2026-11-18 Backend LIVE / Unity LOCAL: предыдущий LOCAL barter/bot-кандидат выпущен.
Surgical artifact из точного CD79; SHA256 `1e2cbb801efc9b28ec78a291b6d1007bbe466be6fe0dee34dd6ef11e99289f53`.
Builder: `symbiosis-backend/tmp/barter-window-20261118/build-candidate.cjs`;
backup `dynasty-world.js.backup-barter-20261118-032854` в существующем release bind.
Изолированный exact-bundle PostgreSQL pg_temp smoke PASS: создание/идемпотентность,
34/0,0, callbacks знакомства/дружбы/принятия бартера, exact personal swap/savepoint rollback.
Только временные synthetic таблицы/последовательности; nested BEGIN/COMMIT/ROLLBACK
сервиса подавлены, outer transaction откачен. Боевой бот создан штатным startup после
релиза: active `dlw-slums-contact-test-pilot`, сектор34, x0/y0, fresh=true,
control=auto, без корабля. Public /health app+database OK, running/restarts0,
ошибок новых bot/barter handlers в логах нет. Эти данные не заменяют экранную QA;
Unity UI требует актуального клиента, APK в этой задаче не собирался.


2026-11-18 Backend LIVE / Unity LOCAL, M20/M28. Меню профиля открывает актуальное
окно без старого tutorial; убраны slot/Yuva, ранг и смена аккаунтного dynastyName.
Ник редактируется иконкой, возраст и значок пола под ним. Карточки маскируют
прямоугольный GlassSurface. Hanedan берётся только из /dynasties/me: активное
членство в зарегистрированной игровой династии; account.DynastyName не выводится.
Общий middleware уже поддерживал Bearer; дополнительная поддержка прямо в
dynasties.js — совместимость, не доказанная прежняя причина 401. Фикс модуля
постоянно выпущен с RO bind, SHA aa6d2a5217d314e03986a06ef4de555b6609deebfa2174cad4951771cb216c51.
При compose recreate обнаружена старая незакреплённая personal-hangar-workshop.js:
сервис кратко перезапускался, затем восстановлен из release и закреплён отдельным
RO bind (SHA67bad6de31f4d787a6022c6913eb47b09217d45dc7f48bb4695481cf8d003325).
Итог running/restarts0, health app+DB OK. World/barter mount сохранён.

2026-11-18 IN PROGRESS, M20/M28: фотоальбом профиля,3 бесплатных места; первое
дополнительное постоянное место10 OzAmetist из существующего кошелька аккаунта.
Стоимость следующих мест пока не определена. Пользовательские фото квадратные,
предпросмотр/выбор обрезки, JPEG<=1MiB и1280x1280, отдельный avatar<=256x256/128KiB.
Оригиналы не отправлять/не хранить; приватный альбом с проверкой владельца,
не публичный /downloads. API/клиент и проверки ещё выполняются, выпуск не заявлен.


2026-11-18 Backend LIVE / Unity IN PROGRESS, M20/M28. Фотоальбом:3 бесплатных места, первое дополнительное10 OzAmetist, квадратный crop1280/1MiB+avatar256/128KiB, owner-only BYTEA, атомарные replay-safe покупки. 8/8+pg_temp PASS; serverSHA0c9bd946be1209ecff43e093da6abc61a6e7832ed55af5336ccb4405d4320bbc, health app/DB OK. См. Docs/ui/profile-photo-album-2026-11-18.md. Клиент/Android QA ещё выполняются.


2026-11-18 Backend LIVE / Unity LOCAL, M07/M12/M20/M28 — итог текущей итерации.
Тестовый пилот теперь имеет civilian-cargo-transit-01,8 грузовых мест/600 веса,
положение34/(0,0), control auto,100 SOL. По явному запросу пользователя сброшена
только пара19296/MB-5CA195B0↔20470/dlw-slums-contact-test-pilot:1 acquaintance
и6 request-записей; completed barter history не удалена, имущество игрока не менялось.
100 SOL выданы боту один раз с маркером slumsTestBarterFunding20261118,
рестарт не пополняет баланс и не сбрасывает cargo/inventory.

Цикл: на чётном числе completed этой точной пары бот предлагает100 SOL за
предметы/груз игрока без доплаты; следующий обмен возвращает точные полученные
resource amounts и personal instance IDs за ровно100 SOL без лишних вещей.
Counteroffer выставляется до confirm; бот подтверждает только после игрока.
История и обычная atomic settlement сохраняют реальные вещи, валюту и ship-cargo mirror.
Трюм в UI доступен лишь при наличии корабля у обоих участников.

Исправлены реальные PostgreSQL type-inference дефекты: accept status$2::text,
финальный SOL CASE$3/$4::bigint. На isolated pg_temp actual-handler проверены
две полные сделки: SOL0/100→100/0→0/100, personal stack3+stone5 вернулись без
дублей, обе hangar cargo mirror согласованы; outer ROLLBACK, production-player
данных в проверке не меняли. Бот/контакты15 unit PASS. Полный выпуск
SHA256 cd8bf8b5391b0e62ffa71306220db63a975a4b2b1861f3326cb8197bed80fd13,
backup dynasty-world.js.backup-test-pilot-roundtrip-20261118-044153.
Публичный health app+DB OK, running/restarts0, после релиза новых barter ошибок нет.

Unity: компактные приглашения знакомства/бартера; users вместо message;
встречная анимация двух ящиков только при ожидании; открытый barter использует
крупные item rows, читабельные заголовки/количество и аккуратный SOL footer.
Крестик player-context вынесен слева, NPC-profile controls приведены к общему
стилю с profile/ship icons и approved portrait frame. CS0136 в новой раскладке
исправлен playerActionWidth; финальный общий Roslyn compile exit0.
Фотоальбом и оба modal/object guards проверены отдельно; Editor+UNITY_ANDROID
C# и Java compile PASS. APK и экранная/device QA не выполнялись.


2026-11-18 Backend LIVE / Unity LOCAL, M07/M20/M28 — приглашения и SOL sync.
Meet/friend: крупная основная фраза, подробное согласие только в отдельном
info-диалоге слева; увеличенный X снаружи справа отклоняет только текущий запрос.
«Отклонить на сутки» отправляет accept:false/blockFor24h:true. Серверная таблица
dynasty_player_acquaintance_blocks хранит направленный блок точной пары
user+character отдельно для meet/friend до NOW()+24h. Accept/X не создают блок,
friend decline не удаляет acquaintance и не блокирует trade. Повтор даёт409
introduction-blocked; bot учитывает блок и не спамит. Actual pg_temp handlers
проверили направление/kind/TTL/expiry/accept/X/сохранение acquaintance.
Surgical live world SHA57cab047c843a0aaa4dcf36bdf7418af5377ee9a13325c302fe7546742e22576,
backup dynasty-world.js.backup-contact-block24h-20261118-050857. Health app+DB OK,
running/restarts0. Предыдущие фотоальбом и100SOL testbot roundtrip сохранены.

Floating +509 SOL был неверной клиентской интерпретацией синхронизации текущего
баланса: реальные wallet19296=509@rev76, bot100, новых completed barter не было.
DLWImperialCurrencyService теперь игнорирует revision<=0 и повтор/старую версию,
привязывает кошелёк к сессии профиля, а не activeCharacterId; начальная загрузка
не считается reward. В изолированном исполнении actual C# service проверены
509 initial/equal/stale/empty snapshots, реальный +100/-100 ровно один раз,
смена персонажа/сессии и logout. Балансы на сервере не менялись этим исправлением.
Крестик player-context по последнему решению перенесён с левой стороны на правую,
внешняя touch-зона увеличена до76–96UI units с SafeArea clamp.
174/174 backend tests, общий Roslyn C# compile exit0, object/modal guards PASS.
APK и экранная QA не выполнялись.

2026-11-18 Unity LOCAL, M06/M10/M19: dev-пакет, Editor и development build используют demo ad units Google до выбора placement. Production release package сохраняет реальные блоки; SSV не обходится. [Контракт и статус](admob-test-builds-2026-11-18.md).

2026-11-18 Backend LIVE / Unity LOCAL, M06/M19. Восстановлена постоянная установка
crew-tavern-services: присутствие в «Последнем свете»34 проверяется отдельно от
таверны12; обычный паёк10с, общение10/20/30 и рекламные билеты восстановлены.
Шпионский рапорт возвращает receipt/данные окна уже выплаченной награды и отдельного
однократного рекламного бонуса. Клиент явно открывает окно после рапорта,
воспроизводит сигналы принятия и завершения только на подтверждённой смене фазы.
Диалог Лиса Теней RU/EN/TR/DE переписан про космические рейсы, маяки и обломки.
Оба сервиса закреплены в release tavern-spy-recovery-20261118, app+DB health OK;
actual-handler pg_temp и целевые проверки прошли. APK не обновлялась.
Подробности: ../../../symbiosis-backend/docs/kdn/library/decisions/tavern-and-spy-reward-recovery-2026-11-18.md.

2026-11-18 Backend LIVE / Unity LOCAL, M05/M06/M19/M22. Исправлен реальный meal-lock:
занятый общий склад пайков возвращает ration-stock-busy за1с до пользовательских
блокировок; запрос еды больше не блокирует чтение потребностей. Канонический crew
hash18be099d, persistent release tavern-meal-lock-20261118. Клиент повторяет запрос
с тем же transactionId с возможностью отменить ожидание, запускает существующие
окно/звук только после подтверждения; потребности сохраняют успешный снимок при
ошибке и локализованы. В состоянии жилья добавлена отдельная реклама ремонта
condition→100 без пополнения лома. Действующий signed SSV personal-hangar-repair
и новый benefit home_condition, verified-owner claim с идемпотентным replay.
Точечный imperial live9132fb7e закреплён release home-condition-ad-20261118.
Actual-handler pg_temp проверки, C# compile/UI guards и post-release health прошли.
Новая APK не выпускалась. Решение:
../../../symbiosis-backend/docs/kdn/library/decisions/tavern-meal-lock-and-home-condition-ad-2026-11-18.md.


2026-11-18 Backend LIVE / Unity LOCAL, M01/M04/M07/M08/M19/M20/M22. «Выездной ремонт»
Аси: 3 server-selected станции, 3 quest-кита(max5),10с/proximity, возврат/report,
pending→claim ordinary/ad. Практика механики через квалификационный предел и
ledger evidence, деньги и наборы атомарны; повтор не дублирует выплату. Новые
repair_kit стопки5, legacy6–25 сохраняются. Лис Теней получает server-owned
случайные визиты по3 станциям,300с/30с. NPC dialog interruption сохраняет dock
игрока и возвращает список. Зависимости: shared SSV/AdMob, active-character
presence, quest personal inventory, profession skills, station contact UI.
Проверено: actual pg_temp lifecycle/ad-idempotency, shared schedule, unit/SSV,
exact-live cargo regression, fullC# и object/modal guards. Новая APK/экраннаяQA
не выполнялись. [Сектор34](../sectors/34-shadows-sector.md),
[контракт](../../../symbiosis-backend/docs/systems/slums-field-repair-and-npc-visits.md).

2026-11-18 M08/M19/M22: итоговый баланс «Выездного ремонта» уточнён пользователем: обычный40SOL/+2репутации/до+.10механики; реклама60SOL/+5репутации/до+.15механики. Server-qualified начисление и однократность повторно проверены pg_temp7/7.

2026-11-18 M01/M07/M19/M20: финальное уточнение Лиса Теней —180с на станции, случайная следующая, скорость820 world units/s по server-resolved координатам; DTO travelSeconds и линейное клиентское движение, корпус110% обычной капсулы. Временные30/30 и фиксированные5с отменены последним решением пользователя. Source slums-npc-visits.js, Imperial resolver, DLWShadowFoxVisitRuntime.cs. Проверено unit7/pg_temp1 (legacy30→180/flight distance), клиентfullC#/object/modal guards.

2026-11-18 M07/M20: летящая капсула Лиса Теней получила штатный selectable NPC target, route info без неподтверждённых social/combat действий. IsOverInteractiveUi распознаёт world interaction hit area до movementArea skip, поэтому выделение не создаёт команду движения. Dependency DLWWorldInteractionSelection/Target, DLWPlayerCapsuleController input, ShadowFoxVisitRuntime; Hide снимает selection прежним OnDisable.


2026-11-19 M01/M07/M19/M20: server-authoritative Miran visit cycle900s home→random station→10s repair→home, normal820 speed, persisted shared row; backend LIVE pg_temp PASS. Unity LOCAL selectable scrap capsulev4 / contact presence. Asya field repair progress modal owns scoped movement suspension and auto-complete request, retains server authority/proximity; audio10s obeys sound setting. Dependencies DLWControlSuspension, object action rows, shared NPC schedule, GameLocalization. No new APK/Play Mode QA.

2026-11-19 Unity LOCAL, M07/M19: ремонт Аси доступен в server radius1200 вместо760. TryBindStoryQuest extendAvailability расширяет только подход к surface-service, сохраняя прежние availability/visible других действий. Ошибка repair-start видна в открываемом окне работы. Два collision ellipse Гильдии шпионов уменьшены20%:344×400 и312×288 halfSize, визуальный размер/координаты станции не менялись.

2026-11-19 M35/M19. Базовый timed курс Лазарета Теней без концентрата до20%HP;
обычный лекарственный курс+25HP до полного здоровья. Одна койка/курсы врача,
энергия2 и обеспечение сохраняются. Ограниченная работа food/water0.5 и existing
clinical degraded duty; общий fitForDuty требует полного здоровья. Исторические
курсы, clinical-cell custody и replay совместимы. 93/93 exact-live-module tests.
[Решение/публикация](../../../symbiosis-backend/docs/kdn/library/decisions/shadow-basic-infirmary-care-2026-11-19.md).

2026-11-19 Unity LOCAL: значок выездного ремонта привязывается ко всем far/near action rows одной станции, повторно и идемпотентно при позднем создании; исчезновение при смене дистанции устранено. Убран автоматически открывавшийся список целей при старте ремонта; accept закрывает подробности, HUD/autopilot/journal сохраняются. Progress panel: иконка инструмента, название станции, отдельный countdown и шкала. По новому решению после третьего ремонта сервер переводит работу прямо в pending reward, клиент автоматически открывает выбор награды, objective не направляет к Асе. Локализованное описание обновлено RU/EN/TR/DE.

2026-11-19 Unity LOCAL, M01/M07/M19/M20: DLWBoboTavernLogisticsRuntime подключён к WorldObjects секторов33/34. Auth DTO /npc-visits/bobo управляет единственным таверненным грузовиком8×25, HP400/speed520, рейсами и порогом ремонта30%; клиент не начисляет груз/HP/запасы. Local legs отображаются по server positions/timing, межсекторный hop не рисует ложный пролёт. Склад таверны показывает crop_biomass/10000, reservedInTransit, состояние/прочность/трюм корабля. Бобо доступен для диалога только pilot.talkable at home, уход закрывает только его разговор и обновляет счётчик персонала.

2026-11-19 M01/M07/M19/M20: Бобо backend LIVE r4 с конечными source pickup/unload receipts, speed320, singlehull400HP,service60s at<=30%,10000rawstock иtalk dwell60. UnityLOCAL last-known stockpresentation безфальшивыхнулирования, parked/flying marker, coppercontext/emblem/externalinfo. Portal information отражаетуниверсальныеврата; reputationUI проверенные20/30/50/100gates сдопусловиями иnumericserverpoints. Производство/продажа/питание Орхана — текущая отдельная интеграция, не менять готовые пайки sector12.

2026-11-19 Backend LIVE / Unity LOCAL, M04/M05/M06/M12/M13/M20: питание «Последнего света» заменено блюдами Орхана. Простая трапеза10SOL/1crop_biomass:5с готовка+10с еда,+20nutrition; фирменная на месте20SOL/2биомассы:15с+10с,+40. Отдельная кухня лавки расходует2raw на1готовую порцию/15с, кладовая максимум100. «Лавка» — пятая карточка корня таверны; продажа5/100SOL в personal bag,maxStack5. Предмет можно съесть из деталей инвентаря активного персонажа:1порция/10с/+40. Сырьё списывается из реального склада таверны, еда/SOL/таймер/повторные запросы серверные. Исходная еда заменена толькоsector34; услугиsector12 и развлечения сохранены.
Клиент: DLWOrhanMealRuntime.cs (BuildShop/BuildDining/Consume), DLWCrewTavernRuntime.cs, DLWPersonalItemPresentation.cs, DLWCharacterSwitcherRuntime.cs. Собственные body-страницы, nativecopperprogressFrame, cooking/eating motion, movementhold и sound5/15/10sec. Ошибки дают выход, сетевой unknown сохраняет transactionId дляretry; shop stock обновляется каждые5с. RU/EN/TR/DE, отдельныеPNGконтейнеров и пользовательский звукготовки. Кухня Rooms показываетреальнуюпанtry/raw/phase через DLWTavernKitchenPresentation.
Backend release orhan-last-light-meals-20261119: service SHA dd9c9ef716958ab6b7aad0790c4d9e237cd04a7cc1c0c910b53f08de461f3bbb; unit5/5 +PG lifecycle pre/post1/1, auth401, healthapp/dbOK, running/restarts0. Автономный выпуск подтверждён квитанциями безвыплат игрокам. НоваяAPK и экраннаяPlayModeQA не выполнялись.

2026-11-19, новое решение пользователя: склад готового блюда Орхана имеет вместимость и производственную цель1000порций вместо100. Склад сырой пищевой биомассы сохраняет10000; упаковкапродажи/стопка5, рецепт2биомассы/15с и цены не меняются. UI использует pantryCapacity из серверногоDTO, локальный fallback обновлён1000.


2026-11-19 Backend LIVE / Unity LOCAL, M04/M05/M06/M07/M12/M13/M20: лавка теперь две вкладки «Купить»/«Продать», только товарные строки. Покупка фирменного блюда5/100SOL, обратный выкуп5/120SOL по последнему решению пользователя. Продажа возвращает5порций в pantry только при наличии места с учётом текущего batch; bag/wallet/pantry атомарны и идемпотентны. Pantrycapacity/target1000, запас сохранён. Производственная информация из лавки убрана, остаётся на кухне.
Пищевая биомасса продаётся только из излишка сверх4000 (резерв не продаётся), стопками25 в настоящий трюм персонажа. Server dynamic price25..50SOL: чем меньше excess, темдороже; maximum50. expectedPriceSolars защищает котировку: при изменении нет списания/автопокупки по новой цене. UI показывает только актуальный товарный остаток/цену.
Фирменное блюдо после успешного restaurant_signature/bag_signature даёт per-character эффект30реальныхминут:10% шансна+1естественный металлолом через collectingScrap, cargo cap соблюдён. Повторное новое блюдо обновляет30минут без накопленияшанса; replay/простое/неуспешныйприём невыдаютэффект. В dropped/barter cargo бонус не применяется. UI показывает бонус в описании/карточке и уведомлениепослееды.
«Услуги» разделены на Столовую/Развлечения/Игры (Oyunlar). SYMBIGRID перенесён в собственный раздел без смены tableID/игрового API. Развлечения: отдельные название/описание/бонусыобщенияидосуга/время; капсульная кнопка сиконкойSOLисуммой рядом, legacy переключатель скрыттолько34. Back/Minimize/Restore сохраняют существующего владельца таверны.
Backend release orhan-commerce-buff-biomass-20261119: Orhan0aa657f00a59f5e6cc0f76205b5f639be6aeb161a0683a50c772242e9683de25, exact-live dynasty-world8e047060c2308680b20405d28d84415dbc47e311e49b327863f06cae077da968. Unit125/125,PG2/2,syntax/auth/healthPASS. UI fullC# иobject/modalguardsPASS. НоваяAPK/визуальнаяPlayModeпроверка не выполнялись.
`n2026-11-19 HUD quickslots: DLWCharacterQuickSlotsRuntime — double-click menu/systems toggles local row visibility; single-click delay300ms. Depends on existing assignments/drag/modal guard; no backend contract change. Local source only.
`n2026-11-19 HUD quickslots: row collapse теперь360ms unscaled translate/scale/fade к header; обратимая фаза, blocked raycasts при скрытии, drag reset. Backend/assignments contract unchanged.
`n2026-11-19 UI feedback: station buttons use shared DLWStationClickSound -> DynastyLegacy/dlw_tablet_click, AppSettings.SoundEnabled. Shared frame factory and station styling cover section navigation; no server change.
`n2026-11-19 HUD collapse fix: CanvasGroup initialization at slot creation, Unity-safe fallback/revalidation in AnimateShortcutRows; prevents per-frame MissingComponentException. Local source, no backend change.
`n2026-11-19 HUD/station click coverage: DLWCollapsibleHudColumns.MakeButton and settings/language rows now bind existing DLWStationClickSound idempotently; station headers bind through DLWObjectWindowUi. Presentation changes include96native transparent sprites and distinct role keys. Saved shortcut identifiers preserved. FullC#/object/modalchecksPASS; no backend release or APK.


2026-11-19 Unity LOCAL, M20/M28: [магазин Violit в планшете](tablet-shop-2026-11-19.md) использует существующие четыре Google Play SKU50/120/300/700 через OzAmetistShopService → MonetizationService → UnityIapPurchaseProvider → /iap/google/verify. Добавлены баланс VLT, реальные цены, отмена, защита от повторного нажатия и восстановление незавершённых покупок (startup fetch/direct retry с15s throttle). Серверный баланс применяется после проверки; локального начисления за нажатие нет. Backend и consume-контракт не менялись. Проверки: C# compile,10 fake-store assertions; реальные платежи и Android-сборка не выполнялись. Ограничение двойного consume задокументировано в связанном описании.

2026-11-19 Unity/Backend LOCAL, M20/M28: [бонусы магазина Violit](violit-shop-bonuses-2026-11-19.md):1 VLT однократно на аккаунт,3 VLT за подписанную SSV-рекламу до3 раз/UTC-день. /shop/violit/bonus + account row lock + receipts + tickets с уникальной Google transaction; старые локальные free/ad начисления магазина заменены серверным балансом. Зависимости: MonetizationService → GoogleMobileAdsProvider → существующий Sem SSV dispatcher → violit-shop-bonuses.js → accounts. Реклама/бонусы не опубликованы и на устройстве не проверены.

2026-11-19 Unity LOCAL, M19: ошибка статуса мастерской не заменяется пустым экраном salvage setup. Сохранены локализованная причина и Retry; серверная свежесть присутствия24s не ослаблена, вложенные100/300 не менялись. KDN: personal-hangar-workshop-status-error-2026-11-19.

2026-11-19 Backend LIVE, M19: repair_kit → personal inventory в торговле/практике/заказах/цехе/спасении/краже; safe idempotent legacy cargo migration. Read-only workshop status отделён от station mutation authorization. Проверки29/29 кандидатов,8/8 установленных хешей иhealth PASS. KDN personal-repair-kits-inventory-2026-11-19. Unity display LOCAL.

2026-11-19 Backend LIVE, M19: восстановлена отсутствовавшая deposit_salvage_scrap_from_cargo (реальный409 unknown-workshop-action). Списание склад→трюм до remaining, cargo revision, receipt/replay, active hangar cargo mirror и installed equipment preservation.3 focused PASS, syntax/health OK. KDN personal-repair-kits-inventory-2026-11-19.

2026-11-19 Backend LIVE / Unity LOCAL, M19: лог подбора показывает base+bonus от блюда по серверному scrapPickup, replay сохраняет разбивку, capacity clipping не рисует неполученный бонус.125 testsPASS, C# compilePASS, healthOK. KDN collector-meal-bonus-pickup-log-2026-11-19; APK не собиралась.

2026-11-19 Backend LIVE / Unity LOCAL, M19: active effect icons слева от ship HP/cargo, green buff/red debuff, modal description + server-synced countdown; expiry/context switch clears icon. Meal projection only reads current character world_state; negative effects preserved.9 backendtestsPASS, C#0errors, template/modalguardPASS, healthOK; real active visual test pending, APK not built. Docs/ui/active-effects-hud-2026-11-19.md; KDN active-effects-hud-2026-11-19.

2026-11-19 Backend LIVE, M19: normalizeCharacterWorldState сохраняет orhanScrapBonus/portableMealActivity, исключая потерю30min эффекта при переходах персонажа.9 regression/meal PASS на кандидате, syntax/healthOK; Tristan восстановлен только receipt-backed остаток до20:23:45Z, saved/norm/HUD повторно подтверждены. KDN orhan-meal-effect-world-preservation-2026-11-19.


2026-11-19 — M19 / личный дом и переработчик: Backend LIVE исправляет amount:0 текущего клиента для автоматического пополнения из трюма; строительство переработчика теперь600секунд с абсолютным startedAtUnix вместо мгновенного completed. Оборудование и завершённые постройки сохранены. Unity LOCAL: маршрутизация countdown и защита подтверждённого maintenance-снимка; APK не собрана. Проверки и ограниченное восстановление исходного таймера Tristan: [решение](../../../symbiosis-backend/docs/kdn/library/decisions/home-maintenance-and-salvage-timer-2026-11-19.md).

2026-11-19 Unity/Backend LOCAL, M02/M19: [стройка площадок личного ангара](personal-hangar-bay-construction-2026-11-19.md). Малая:200 лома/300s; средняя:500 лома/900s. Полная сдача через hangar_slot_repair_deposit запускает persistent server timer; готовность обязательна перед размещением/парковкой/сборкой. Unity показывает таймер/прогресс и ждёт freshserverready; прежний instantrepair и medium1000 заменены. Завершённые/занятые legacyплощадки сохраняются. Изменения не опубликованы; детали миграции и проверки в документе.

2026-11-19 M02/M19 LOCAL clarification supersedes automatic-start bay behavior: полное финансирование сохраняется pending, отдельный hangar_slot_build начинает server300/900s, idempotency без дополнительного списания. Shared reserve пополняется из docked ship cargo через прежний home_transfer/ship_to_storage. Серые/бронзовые иконки показывают только serverready. [Контракт и проверки](personal-hangar-bay-construction-2026-11-19.md).

2026-11-19 Unity LOCAL — полёт в секторе34: ShadowSmuggler3401 больше не создаёт DLWOrbitalObstacle; пролёт поверх курьера разрешён. DLWWorldInteractionTarget и серверный ID shadow-smuggler-3401 сохраняют сканирование/взаимодействия. Собственный маршрут курьера обходит станции как прежде. Backend/APK без изменений.

2026-11-19 M02/M19 LOCAL follow-up supersedes shared-reserve UI: per-bay «Пополнить» → выбор warehouse_to_slot или ship_to_slot → bounded atomic deposit с revisions и source-bound receipt. Для ship source синхронно обновляются dynasty_player_cargo, active hangar ship cargo и выбранная площадка; склад не затрагивается. Explicit Build и таймеры прежние. [Контракт](personal-hangar-bay-construction-2026-11-19.md).

2026-11-20 Unity LOCAL — HUD корабля: удержание0.45s переносит полосу HP/щита/трюма внутри прямоугольника между четырьмя рядами quickslots. Полные габариты ограничены фактической геометрией HUD, позиция нормализована и сохранена по персонажу. DLWFlightReadoutDragRuntime подключается в DLWPlayerCombatRuntime.BuildHealthBar; прежний combat.Update больше не возвращает бар вниз. Backend/APK не менялись. [Контракт](../ui/flight-readout-drag-2026-11-20.md).

2026-11-20 — водный цех Гильдии воров: Backend LIVE, Unity LOCAL. Рен Тар возит реальныйwater_ice со склада31 через33 отдельным грузовиком моделиБобо; Лина Восс перерабатывает50→40purified_technical_water за30s (имперские12s не изменены). Два склада10000, persistedcargo/recipe/receipts, резерв источника и rollback защищены. ВStationSection разделы производства/складов/двухработников, NPCкорабль поserverDTO в31/33/34 безколлизии. [Контракт](../../../symbiosis-backend/docs/systems/thieves-guild-water.md). Кухня Орхана/доставкаводыБобо ещё не подключены этим scope;APK не собрана.

2026-11-20 Backend LIVE — «Тихий сток»: лимит льда10000,готовойводы20000;полная40ед.партия резервирует outputCapacity отдельно от raw capacity. Перевозчик по-прежнему учитывает raw+reservedInTransit. Запасы/груз/таймеры сохранены;DTO показываетразныелимиты.6unit/actualPG1/healthPASS.

2026-11-20 LIVE — исправлена домашняя точка Рена: прежде POINTS.home(-1700,-700) оставался на старом месте станции между текущим «Тихим стоком» и таверной. Теперь advance читает только developer_object_transform для capital-01/34/ThievesGuildStation; причал=(station.x,station.y-700). Проверено station(-1221.0594482421875,405.247314453125)→dock(-1221.0594482421875,-294.752685546875). Home legs/выгрузка/стоянка/publicposition используют persisted homePoint; локальная длительность рассчитывается из фактической дистанции. Активный возврат и возвращение с ремонта перенаправляются с текущей позиции, груз/миссия/квитанции сохранены. Уже начатый вылет к воротам продолжает свой путь; новые вылеты начинают у актуального причала.7unit/actualPG1/syntax/health PASS. Unity LOCAL: отдельные Ren phase strings RU/EN/TR/DE, контекст обновляется при смене фазы; Bobo stats остаются только нейтральным форматом, личные подписиБобо не используются.

2026-11-20 M02/M19 Backend LIVE — опубликован scoped bay status/deposit/Build contract: hangarSlots возвращается cargo-storage handler, partial warehouse/ship source, explicit Build300/900s, clocks preserved by workshop.14focusedPASS/actualPGrollback/publichealthOK. Broader local core selection/parking/assembly не публиковались. KDN personal-hangar-bay-deposit-live-2026-11-20.

2026-11-20 M12/M19 — «Тёплый контур» (SpyGuildStation): внешний объект/публичный лор/станционное меню и два наставника LOCAL; Backend LIVE устные вводные задания Века (electronics) и Тессы (diagnostics).1000SOL или repТрущоб≥50 → формальное принятие → устный урок безпрактики → claimразблокировки. Сохраняются XP/mastery, guildquests, станционныеIDs; все мутацииserver-authoritative и идемпотентны. Помещения отложены. Зависимости: character-professions, profession-providers/objecttransforms, wallet, work-order receipts, journal/HUD/navigation. Контракт: quests/warm-circuit-oral-professions.md; KDN warm-circuit-oral-mentors-2026-11-20.12focusedPASS/actualPGrollback/healthOK; клиентская визуальнаяприёмка и APK отдельно.

2026-11-20 M12/M19 — processing добавлен к устным наставникам «Тёплого контура»: Орен Вальт,1000SOL либоrep50→oral→claim. Dependencyreuse: existingprofessionprogress/provider/wallet/receipts, stationIDSpyGuildStation, журнал/HUD/navigation; existingelectronics/diagnostics сохраняются. Отдельное окно плавильного цеха покаpresentationonly, без production/recipe/resourcechanges. Контракт quests/warm-circuit-processing-initiation.md; KDN warm-circuit-processing-mentor-2026-11-20.12focusedPASS/actualPGrollback всех3skills. BackendLIVE, clientLOCAL/APKне выпускалась.

2026-11-20 M12/M19 — пользователь исправилпрофессиюОрена: materials/Материаловедение вместо processing. Oren-specific UI/lesson/journal/provider заменены; globalprocessing/Miranсохранены. Legacyofferперенос без доплаты, proof-receiptgate дляавтокоррекцииполученнойнаграды иwarm-migrateaudit;XP/masteryдругихskillнепереписываются.12focusedPASS+actualPGrollback3skillsPASS. Контракт quests/warm-circuit-materials-initiation.md; KDN warm-circuit-oren-materials-correction-2026-11-20. BackendLIVE, UnityLOCAL, APKнеизменён.


2026-11-20 Unity LOCAL, M19: окно сна получило круглую кнопку × с круговым индикатором server-based прогресса; X отправляет home_activity_cancel с исходным transactionId и дожидается подтверждения. При неуспехе остаётся сон/повтор, локальный UI не начисляет потребность. Награда частичного сна требует серверного выпуска; пока он готовится. Кнопки рук72 вместо56, баллоны увеличены. Unity/тесты по просьбе пользователя не запускались.


2026-11-20 FINAL: пользователь утвердил sleep-focus-preview-v03 («DA TAK»): чёткий жёлтый внешний контур всей кровати со спинкой/подушкой, включая левый угол, ореол и затемнение окружения50%. Установлен ресурс dlw_sleep_bed_focus_v1, геометрия маски едина с крупным планом кровати; ×/круговой прогресс остаются сверху. SleepInputLock отключает остальные кнопки на время сна и восстанавливает ранее доступные при закрытии; верхний modal canvas32767. Backend LIVE home-sleep-cancel-20261120: исходные модули не скачивались локально; staged scoped patch, CRLF normalization, точныеanchors, backup, persistent Compose override всей прежней цепочки. Hash hive883708bd41b2b2f9e1602afb6a9c680c3dfb9c12d70bce7695d37e25e492a222; residency212f70b12d2c0851fe591c4449127053ad725dbddb8bcf93d858decafddfdfc6. node --check modules/server PASS; app/databasehealthOK, running/restarts0. Отмена sleep/full_sleep начисляет floor(originalGain*serverElapsed/duration), cap100, row/account locks и отдельная квитанция исключают повтор. Клиент LOCAL, Unity/игровые/DB-тесты не запускались по просьбе пользователя; фактическое прохождение проверяет пользователь.


2026-11-20 Backend LIVE — подтверждена причина HTTP0 сна и heartbeat: pg_stat_activity16:44UTC показал water-storage FORUPDATE waiter1733302 под account advisory, blockerindustrial1733113 и очередь8+heartbeat до47–50с. Боевой hive loadHiveActivityResources всё ещё безусловно блокировал воду, в отличие от актуального local. Выпущены3точечные правки: lockWater=false поумолчанию; conditionalFORUPDATE; mutatingstart блокирует воду только !duplicate && waterCost>0. Вода для гигиены защищена, sleep и state читают безводнойблокировки. Persistentrelease home-sleep-cancel-20261120 hiveSHA04971ed09ee0e6539a0d4a73ae21e3104bdb632dc832094c28806638e4322f5a; backupbeforewaterfix; node--check hive/serverPASS; app/dbhealthOK running/restarts0. Никаких изменений начальныхквестов/maintenancegates/баланса. Unity/игровой запрос не запускались; пользователь повторяет сон.


2026-11-20 FINAL — Backend LIVE / Unity LOCAL, M19/M06: sleep теперь300с/+40 отдыха (старые квитанции используют собственные ends_at-created_at, не новое значение каталога). На чёрном экране справа пропуск за server-verified SSV рекламу либо3Violit из accounts.amethyst_balance, с существующей иконкой dlw_currency_violit_v1. Клиент не начисляет и не списывает самостоятельно; natural/cancel/ad/VLT сериализованы, no-double/charge0 при уже завершённом сне. Звук продлён300с, streaming import.
В центре дневная викторина30канонических вопросов/4варианта, RU/EN/TR/DE, порядок вопросов/вариантов зависит от игрока иUTCдня, выданный вопрос сохраняется при retry. Общий дневнойledger поuser_id не сбрасывается новымсном/персонажем; каждый вопрос расходуется одним ответом, correct+3SOL, максимум90SOL/UTCсутки. После30ответов —30локализованных фактов. Источники/правильныеответы: Docs/art/sources/last-light-rest-2026-11-20/sector34-quiz-and-facts-review-ru.md и quiz/facts-candidates.json. Проверено родствоКель; developer-history merger не включён.
Релиз /opt/symbiosis/game/releases/home-sleep-quiz-20261120/compose.yml сохраняет всю прежнююComposeцепочку и четыре точныхмодуля. SHA hive84dabcc3b02c22e4b80a4f1afc7d906bf96174ab29daedd94650faecad62848d; residencye4f949e47dc7d38390aedff413872bf3c8ffc5587e2ce3766b6fe808dbf78874; quiz51ecec3c602503361263000535aad8593a8ca233ae98940fba8f97bc23131112; bank8605f2997626393f0658803990c2dd6b3d5d67ec97dd9573cc7b0a6934159f63. Source/node--check PASS; app/dbhealthOK running/restarts0. Unity/игровые/DB-тесты и фактический просмотр/списание/выдача не запускались по просьбе пользователя; APK не собиралась.


2026-11-20 Backend LIVE / Unity LOCAL: screenshot «Karakter zaten meşgul». Read-only проверка Trruman/Tristan показала настоящий незавершённый sleep17:49:01–17:54:01UTC; worldbusyReason пуст, других услуг/контрактов нет. Исправлено восстановление: home_activity для того же активного restactivity возвращает существующую квитанцию transactionId/remaining/duration из сохранённых времён до нового start и без начисления/перезапуска. Unity HomeActivityReceipt принимает originaltransactionId и использует его для cancel/skip/quiz. Не сбрасывали действующую активность. PublishedresidencySHA06b443891d9f66e36366b30a2b73811357dfc4f218eec016c3762c90b63f4bc2, persistentrelease home-sleep-quiz-20261120; backupbefore-resume; syntax/healthappdbPASS running/restarts0. Unity/игровые тесты не запускались.


### 2026-11-20 — отдых у окна и выбор дивана
- LOCAL Unity: выбор дивана включает отдельный жёлтый силуэт и 50% затемнение вне предмета; выделения кровати/дивана взаимоисключающие.
- LOCAL Unity: sofa nap открывает DLWWindowRestPresentation, станционное окно разворачивается за 5.5 с на весь экран; DLWRestWindowStars рисует движущиеся звёзды и редкие короткие следы. Возврат 1.8 с после скрытия UI. Чтение (choice 3) не затронуто.
- Assets: dlw_rest_sofa_focus_v1, dlw_rest_station_window_v1; исходники build_sofa_focus_v1.py и station-window-rest-v01.svg в Docs/art/sources/last-light-rest-2026-11-20.
- LIVE backend: новые sleep — 300 секунд/+60 отдыха, прежние receipts сохраняют свой gain. Hive SHA256 ea91d06c14405760bce89459cc28d3ee748febf1e4285695107046bf9060051d.
- LOCAL backend: whitelist отмены расширен на nap с пропорциональной наградой исходного receipt. НЕ опубликован: auto-review отклонил scp патча, требуется явное разрешение пользователя на live-изменение. Поэтому отмена sofa nap пока требует серверной публикации.
- Unity и игровые тесты не запускались по ограничению пользователя; работоспособность GameView не подтверждена.


### 2026-11-20 — исправление отмены nap и камеры окна
- Повторный прямой запрос пользователя исправить HTTP409 home-activity-cancel-rest-only: nap разрешён в существующей отмене с пропорциональной наградой. Опубликован точечный патч; hive-services.js SHA256 4f1e26528bbd929827f3af5a46f96a1bab8adefecc4edd846af6fb68c791e94b. Предыдущее блокирование публикации разрешено после нового поручения пользователя.
- LOCAL DLWWindowRestPresentation: окно закреплено в комнате; вся сцена масштабируется и смещается к центру окна за 5.5 с. Внешние четыре области плавно затемняются до 60%; возврат всей сцены 1.8 с. Звёзды остаются внутри стекла. Unity/игровые проверки не запускались.


### 2026-11-20 — пролетающие объекты во время отдыха у окна (M06/M19)
Unity LOCAL: DLWRestWindowObjects подключён к стеклу в DLWWindowRestPresentation только для отдыха на диване nap. Три авторских SVG/PNG: корабль, обломок, спутник; движение внутри окна, попадание запрашивает home_window_object_claim. Награда только по подтверждённому серверному wallet, зелёное +1 и официальная иконка SOL в точке нажатия, подъём/растворение 1.25с. Повторный клик блокируется; отмена останавливает объекты до возврата в комнату. Зависимости: текущий receipt nap, авторизованный new-home endpoint, серверная уникальность объекта, имперский кошелёк. Финальный статус backend будет записан после публикации. Unity и игровые тесты не запускались.


### 2026-11-20 — LIVE начисление за объекты / LOCAL художественная версия 2
Backend опубликован: /opt/symbiosis/game/releases/home-window-objects-20261120, постоянные mounts добавлены поверх полной действующей Compose chain. imperial-residency.js SHA256 e12d8b080b046454aecf2e5217fe5f0429a9ff01ad6b87adbafb9f2ac15978e0; home-window-objects.js 98d8a6ac7fa6955c7c006815dd4107a271689614eae949cc1d1a601bb11eaff9. Синтаксис JS проверен; health/database ok. Первый слот через5.5с, далее каждые8с, жизнь7с; +1SOL за уникальный слот активного nap, replay без повторного кредита. Новая таблица ledger создаётся обработчиком при первом обращении; игровой claim вручную не вызывался.
Unity LOCAL: три улучшенных рисованных объекта (корабль, неровный обломок, спутник), SVG/PNG v2 и воспроизводимый build_flyby_art_v2.py; предпросмотр flyby-objects-preview-v2.png. Реальные награды выводятся зелёным +1 с канонической SOL-иконкой в позиции попадания после подтверждения сервера. Зона попадания ограничена эллипсом вокруг объекта. Unity и игровые тесты не запускались.


### 2026-11-20 — ручное перелистывание книги
LOCAL Unity: DLWReadingPresentation + DLWReadingBookGraphic, runtime создаются только для nap при restActivityChoice=3 (книжный шкаф). Книга летит от шкафа .115/.59 в центр .5/.51 и раскрывается за2.2с; комната затемняется67%. Ручной drag: влево следующая/вправо предыдущая, порог22%, незавершённый свайп возвращает лист; автоматического перелистывания нет. Круглая отмена/прогресс используют текущий nap receipt и действующую серверную пропорциональную отмену. Закрытие и возврат1.6с после скрытия UI. Ручная рисовка procedural UI mesh, без генерации. Награда/длительность чтения не менялись. Unity/игровые тесты не запускались.


### 2026-11-20 — непрерывные страницы и обратный свайп (LOCAL)
По прямому отзыву о сбросе кадра DLWReadingBookGraphic заменяет условный плоский лист текстурированными сторонами из общего атласаv9. Статические/движущиеся стороны имеют одинаковые конечные кривые и UV; после завершения фаза сбрасывается в ту же геометрию. Вперёд/назад симметричны, назад доступно после первого завершённого переворота. Звук пользователя и SoundEnabled сохранены. В покое сетка не перестраивается каждый кадр. DLWReadingPresentation использует base_v1 без дублированного текста, atlas pages_v1 — копияv9. Без рисунка/закладки, письмо условное. Это общий повторяемый рисунок страниц, не уникальный литературный том.
Редактируемые источники/экспорты: build_reading_tome_continuity_v1.py, reading-tome-base-v1.svg, reading-tome-pages-v1.svg; Resources dlw_reading_tome_{base,pages}_v1.png. Изменены только клиентские source/assets, не сервер/баланс. Unity и игровые тесты не запускались; свайпы на устройстве не подтверждены. Предпросмотр render_book_continuity_v10.py не является GameView.


### 2026-11-20 — свободное чтение и книга сектора 34 (локально)

В личной комнате у шкафа добавлены «Читать книгу» и «Мои книги». Чтение открыто до закрытия игроком; после первой минуты существующий серверный nap выдаёт +20 отдыха один раз, повторная активность автоматически не запускается. Видимый таймер и кольцо чтения убраны. При заполненном отдыхе книга доступна без новой награды.

Добавлен ресурс `Assets/Resources/DynastyLegacy/Books/sector34_lore_v1.json`: восемь страниц на RU/EN/TR/DE, подтверждения в `Docs/art/sources/last-light-rest-2026-11-20/sector34-lore-book-sources.md`. Над книгой отдельное окно одной страницы: кнопки назад/вперёд скрывают текст, запускают переворот листа и плавно показывают новую страницу. Свайпы сохранены. Unity и игровые проверки не запускались по указанию пользователя; сервер не изменялся. Художественная учебная цель остаётся на паузе.


2026-11-22 — M29/M01, Unity source LOCAL: общий DLWOrbitalZoomController получил дополнительные уровни1.8x/3x для осмотра векторной капсулы. Старые индексы0..3, начальный Near1x, миграция LegacyPrefs и QuestCameraFocus1x сохранены. Верхний clamp/preferences/кнопка+ поддерживают индекс5. FollowPlayer, границы и плавность прежние. Backend не менялся; Unity/компиляция/тесты/сборки не запускались.


2026-11-22 Unity LOCAL, M19/M29: Медная башня получила boarding hotspot на нарисованном сборщике через прежний DockCollector/server borrow/park guards; четыре contour masks и раздельные hitareas. Asya motion16: .75с load +.30с return, подготовка по реальной дистанции луча, travel wrist210330/forward hands, носовой источник луча и плавное наведение кdebris. Backend/награды не менялись; Unity/тесты/сборки не запускались. Протоколы Docs/art/copper-tower-boarding-focus-2026-11-22.md и asya-collector-v10-installation-2026-11-22.md.


2026-11-22 Unity LOCAL, M19/M29: модель сборщика Аси названа «Скарабей», ID slums-hive-scrap-collector-01 сохранён; локализованное название в каталоге/мастерской. Motion17: две янтарные ленты из реальных выдвижных сопел, отдельная история каждого двигателя; общий капсульный голубой след для других кораблей прежний. Источники DLWAsyaCollectorV10Visual.cs и DLWCapsuleLightTrail в DLWSlumsRuntime.cs. Backend/баланс не менялись; Unity/тесты/сборки не запускались.


2026-11-22 Unity LOCAL M19/M29, Scarab motion18: cyan tractor Image заменён мягким янтарно-медовым procedural field (DLWScarabTractorBeamGraphic); endpoints/подтягивание/server callback прежние. Стоянка: небольшие кистевые/пальцевые servo movements, подавляются полётом/лучом/сбором; корпус/коллизии без изменений. Unity/компиляция/тесты/сборки не запускались.


2026-11-22 Unity LOCAL: «Скарабей» art11 — по игровому отзыву приглушён светлый корпус до тонального родства с клешнями, только roof/shellgradients. Геометрия10, motion18, ID/23ресурса/баланс прежние;23SVG записаны,meta/GUID сохранены. Unity/GameView/тесты/сборки не запускались. Протокол asya-collector-v10-installation-2026-11-22.md.


## 2026-11-24 — автомат «Коррозия: Последний рубеж» (M06, Unity LOCAL)
По прямому поручению установлен просмотренный автомат12 в Услуги → Развлечения таверны DerelictHabitat_1. Контур/«Игры» → балончик запуска → кривые веки/чёрный кадр → локальный шутер с10 уровнями. Голова входит сверху слева, тело появляется по очереди;9–27 частей, скорость растёт, три жизни на уровень, следующий/повтор/выход. Снаряды/попадания из пула. Ручные SVG/17PNG по мотивам архивной Коррозии; врагV1 отклонён как цепочка жетонов, актуальная вытянутая змеяV2. Награды экономики/SOL/станционные услуги/SYMBIGRID/стыковка не менялись. Тексты RU/EN/TR/DE. Клиентские исходники подключены; APK не собрана, Game View/телефон не проверены. [Контракт](lastlight-worm-arcade-2026-11-24.md), [исследование](lastlight-worm-arcade-research-2026-11-24.md).

2026-11-24 M06, arcade motionV3 LOCAL: змей проходит скруглённые повороты, источник Serpentine в DLWWormArcadeGame; head-first top-left entry сохранён.311346 production path samples/10levels PASS. [Контракт](lastlight-worm-arcade-2026-11-24.md). Game View не проверен.

2026-11-24 M06 UnityEditor QA: DLWArcadeVisualCheck проверилactualUI/импорт17спрайтов,10waves/lose/retry и2cameraaspect; исправленообрезаниеназвания. Play/touch/докинг остаются отдельными. [Отчёт](../art/sources/corrosion-last-line-2026-11-24/unity-editor-check-2026-11-24/report.txt).

2026-11-24 M06 LOCAL input fix: реальный пользовательский Play выявил InvalidOperationException из старого UnityEngine.Input при activeInputHandler=1. DLWWormArcadeGame переведён на установленный Input System (touch/mouse/keyboard), настройки проекта сохранены. C# compile exit0; повторный Play/touch не проверен. См. lastlight-worm-arcade-2026-11-24.md.

2026-11-24 M06 LOCAL, новое решение пользователя: после перехода сначала стартовая карточка «Начать», раунд не запускается автоматически. DLWWormArcadeGame.Open → ShowMenu, onClick → StartCampaign; RU/EN/TR/DE. Предыдущее autoplay требование Editor QA заменено на проверку меню/кнопки; повторный Play пока не выполнен. Контракт lastlight-worm-arcade-2026-11-24.md.

2026-11-24 M06 LOCAL — новое ядро Corrosion arcade: игрок без HP/жизней, единственный прорыв змеи в нижний центральный выход завершает партию. Прочные сегменты12–30, медленнее движение/шире спуск, перекрытие1.30×, плавное стягивание передней группы к хвосту при уничтожении середины. Между волнами выбор damage/beams/crit с4 редкостями, только на партию; синтезированные SFX через DLWCorrosionArcadeAudio/SoundEnabled. Предыдущий трёхжизненный контракт исторический. Числа/ограничения/проверки: lastlight-worm-arcade-2026-11-24.md. Backend/economy/APK не изменяются.

2026-11-24 M05/M06 Unity LOCAL / Backend LOCAL: обычный online-расход потребностей в аркаде сохраняется; `game_venue_paused` не применяется. Только активный раунд начисляет серверные `recreation +1/30с`, cap100. Begin/heartbeat/end связаны со свежим присутствием у DerelictHabitat_1, активным персонажем и connection; server clock, sequence, 20с expiry и 12с gap cap исключают меню/карточки/поражение/focus/offline catch-up и повторные начисления. Остаток хранится между открытиями без open-бонуса. [Контракт интеграции](lastlight-worm-arcade-recreation-2026-11-24.md). Нужны отдельные backend release и обновлённый клиент; live/APK не менялись.

2026-11-24 M06 LOCAL — Corrosion arcade: base+4 slots из15 дополнительных орудий, индивидуальные дальность/пробитие/взрыв/DoT/уязвимость/замедление/самонаведение/отскоки/автодрон; карточки только для выбранного вооружения, новые типы изgoldnodes.4эволюции корпуса/модульная сборка/weaponicons и pooled hitFX с фактическимdamage.24–42seg/HP65×1.32^(level−1), первый раунд усилен. Персонаж normaldecay, recreation+1/30active sec helper подключён, backend LOCAL/not released. [Контракт](corrosion-arcade-weapons-2026-11-24.md). По указанию пользователя Unity не запускать; тестирует пользователь.

2026-11-24 M06 LOCAL — вместо десяти уровней теперь один непрерывный бой: 40 паков по пять частей и отдельная неуязвимая голова. Общая прочность пятёрки: 100/200/400/500, затем +7% на пак. Десять типов оболочки имеют мягкие сопротивления. Пробитие удаляет всю пятёрку и стягивает переднюю часть назад с сохранением хвоста. Пак №3/7/11… даёт улучшение, №4/8/12… — новый модуль. Маска попаданий учитывает паки, поэтому один взрыв/луч не списывает общий HP пять раз. Источник: DLWArcadePackRules/PackState/Collapse. [Актуальный контракт](corrosion-arcade-packs-2026-11-24.md). Unity/Play проверяет пользователь.

2026-11-24 M05/M06 — Öz Okey: таверна34 star_dice→полноэкранная интерактивная игра с главным меню/выбором режима. Цена одиночной10SOL, общий стол4×10SOL/банк40победителю; серверные квитанции, готовность, ходы/приватная рука, единичная выплата и возврат без победителя. Потребности заморожены только по активной Okey-сессии; recreation+1/60sec, меню/ожидание исключены. Зависимости M05 needs, M06 таверна/кошелёк, активный персонаж/connection/presence34. Клиент DLWOkeyGame/Rules/Station/RecreationMeter, backend oz-okey-* и character-need-balance. [Контракт/фактические проверки](oz-okey-2026-11-24.md). Unity/Play/APK не запускались; live-статус фиксируется отдельно после выпуска.

2026-11-24 M06 Corrosion LOCAL: настоящий вход головы/тела из-за левой границы через продолжение Serpentine и WormClippedLayer; body spacing0.026/width0.0494, скорость масштабирована с сохранением ~271с подачи хвоста. Splash ограничен одним вторичным паком35%; миномёт двумя паками100/35%; Tesla последовательная цепь до3разных паков,0.09combatsec/radius0.16, pooled arcs. Подключены20KenneyCC0OGG с индивидуальными16weaponshots. Контракт: corrosion-arcade-packs-2026-11-24.md и corrosion-arcade-vfx-contract-2026-11-24.md (в Docs/design). Коллекция/выбор5/постоянныеуровни/SOLящики находятся в отдельной текущей разработке; не объявлены released. Unity/Play/APK/live не запускались.

2026-11-24 M06/E01 Corrosion Armory LOCAL: account-wide коллекция16семейств и Cannon+4 loadout, starter Cannon/Laser/Plasma/Shotgun/Cryo, fixed collection rarity отдельно от run-card rarity. Permanent level1–5 даёт +4% damage/уровень; upgrades copies2/4/8/16 + SOL20/50/100/180. Server-random crates40/120/300 SOL дают3/8/18копий с rare+/epic+ guarantee, atomic wallet lock и fingerprinted immutable receipt. Battle ledger закрепляет presence/character/connection/loadout; client `win` не принимается, end=`verification_required`,20SOL не начисляются до отдельного проверяемого combat protocol. [Контракт](corrosion-arcade-armory-research-2026-11-24.md). Нужен backend release; live/DB/Unity/Play/APK не менялись.

2026-11-24 M06 LOCAL integration: клиентский арсенал подключён к стартовому меню/результату;5owned-card deck ограничивает предложения новых модулей, Cannon единственный стартовый. Permanentlevels1–5 дают0..16% damage; покупки SOL/ящики через отдельный servertransport с idempotent receipts. Hull07+weapon05 иsingle-drone57PNG подключенычерезDLWCorrosionShipArt, общиеиконки; игровыеэмиттеры/коллизиисохранены. Полныйконтракт Docs/design/corrosion-arcade-client-integration-2026-11-24.md (изsector — ../design/). Backendнеопубликован, победные20SOLнеактивныпоканетserververifiedcombat. ПослеlatestUI/artподключенияUnity/Play/compile/tests/buildsне запускались.

2026-11-24 M06 UI revision LOCAL после пользовательских скриншотов: аркада вынесена из Canvas/масок окна таверны в собственный fullscreen Canvas30000, field97%×84.5% safearea. Меню/результат/выбор3крупныхкарточек непрозрачныеполноэкранные. Арсенал4раздела и4крупныекарточкинастранице, отдельнаяпрокачка, крупныеиконкикомплекта. HPнакаждойпятёркеобщихсегментовчитаетреальнуюпрочностьпака;головабезHP. Контрактcorrosion-arcade-client-integration-2026-11-24.md. Unity/Play/compile/tests/buildsне запускались; пользовательпроверяет.

2026-11-24 M06 — Öz Okey UI follow-up: fitted2×16 rack/max15owned, single stock, persistent four discard slots with valid/invalid drag feedback. Local pure `DLWOkeyRackSorter` Colors/Melds/Pairs + atomic `DLWOkeyRack.ApplyLayout`; sorting popup pauses active-time predicate. Currency/server protocols unchanged. Current source/proofs/tests: [Okey specification](oz-okey-2026-11-24.md), `DLWOkeyGame.RoundLayout/DiscardSlots/Sorting`, OkeyRackCheck340154/OkeySortCheck93186. Unity/Play/APK/deploy not run.

### 2026-11-24 — M05/M06: единая геометрия игрового стола
Локально: новая зависимость DLWOkeyTableGeometry задаёт native 1536×360 подставку, две реальные выемки (top-origin y24…163 /197…336), 16 позиций с pitch90 и физическую высоту камня 127.37. DLWOkeyGame.RackInput использует эту же модель для отображения и Hit/drop, без растягивания nine-slice и независимых процентов высоты. Подставка сохраняет aspect и целиком занимает не более y=.40. Сетка владения 2×16 и максимум 15 не менялись. Добавлены проверки фактического попадания всех 32 камней в выемки, aspect и обратного преобразования hit на семи размерах. TableStyle/rack обновлён под модель. Профили и сбросы расставлены симметрично; четыре места сброса имеют физическую пропорцию128:176. Backend-контракты, стоимость, правила выигрыша не менялись. Unity/user playtest остаётся отдельной приёмкой; APK/публикации нет.

2026-11-24 Unity LOCAL / Backend LOCAL, M04/M12/M16/M20/M28: по решению пользователя подключён новый инвентарь сектора34 (SlumsInventoryV10),12боковыхслотовснаряжения,капсула6×4,личныйзащищённый1из3. Любые вещи переносятся между bag/protectedItems через новый authenticated revision/idempotent endpoint;2слотазакрыты. Currentdeath/theft/barterисходники исключают protectedsidecar. Не опубликовано на backend, Unity/компиляция/тесты/сборки не запускались; liveпереноснеподтверждён. [Контракт и ограничения](../art/sources/slums-inventory-window-2026-11-24-art4/INSTALL-RUNTIME-2026-11-24.md).

2026-11-24 M05/M06 — Öz Okey: свой профиль убран со стола, четыре сброса симметрично удалены от центра; боковые быстрые Colors/Numbers/Melds/Pairs. Добавлена advisory-декларация семи пар: DLWOkeyGame.PairIntent + Network/Editor, backend oz-okey-tables.declarePairs и POST /dynasty/world/oz-okey/tables/declare-pairs, publicmatch.pairIntents[4], receiptdeclare_pairs. Не меняетSOL/ход/руку/победу; флаг толькона текущийраунд, авторизованное своёместо, retryидемпотентен. Numbers добавленвDLWOkeyRackSorterбез измененияIDs. Проверкиsort124224,geometry1127,rack340154,Node15,isolatedactualPG19PASS,Assembly-CSharpPASS. ТолькоLOCAL; Unity/APK/deployне выполнялись. Контракт: [Öz Okey](oz-okey-2026-11-24.md).

2026-11-24 M05/M06 — утверждённая композиция сохранена; выход «раунд→главное менюÖzOkey→таверна», с подтверждённым solo/end илиonlineleave до main и повтором неопределённогоleave. Новая клиентская зависимость DLWOkeyTurnTiming исключает перенос сроков хода при чистых перерисовках. DLWOkeyTableGeometry.Hit теперь отклоняет рамку и полки; внешнее взятие показывает цель, не меняя владение до подтверждения. Отдельный operation-aware retry вместо произвольного повторения через слот сброса; immediate-state при version-conflict/replayed. Проверки geometry2996/rack340154/timing1005/Editor26/Assembly-CSharpPASS. ТолькоLOCAL, безUnity/APK/deploy. Подробности oz-okey-quality-2026-11-24.md.

2026-11-24 LOCAL уточнение M04/M12/M16/M20/M28: деньги SOL при персонаже трактуются пользователем как физическая пачка, занимающая слот. Добавлены cashSlotIndex/usedSlots+cash, защищённыеSOL с атомарным дебитомcanonicalwallet, bag_move(move/swap вещей/денег), один protectedслотиз3. UIfullscreenбезстаройстекляннойрамы, VLTиконка+0 всегдавидимы. КонтрактпокаLOCAL,неопубликован; тесты/Unityне запускались. Полныйlegacybagcashoverflowотмечен явно; не заявлена миграция всехнаградныхаллокаторов.

2026-11-24 Backend LIVE / Unity LOCAL — M04/M12/M16/M20/M28: по прямому разрешению пользователя выпущен protectedinventory/cash/reorder пакетc16ba148.1защищённыйслотиз3,физическиеSOL/перенос/домашнийwalletsync;кодклиентановыйинвентарь34/VLT0/fullscreenлокален. Publichealth200,route401вместо404,schemaиhashпроверены,реальныепереносы/смерть/грабёжвGameViewнепроверены. [Точный выпуск/backup/границы](../art/sources/slums-inventory-window-2026-11-24-art4/RELEASE-LIVE-2026-11-24.md). Старые LOCAL/not-publishedметкивыше superseded этим выпуском.

### 2026-11-24 — M04/M05/M06/M28: Öz Okey и настоящий SOL, подготовка выпуска
Новое прямое поручение пользователя: убрать тестовую подпись, выделить деньги и подключить реальную валюту с настройкой сервера. Клиент LOCAL: каноническая SOL-иконка + отдельная сумма/единица, default-off Editor fixture.v3, walletRevision/монотонное обновление общего DLWImperialCurrencyService и подписка CurrencyChanged. Материальная зависимость: Okey-debit/settlement должны обновлять не только dynasty_player_wallet, но и физический cashSolars mirror нового live protected-inventory в той же транзакции. До проверки cash mirror кандидат r2 не выпускается. Backend-факты до выпуска: POST Okeystatus/list/recreation отсутствуют404; сервер ещё не изменён. Клиентская компиляция и28 fixture/38 entry/222 layout/1005 timing PASS, sourceproof отдельно. Не объявлять real-wallet-ready по одному UI; фактический результат релиза будет записан отдельным обновлением. Источники: [контракт](oz-okey-2026-11-24.md), [проверки](oz-okey-quality-2026-11-24.md), U DLWOkeyGame.Payment.cs/DLWMerchantFactionRuntime.cs, B oz-okey-entry/tables/recreation. Unity/Play/APK не запускались; серверный выпуск разрешён только для данного Okey-пакета.

### 2026-11-24 — M04/M05/M06/M28, Backend LIVE r4 / Unity LOCAL
Предыдущая подготовка Okey r2 superseded проверенным выпуском oz-okey-20261124-r4. Точные8файлов и protectedinventory c16dependency проверены; health200,18auth401, actualfee10SOL/pot40. Atomiccanonicalwallet+physicalcash,revisionreceipts,fullbag retryable settlement,isolatedexpiry savepoints. Реальные кошельки тестами не изменялись. Клиент default-offfixturev3, SOLicon+отдельнаясумма, общаяcurrencyrevision/eventсинхронизация; existinginventory recovery безleave/automaticretry. M05 activeplay freeze/+1min сервернаяоснова включена; ручнойUnity/4-клиентный тест ещё впереди. Unity/Play/APK не запускались. Подробности: [Okey quality/release](oz-okey-quality-2026-11-24.md), backend [dated decision](../../../symbiosis-backend/docs/kdn/library/decisions/oz-okey-2026-11-24.md). Новые mechanicIDs не созданы.


### 2026-11-25 — Сем: ручная передача и одноразовое обучение
Backend LIVE / Unity LOCAL. M04/M12/M19/M20: 50rep→настоящее inventory quest item→журнал/навигация к DerelictHabitat_3→диалог Керема→ручной drag/drop→награда. Альтернатива1000SOL открывает Logistics без доставки. Реклама +5.0 практики один раз через verifiedSSV; preload заранее. Подробности и ограничения: [отчёт](../art/sources/sem-logistics-quest-window-2026-11-25-art4/INSTALL-AND-RESET-2026-11-25.md). Не утверждается проверка Unity/ролика/жестов на телефоне.


### 2026-11-25 — M19/M29: возврат корабля Аси и временный запрет
Backend LIVE: Tristan Koval MB-5CA195B0 снят со Скарабея, корпус припаркован у SlumsHive03, прочность156 и3металлолома сохранены. ui_state.asyaCollectorAccessBlocked блокирует выдачу/старые Asyaоперации и общий выбор корабля для этого персонажа до отдельного снятия при переработке цепочки; stageпроекции-1. Деньги/личный инвентарь/другие корабли не менялись. Источник B services/dynasty-world.js; отчёт symbiosis-backend/docs/kdn/library/decisions/asya-collector-return-lock-2026-11-25.md. LiveDB/HTTP200 проверены; Unity/Play/сборки не запускались.


2026-11-25 Unity LOCAL M19: окно Проводника после видео переработано под сектор34, крупный живой текст/scroll и кнопка. После «Далее» отдельный сохранённый шаг с жёлтым контуром QuestAutopilot, линией/подсказкой и modal flight/raycast hold до нажатия; вызов исходной навигации после снятия собственной блокировки. RU/EN/TR/DE. Отчёт Docs/art/sources/guide-welcome-source-preview-2026-11-25-art4/INSTALL-2026-11-25.md. Unity/compile/Play/tests/builds не запускались.

2026-11-25 Unity LOCAL M19: SlumsHive01 получил внешний жёлтый пульсирующий контур на FirstStepPending. Не перехватывает клики; следует движению станции. Выбор станции не снимает контур; снимается после принятого dock.Begin при входе. Assets/Scripts/Cosmic/DLWFirstHiveQuestContour.cs, DLWSlumsRuntime.CreateHive, DLWMissingChildQuest station entry. Маска альфы текущего v43, preview в guide-welcome-source-preview-2026-11-25-art4; Unity/compile/Play/tests/builds не запускались.

2026-11-25 Unity LOCAL: SlumsHive01 palette derived from manualv43 into own graphite/dirty-steel/rust SVG and transparent PNG. Hive01ResourcePath now uses dlw_slums_hive_01_sector_palette_art4_v01, original retained. Geometry/pivot/motion/entry logic unchanged, tutorial outline retained. Export viewed; Unity/compile/Play/builds not run. Source Docs/art/sources/hive01-sector-palette-2026-11-25-art4/CURRENT.json.

2026-11-25 Unity LOCAL M19: над станциями сектора34 штатные действия DLWObjectActionRuntime собраны за expand/collapse. Собственные full-frame PNG SlumsStationActionsV01; доступные/активные квесты получают жёлтый контур, в свёрнутом виде подсвечен expander. Предикаты/callbacks/дистанции сохранены, другие сектора используют прежний ряд. Правило .agents/skills/dlw-station-ui/SKILL.md, master Docs/art/sources/slums-expand-actions-2026-11-25-art4/set-v01.json. Unity/compile/Play/tests/builds не запускались.

2026-11-25 Unity LOCAL M19: FirstStepPending в секторе34 блокирует ручной pointer/twin-stick/SetManualTarget и чужие NavigateTo, не останавливая штатный автопилот к SlumsHive01. Вне этого этапа обычное управление. Контур квестовой/свёрнутой actionкнопки заменён единым замкнутым nine-slice. Unity/compile/Play/tests/builds не запускались.

2026-11-25 Unity LOCAL: исправлена фактическая причина старого журнала — DynastyDistrictCatalog.SlumsScene указывал на сектор19 DLW_Slums, а оформление нужно для DLW_ShadowsQuarter/34. Теперь выбор темы по active scene сектора34, persistent runtime перепривязывает world, кэш окна при смене темы пересоздаётся. Другая тема сектора19 сохранена. Источники DLWQuestLogRuntime.cs/.SlumsSkin.cs. Статический просмотр и diff whitespace; Unity/compile/Play/tests/builds не запускались.


### 2026-11-25 — первый вход: раскрытие и стыковка
После подтверждённого учебного нажатия навигации (QuestNavigationLesson=2) и появления доступного ряда SlumsHive01 показывать обязательную подсказку кнопки expand с yellow perimeter/tether. После раскрытия переводить подсказку на enter; original callback запускает DLWStationEntryRuntime и обычный lobby. Не заменять вход прямым открытием помещения без стыковки. Пока tutorial overlay жив, исходный ряд сохраняет доступность через HasVisibleModalExcept(свойoverlay), а отдельный raycast/flight hold закрывает остальные действия. Иначе исходная кнопка скрывается собственной подсказкой. Прекратить повтор подсказки при Busy/Docked, отсутствии FirstStepPending или смене персонажа. Все тексты RU/EN/TR/DE. Основной текст HUD38, подпись23 без shrink; высота по TMP. Источники DLWObjectActionRuntime.SlumsActions.cs, DLWCollapsibleHudColumns.QuestNavigationLesson.cs, DLWMissingChildQuest.SlumsHint.cs. LOCAL, Unity/compile/Play/tests/builds не запускались.

2026-11-25 исправление по GameView: FirstStepGuidedFlight отклонял штатный StationEntryApproach waypoint, из-за чего Войти отменял стыковку. Добавлен identity-based DLWStationEntryRuntime.IsFirstHiveTutorialApproach: только active.approaching, тот же capsule, точная waypointreference и SlumsHive01/34. NavigateTo и покадровая проверка разрешают эту цель, ручной ввод/чужие маршруты остаются закрыты. Source static review/diff only; Unity/compile/Play/tests/builds не запускались.

2026-11-25 Unity LOCAL M19: утверждённое окно первого входа FirstHiveArrivalV01 заменяет blue firstStepresult. Кнопка Осмотреться на станции подтверждает прежний SaveRadaStep(-1)/50SOL и открытый dockedlobby; family/intro unchanged. RU/EN/TR/DE. Клиент принимает отдельную firstStepResetRevision для точечного replay, не broadquestResetRevision. Отчёт Docs/art/sources/first-hive-arrival-window-2026-11-25-art4/INSTALL-2026-11-25.md. Unity/compile/Play/tests/builds не запускались; live reset отражён отдельным backendreport.

2026-11-25 Unity LOCAL: пользователь выбрал и разрешил установить вариант «Сюжетная сцена» из dialogue-layout-studies. Для Рады SlumsHive01 увеличена колонка портрета37%, справа46pt реплика с TMP.Page, абзацы разбиты pageтегами в presentation, кнопки предыдущая/далее и счётчик. После чтения отдельный экран штатных ответов (CanvasGroup), callbacks/условия/награды сохранены. Длинные локализованные реплики используют реальное TMPpageCount без shrink. Новые2ключа RU/EN/TR/DE, исходник DLWRadaCinematicDialogue.cs; другие NPC не мигрировали. Source structure/whitespace only, Unity/compile/Play/tests/builds не запускались.

2026-11-25 Unity LOCAL: по новому выбору пользователя cinematicРады заменён хабом. Sidebar: компактныйportrait/name/role +Разговор/Задания/Работа. Справа прежние актуальные диалоги/списокзаданий/действия; нетпримерныхсчётчиковификтивныхквестов. При отсутствии Radaработы показан honest empty state. Cinematicкомпонент/контролы выключены, restored bodyScroll/fitter/CanvasGroups, категориясохраняетподсветку. Новые2ключаRU/EN/TR/DE; backend/прогресс/награды unchanged. Реализация DLWMissingChildQuest.RadaQuestHub.cs и .RadaMobileDialogue.cs. Source structure/whitespace checked; Unity/compile/Play/tests/builds не запускались.

## 2026-11-26 — технологические закладки Рады
Пользователь утвердил dialogue-edge-tabs-v01. LOCAL: frame резервирует16% ширины слева внутри безопасного прямоугольника, основная shell сдвинута вправо, categories вынесены изподportrait и привязаны к contactframe. Active закладка шире и перекрывает шов, inactive утоплены. Заголовок/portrait/name/role разложены в оставшемся пространстве. Собственные active/inactive/icon PNG из ручныхSVG SlumsDialogueEdgeTabsV01; локализованные labels и существующие callbacks. Жёлтая точка зависит от фактического SlumsQuestMarker, без тестовых counters. На главном разговоре убрано дублирование кнопки Задания; остаются2темы, высота ответов по их количеству. Источник Docs/art/sources/dialogue-edge-tabs-2026-11-26-art4/CURRENT.json, DLWMissingChildQuest.RadaQuestHub.cs/.RadaMobileDialogue.cs. Не глобальная миграция других NPC. Source structure/resources/whitespace проверены; Unity/compile/Play/tests/builds не запускались.

2026-11-26 M19 — Intro slums-intro переименован «Сектор34» и переведён вversion2:8встреч, actual NPC Орен/Лина вместо гильдейских лидеров, Керем/Иллар добавлены, семейные шаги сдвинуты, стабильные IDs сохранены. Unity LOCAL, Backend LIVE release sector34-intro-v2-20261126-01. Claim8:50SOL+10sector reputation once; безопасная lazy migration иversioned GET/POST не повторяют legacy выплату. Зависимости: first-hive arrival, guide selection, slums_story_quests, журнал/HUD/навигация, карточки персонала Energy/QuietDrain/Tavern/Beacon, imperial-residency progress/needs reputation/newhome gates. [Контракт и QA](quests/sector-34-introduction-v2.md). Unity/компиляция/игровые тесты/сборки не запускались, reset персонажа не делался.

2026-11-26 Unity LOCAL, M01: окно информации сектора34 получает прямую точку входа в существующую глобальную навигацию к соседу. Зависимости: DLWLocationInfoOverlay → GetRoutes → DLWImperialTransitAccess.Evaluate → CanPlanRoute(hopCount1) → BeginRoute; допуск повторно проверяется по нажатию, серверные правила не менялись. Станции/задания сохраняют прежние callbacks. Источник DLWOrbitalTransitRuntime.cs; визуал DLWSector34InformationStyle.cs. Только34; Unity/компиляция/тесты/сборки не запускались.


2026-11-26 Unity LOCAL, M19 — read-only achievement Знание сектора34 зависит от versioned rada-quest server GET (claim flag/progress>8), а не PlayerPrefs. DLWAchievementsWindow связывает итог знакомства с утверждённым лором. Проверяется активный character/session; выплаты, прогресс и backend не менялись. UI/Unity/compile/build не проверялись.


2026-11-26 Unity LOCAL, M19: отмена slums-intro отделена от reset первого полёта: introAbandoned → FirstStepPending → FirstStepGuidedFlight. Контракт: Docs/design/quests/sector-34-introduction-v2.md. Награды, журнал и docking locks сохранены; Unity не запускалась.

2026-11-26 Unity LOCAL, M07/M12 — Compact invitation Answer now forwards existing blockFor24h argument to DLWPlayerAcquaintancesRuntime.Respond; labeled decline-day path previously omitted it. No new server policy or endpoint. Existing accept/decline and character/session guards preserved. Static source review only; Unity/server interaction not run.

2026-11-26 M19 / professions / rewarded ads — «Семейный бизнес» переходит к диалоговому соглашению семьи Кель: Рада→Сэм→Ася→Рада (общая связь). Без перевозки насосного картриджа. Утверждённая награда50SOL+10репутации34+unlock negotiation; отдельный верифицированный рекламный бонус+5.0 negotiation один раз с предварительной загрузкой. [Контракт](quests/family-business-dialogue-2026-11-26.md). В реализации LOCAL; серверный релиз и проверки записываются отдельно после фактической публикации. Зависимости: versioned rada-quest, canonical character-professions, SSV verification, journal/HUD/navigation, NPC registry, fullscreen dialogue/reward template.

2026-11-26 результат: Unity LOCAL подключено; Backend LIVE family-business-negotiation-20261126-01. Диалоги RU/EN/TR/DE, отдельный reward screen,50SOL+10rep+negotiation unlock, optional verified ad+5once. Кандидатные Node7/7,syntax/health/auth PASS; registry38/17/33 PASS. Настоящий просмотр рекламы/Unity/игровое прохождение не запускались. Backendотчёт: symbiosis-backend/docs/kdn/library/decisions/family-business-negotiation-2026-11-26.md.

2026-11-26 M19 reward-choice LIVE backend family-business-reward-choice-20261126-02: prepare allowed while family reward pending13; no payout until ordinary choice or network-verified video. Client LOCAL selected flow/sounds/reset restore. CandidateNode8/8 PASS,healthOK. Yulian family resetserver9 (local8) revision2026-11-26T15:44:39.117Z; one-time ad history preserved.


2026-11-26 M19 / rewarded ads — «Семейный бизнес»: рекламный бонус расширен до +20 SOL, +5 репутации34 и +5.0 negotiation единожды; с базовой наградой всего70 SOL/+15репутации/unlock+5.0. Клиентский полноэкранный макет LOCAL, авторитетная выплата и защита повтора на сервере. [Контракт](quests/family-business-dialogue-2026-11-26.md). Unity/компиляция/игровые тесты не запускались.

2026-11-26 M19 — Полный рекламный бонус «Семейного бизнеса» опубликован LIVE: `family-business-ad-full-bonus-20261126-03`. Exact candidate Node8/8 PASS; health/database OK. UI Unity LOCAL, без запуска/сборки.


2026-11-26 M19 — «Новый дом»: после Family Business reward выбранный проводник направляет к Раде; та бесплатно дарит постоянное помещение (без аренды/списаний), сервер gift_home открывает жилой коридор через совместимый stage9 + отдельный giftflag. Новая цепочка не завершена: scope заканчивается первым входом, дальнейший ремонт не добавлен. Дверь мигает зелёным контуром до входа; реальный hit и разовая подсказка. Сохранены legacy owners/ремонт/награды. Unity LOCAL; серверный статус отдельно в контракте. [Контракт](quests/new-home-gift-opening-2026-11-26.md).

2026-11-26 M19 — Подарок жилья опубликован LIVE `family-business-home-gift-20261126-04`; бесплатный идемпотентный gift_home с физической проверкой SlumsHive01. Exact candidate10/10 PASS, health/database OK. Unity-диалоги/контур/журнал LOCAL, игровой просмотр не запускался.

2026-11-26 M19 LOCAL — Новая gift-ветка жилья: стол улучшений недоступен до определения/прохождения будущего восстановления квартиры, guard в выборе и OpenSection; legacy доступ сохранён. Стеллаж — запас металлолома для обслуживания. Силуэтные контуры не меняют склад/выплаты. Контракт: quests/new-home-gift-opening-2026-11-26.md.

2026-11-26 M19 LOCAL — Новое подаренное жильё: личная комната, гигиена и склад заблокированы; доступно только управление. Неактивные плашки с локализованной подписью, приглушённый контур, проверки plaque/double-tap/OpenSection. Старые владельцы и ангар не меняются. Разблокировка новой ветки будет определена продолжением восстановления; произвольный порог condition не введён. Unity/компиляция не запускались.

2026-11-26 M19 — Новый дом после ключа: журнал продолжен чеклистом восстановления трёх помещений и счётчиком0/3. Отметки/индивидуальный доступ получают только подтверждённые серверные флаги room restoration, осмотр не считается ремонтом. Все3 — завершение; условия и операции восстановления не придуманы, будут отдельным решением. Unity LOCAL, backend projection status отдельно в контракте.

2026-11-26 M19 / M12 / rewarded ads — Подключено восстановление трёх помещений:100лома/300сек либо мгновенно по signedSSV. Отдельная полка толькоmetal_scrap; покупка через текущую цену/стопку25/физический запас Керема, подтверждение quote; независимые flags/таймеры/3из3. Unity LOCAL, серверный статус отдельно. Контракт: quests/new-home-room-restoration-2026-11-26.md. Unity/компиляция/игровые тесты/сборки не запускались.

2026-11-26 M19/M12 — Восстановление помещений опубликовано LIVE `family-business-home-room-repair-20261126-06` (100лома/300с, мгновенно по SSV, отдельная полка, текущая торговля Керема). Exact backend tests18/18 PASS, health/database OK. UI Unity LOCAL,38ключейRU/EN/TR/DE; Unity/компиляция/Play/сборки не запускались.

2026-11-26 M19/M12/ads — Полка200, подтверждённая реклама+100 повторяемо безoverflow; ремонт100сэтойжеполки. Сохранение старогоизлишка, доступ стартовойкапсулы без activehangarship, владелец/докпо-прежнемуобязательны. ClientLOCAL50ключейRU/EN/TR/DE; серверныйрелиз/QA в new-home-room-restoration-2026-11-26.md.

2026-11-26 M19/M12/ads LIVE — `family-business-home-room-shelf-20261126-07`: cap200, реклама+100, полкаобщаясремонтом, загрузкакапсулыбезactiveShipисправлена. Focused21/21 PASS, health/database OK, unsignedSSV400. UI LOCAL50ключейRU/EN/TR/DE, Unity/сборки не запускались.

2026-11-26 M19/M12 LIVE — `family-business-home-room-status-20261126-08`: SQLтипрадиусаисправлен, установленныймодульпроверенсреальнойБД(status/globalquote/roomquote200,rollbackбезсписаний). Покупкана полке безвыборакомнаты,явноеколичество/текущийquote/складКерема/cap200. Tests23/23, room12/12; UI LOCAL56ключейx4; Unity/сборки не запускались.

2026-11-26 M19/M12 LOCAL — Запас полки отображается исходными ящиками снизу вверх (0/1/2); привязка к авторитетному снимку персонажа/сессии. Карточки показывают таймер ремонта на доступной кнопке осмотра; звук FieldRepairWork10s зациклен в помещении управления на время работ. Баланс, цены, серверный таймер 300с и вместимость не менялись. Источник: Docs/design/quests/new-home-room-restoration-2026-11-26.md. Только статическая проверка, Unity не запускалась.

2026-11-26 M19 LOCAL — Завершённое восстановление отображается в осмотре как состояние100/100 без повторных предложений ремонта. Одноразовые описания у восстановленных дверей; личная комната использует общий исчезающий заголовок и периодические контуры доступных объектов. Серверная механика износа/баланс не менялись. См. Docs/design/quests/new-home-room-restoration-2026-11-26.md. Статические проверки, без Unity.

2026-11-26 M19/M12/ads — Обслуживание восстановленных комнат: отдельная серверная прочность100/8ч (1/288с), offlinewallclock. Полный ремонт за verifiedSSV или mechanics+1лом за1прочность с общейполки. Первоначальные100лом/300с и restored/journalсохранены. UI LOCAL: состояние/таймер/запас/действия +неактивныйбудущийконтракт, RU/EN/TR/DE. Источники: DLWMissingChildQuest.HomeRoomMaintenance.cs, services/new-home-room-restoration.js, Docs/design/quests/new-home-room-restoration-2026-11-26.md. Серверныйрелиз фиксируетсяпослеQA; Unityне запускалась.

2026-11-26 M19/M12/economy — Пользователь активировал сервис Мирана: once20SOL+missingmetal, договор50SOL/UTCсутки с первымpro-rataceil и ручным продлением. Серверныеплатежи/receipts/расходполки, автоматическийуходбезautoSOL, pause/resumeпустойполки, явныйcancel. Добавленыэкономическиепроекцииhome_room_service/contract/maintenance, предметныйрасходнеподменяетсяSOL. UnityLOCALRU/EN/TR/DE; registrycheckPASS. Источники: HomeMiranService.cs, new-home-room-restoration.js, lineage-activity-log.js; полныйконтрактв Docs/design/quests/new-home-room-restoration-2026-11-26.md.

2026-11-26 M19/M12/economy LIVE10 — family-business-home-room-service-20261126-10: серверныйизнос100/8ч, selfrepair/verifiedSSV, Миран20SOL+лом, договор50SOL/UTCсутки с prorata, sharedshelfauto/pause/resume/cancel/manualrenewal, canonicalwallet+ledger+идемпотентность;47/47testsPASS, installednativeDBrollbackfixturePASS, health/databaseOK. UnityLOCAL4языка/persistedpendingpayment, компиляция/Playнепроводились. Подробностиnew-home-room-restoration-2026-11-26.md.

2026-11-26 M19/M12/economy — Добавленотдельныйscopeallroomsконтракт120SOL/UTCсутки с prorata, initialall3restoredgate и запретомналожениянаindividualcontracts. DTOhomeContract/actions home_contract_start/cancel, отдельноеокноизпульта, preservedpendingreceipts, sharedshelf+economiclogs. UnityLOCAL4языка, registryPASS; backendreleaseпроверяется. ИсточникиHomeAllRoomsContract.cs/new-home-room-restoration.js/lineage-activity-log.js; решениевnew-home-room-restoration-2026-11-26.md.

2026-11-26 M19/M12/economy LIVE11 — ОбщийдоговорМирана3комнаты120SOL/UTCсутки+prorata опубликован20:11:17UTC, doublebillingмеждуscopeblocked, existingиндивидуальные50SOLсохранены. 54/54backendPASS,installedPGrollback start/status/cancel/logsPASS, health/dbOK, realfundsuntouched. UnityLOCAL4языка/registryPASS, Unityне запускалась. Подробностиnew-home-room-restoration-2026-11-26.md.

2026-11-27 M19/M12 — Санузелпереноситканоническиеwash/shower/hygiene_full наумывальник/душ/зеркало, сохраняяprice/water/needs. Новыйgiftownerбольше не используетoldglobalwear/50%gate; проверкиinitialroomrestorationвместоlegacythreshold, не новыйdurabilitythreshold. M19: коридорныймонитороткрываетfixed-houseсписокжильцовпрофиля(status/setrevisionreceipts),неадресныйтелепорт/гражданство. UILOCAL4языка; серверQA/releaseвnew-home-room-restoration-2026-11-26.md.

2026-11-27 M19/M12 LIVE12 — home-hygiene-room-gates-20261127-12: legacyglobalwearубрануgiftownerhome_activity,initialroomrestoredgate,oldmaintenanceblockedbeforedebit,wallet503fix.41focused+16installedPGrollbackPASS, health/dbOK; договорныеroom/lineage11неизменены. UIсанузлаLOCALбезUnity.

2026-11-27 M19 LIVE13 — fixedhousehome-residentsstatus/setопубликован,11/11installedPGrollbackPASSи3/3focusedPASS,health/dbOK. Неизменяетадреса/world/имущество/SOL. M19/M12 upgradesLOCAL:новыйfullscreenВерстакпопомещениям, shelflevels200/400/600последнееuserрешение, costs50/100metal,timers600/1200сек,динамическаяёмкость/6ящиков/ledgerбезSOL. Backend14проверяется. Подробностиnew-home-room-restoration-2026-11-26.md.

2026-11-27 M19/M12/economy LIVE14 — home-shelf-upgrades-20261127-14: dynamic200/400/600capacity,50/100metal,600/1200с,userconfirmedupgrade_start,atomicreceipt/ledger/JSONBsafeidentity;25/25installedPGrollbackPASS,33room+12lineagefocusedPASS, health/dbOK. Толькоroom+lineage; residents13/imperial13сохранены. UILOCALfullscreenВерстак4раздела,6ящиков,4языкабезUnity. Подробностиnew-home-room-restoration-2026-11-26.md.


### Гигиена дома: процесс и настенный индикатор — 2026-11-27
LOCAL Unity: на правой стене санузла под вентиляцией добавлен индикатор текущего персонажа (имя, 0–100, цветная шкала). Данные только из DLWCharacterNeedsService, обновление каждые 5 секунд и после подтверждённой процедуры; смена персонажа/сессии сбрасывает старое значение. Неудачный запрос не подменяет последнее подтверждённое значение. Умывание/душ/полный уход используют отдельное окно с таймером, процентом, шкалой и серверным подтверждением результата; закрытие после завершения возвращает в санузел. При hygiene=100 объясняется, что процедура не требуется, без повторного списания. RU/EN/TR/DE. Unity/компиляция/Play не запускались.
Backend dependency: только подаренный дом использует запас outputWarehouse водного завода «Тихого стока» (thieves-guild-water-hauler-01); остальные услуги сохраняют прежний источник. Стоимость и длительности процедур не меняются: 1/2/3 воды, 12/24/35 SOL, 10/20/40 секунд. Серверная публикация и rollback QA фиксируются отдельно.


2026-11-27 — Уточнение представления потребностей подаренного дома: прежняя правая панель гигиены заменена ручным левым v9, в спальне добавлен rest gauge. Существующий needs API/ID/баланс без изменений, poll5s + confirmedneed update; отдельные PNG/живойmesh. Актуальные источники/пределы LOCAL: Docs/art/sources/home-hygiene-terminal-2026-11-27/LOCAL-INSTALL-v9.md. Нет Unity/компиляции/Play.


2026-11-27 — LOCAL effects framework: дваHUDиндикатора/списки всех8needs, сервернаяpolicy/thresholds, чистота5%eligibleRadaSOLи1%покупкиКерема, opt-inrefusalбезквестовыхsoftlocks. Verifiedinteriorcontext3улья34даёт+10safety, неclientUI/однаproximity. Детали/реальныепределы: Docs/design/character-need-effects-2026-11-27.md; NodeQA/выпускподтверждаютсяотдельно. Unity/compile/Playне запускались; forcedblackoutпокаотдельныйнеподключённыйблок.

2026-11-27 — LOCAL: эффект «Жизнь на чемоданах» связан с постоянной регистрацией персонажа. При подтверждённом отсутствии регистрации расход отдыха и гигиены повышен на 10%; остальные потребности не меняются. Владение подаренным домом без выбора жильца и временное укрытие не считаются регистрацией. Неизвестный реестр нейтрален. Источники: backend character-residence-status.js / character-need-balance.js / character-efficiency.js; клиент DLWActiveEffectsHudRuntime и GameLocalization. Проверки дополнения: 46/46 Node; Unity только статически. Сервер не опубликован: отправка пакета требует разрешения после отказа автоматической проверки SCP.

2026-11-27 — LOCAL, эффекты регистрации: Сектор 34 / выбранный жилец подаренного дома → красный «Адрес в Трущобах», без механического штрафа; Соты Империи / сектор 12 / законный персональный слот → зелёный «Надёжный адрес», −5% расхода отдыха и гигиены. Оба заменяют «Жизнь на чемоданах». Адрес из формального реестра, действует в поездках; явный выбор жильца подаренного дома приоритетен над legacy hive. Источники: character-residence-status, character-efficiency, character-need-balance; существующий comfort/privacy не изменён. Нет публикации сервера или Unity-запуска. Контракт: character-need-effects-2026-11-27.md.


## 2026-11-27 — M20: убрать вертикальные слоты HUD

По поручению пользователя вертикальные ряды быстрых слотов больше не создаются. В углах сохраняются только закреплённые действия меню и систем (индексы 0 и 7); горизонтальные ряды персонажей сверху и навыков/предметов снизу остаются прежними. Индексы 1–6 и 8–13 не имеют визуальных drop-target и не принимают новые назначения; сохранённые значения не удаляются, 36-позиционный серверный контракт не меняется. HasCameraShortcut/HasVoiceShortcut учитывают существование видимого target, чтобы скрытые старые назначения не подавляли доступ к инструментам. Центральная область TryGetFlightReadoutBounds теперь ограничивается шириной HUD и горизонтальными рядами, без прежних боковых колонок. Подвижные панели пока не реализованы: это следующий этап. Локальные исходники; Unity, компиляция, тесты, Play Mode и сборки не запускались.


## 2026-11-27 — M20 / M05: переносимый наблюдатель потребностей

В локальном клиенте добавлены `DLWNeedsHudPanel` и отдельный `DLWNeedsHudDragSource`. Из окна «Потребности» активного персонажа удержание захвата 0.45 секунды и перетаскивание размещают компактную панель food/rest/recreation/hygiene между верхними аватарами и нижними навыками. Повторное удержание перемещает панель; позиция нормализована и сохранена по персонажу локально. Панель использует подтверждённый `DLWCharacterNeedsService.Fetch`, интервал не чаще 15 секунд при видимости; не рассчитывает расход и не меняет потребности. Модальные окна/станция скрывают панель, смена session/character обнуляет старые данные и отменяет запрос. Слоты HUD, серверная схема и баланс не менялись. Образец жеста: `DLWFlightReadoutDragRuntime` (панель корабля). Описание: Unity `Docs/ui/needs-sector34-2026-11-27/HUD-MONITOR.md`. Unity, компиляция, тесты, Play Mode, сборки и развёртывание не запускались. Это локальная реализация, не подтверждённый GameView.

2026-11-27 — Backend LIVE: character-need-effects release18 (9 modules, native PostgreSQL rollback gate PASS,138 unrelated mounts preserved, health/database/schema OK). Все описанные эффекты нужд/адреса и назначенные hygiene economic callers опубликованы; BlackYang canonical projection no_fixed_residence подтверждён. Unity HUD/локализация LOCAL без запуска/компиляции. История egress block закрыта явным разрешением. Полная запись: character-need-effects-2026-11-27.md и backend docs/memory/character-need-effects-live-2026-11-27.md. Forced blackout не подключён.

2026-11-27 — Backend LIVE release19: исправлена совместимость расчёта needs с legacy dynasty_game_venue_seats без character_id. Full needs/enrichment Yulian Kartir на установленном сервере снова возвращает8показателей; постоянная регистрация дома подтверждена, slums_residence заменяет no_fixed_residence.146 иных mounts сохранены, health/database OK. Источник character-need-balance.js; backend docs/memory/character-needs-schema-compatibility-2026-11-27.md. Client LOCAL: после save регистрации force-full-world snapshot + canonical needs, понятная4язычная success подпись. UI source-only без Unity/compile/Play; ../ui/home-residence-confirmation-2026-11-27.md.


## 2026-11-27 — размер панели потребностей

Добавлен нижний правый захват: drag независимо меняет ширину и высоту с фиксированным верхним левым углом, без начального скачка от точки захвата. Минимум — 200×150 в сетке панели; максимум ограничен рабочей областью между рядами HUD. Изменение размера не запускает перенос всей панели; жест имеет отдельного владельца pointer ID. Ширина, высота и позиция сохраняются локально по активному персонажу и восстанавливаются с проверкой конечности/диапазона. Потеря фокуса, смена контекста и скрытие завершают редактирование. Серверные показатели и опрос не менялись. Проверена структура исходника; Unity/компиляция/тесты/сборки не запускались.


## Положительные эффекты — 2026-11-27, backend LIVE / клиент LOCAL
Release positive-need-effects-20261127-20: восемь положительных эффектов, плавный бонус 1–5% при 80–100/100. Питание/отдых ускоряют работу (общий предел 10%), отдых — перемещение; общение — отношения, досуг — опыт практики, комфорт — домашний отдых, безопасность — меньший расход отдыха внутри подтверждённой станции, приватность — меньший расход общения. Гигиена: скидка 0,2–1% у Керема, награда 1–5% у подходящих заданий Рады. Отрицательные пороги сохранены; blackout отсутствует. M05/M24 и связанные needs/home/social/profession интеграции используют серверные значения, без второго mood multiplier. Сектора 34/12 сохраняют проверку реального interior context.
26 живых фраз RU/EN/TR/DE; точное действие и условие снятия отдельно. Это обновление заменяет прежние LOCAL/23-flavor ограничения для данного пакета. Сервер: 14 хешей, health/database, native PG и проверка Yulian PASS, транзакции QA откатились. Клиент: source audit PASS; Unity/compile/Play/сборки не запускались. Подробности: C:/Unity Projects/symbiosis-backend/docs/memory/positive-need-bonuses-live-2026-11-27.md.

2026-11-28 M01 design recovery candidate100044 BUILDING: downloaded SVG main
GameObject metadata previously blocked Sprite subasset lookup, leaving legacy
language/menu fallback. Provider now permits only GameObject+.svg Sprite requests;
7 type cases +63 actual published language SVG metadata entries PASS in isolated
Unity. Native adaptive stability/timing patch included. Device visual verification
pending; public bundles unchanged, no Play release. Evidence:
[menu recovery](../optimization/full-content-2026-11-28/menu-design-recovery.md).

2026-11-28 M01 LOCAL next-client policy: neighbor admission requires2positive8s gains>=5%, rejects isolatedspike andzerogain; focusedJava testsPASS.100044 cleanphone download untouched, thispatchNOTshipped. See speed-followup-evidence.md underDocs/optimization/full-content-2026-11-28.
