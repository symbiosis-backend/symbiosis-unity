using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal enum DLWEnvironmentTheme
    {
        Civilian,
        Military,
        Arcane,
        Industrial,
        Biosphere,
        Resource,
        Shadow,
        Slums,
        Corrosion,
        Dynasty,
        Arena,
        Cryo,
        Caravan
    }

    internal readonly struct DLWEnvironmentThemeSpec
    {
        internal readonly string ResourcePath;
        internal readonly string SecondaryResourcePath;
        internal readonly string TertiaryResourcePath;
        internal readonly string ObjectName;
        internal readonly Vector2 PrimarySize;
        internal readonly Vector2 SecondarySize;
        internal readonly Vector2 TertiarySize;
        internal readonly Color Accent;
        internal readonly float DriftAmplitude;
        internal readonly float RotationSpeed;

        internal DLWEnvironmentThemeSpec(
            string resourcePath,
            string secondaryResourcePath,
            string tertiaryResourcePath,
            string objectName,
            Vector2 primarySize,
            Vector2 secondarySize,
            Vector2 tertiarySize,
            Color accent,
            float driftAmplitude,
            float rotationSpeed)
        {
            ResourcePath = resourcePath;
            SecondaryResourcePath = secondaryResourcePath;
            TertiaryResourcePath = tertiaryResourcePath;
            ObjectName = objectName;
            PrimarySize = primarySize;
            SecondarySize = secondarySize;
            TertiarySize = tertiarySize;
            Accent = accent;
            DriftAmplitude = driftAmplitude;
            RotationSpeed = rotationSpeed;
        }
    }

    /// <summary>
    /// Adds physical, location-specific orbital structures to every DLW space scene.
    /// DynastyLegacyWorld remains untouched because the capital planet is a special location.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DLWLocationEnvironmentBootstrap : MonoBehaviour
    {
        private const string RuntimeRootName = "DLWLocationEnvironment";
        private Scene targetScene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureForScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureForScene(scene);
        }

        private static void EnsureForScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || !scene.name.StartsWith("DLW_", StringComparison.Ordinal))
                return;
            if (scene.name == DynastyDistrictCatalog.SlumsScene ||
                scene.name == DynastyDistrictCatalog.ResourceFieldsScene ||
                scene.name == DynastyDistrictCatalog.MarketScene ||
                scene.name == DynastyDistrictCatalog.ResidentialDistrictScene ||
                scene.name == DynastyDistrictCatalog.GateScene ||
                scene.name == "DLW_GateGuard" ||
                scene.name == DynastyDistrictCatalog.CraftsmenDistrictScene ||
                scene.name == DynastyDistrictCatalog.AcademiesScene ||
                scene.name == DynastyDistrictCatalog.ImperialStorageScene)
                return;
            if (!DLWEnvironmentCatalog.TryResolve(scene.name, out _))
                return;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == RuntimeRootName || roots[i].GetComponentInChildren<DLWLocationEnvironmentBootstrap>(true) != null)
                    return;
            }

            GameObject root = new GameObject(RuntimeRootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            DLWLocationEnvironmentBootstrap bootstrap = root.AddComponent<DLWLocationEnvironmentBootstrap>();
            bootstrap.targetScene = scene;
            bootstrap.StartCoroutine(bootstrap.BuildWhenReady());
        }

        private IEnumerator BuildWhenReady()
        {
            RectTransform worldRoot = null;
            for (int frame = 0; frame < 360 && worldRoot == null; frame++)
            {
                worldRoot = FindWorldRoot(targetScene);
                if (worldRoot == null)
                    yield return null;
            }

            if (worldRoot == null || !DLWEnvironmentCatalog.TryResolve(targetScene.name, out DLWEnvironmentTheme theme))
            {
                Debug.LogWarning("[DynastyLegacy] Environment could not find WorldObjects in " + targetScene.name);
                yield break;
            }

            BuildEnvironment(worldRoot, targetScene.name, theme);
            if (targetScene.name == "DLW_ShadowsQuarter")
            {
                var tavern = worldRoot.Find("LocationStructures/DerelictHabitat_1") as RectTransform;
                RectTransform tavernUi = FindNamedRect(targetScene, "SafeArea");
                if (tavern != null && tavernUi != null)
                    tavern.gameObject.AddComponent<DLWCrewTavernRuntime>().Configure(tavern, tavernUi, worldRoot, lastLight: true);
            }
            if (targetScene.name == DynastyDistrictCatalog.ArenaScene)
                DLWGameVenueRuntime.BindBattleArena(worldRoot, FindNamedRect(targetScene, "SafeArea"),
                    worldRoot.Find("LocationStructures/OrbitalArena_1") as RectTransform);
            if (targetScene.name == "DLW_Farmlands")
            {
                RectTransform safeArea = FindNamedRect(targetScene, "SafeArea");
                RectTransform medicinalStation = FindNamedRect(targetScene,
                    "FarmlandsStation_02_MedicinalCrops");
                RectTransform archiveProcessor = FindNamedRect(targetScene,
                    "FarmlandsStation_04_ArchiveProcessor");
                DLWProfessionDutyRuntime.Create(medicinalStation, safeArea, worldRoot,
                    "medicine", "МЕДИЦИНА",
                    "Практика подтверждается только завершённой серверной подготовкой лекарственного сырья; это не заменяет клиническое лечение.");
                DLWProfessionDutyRuntime.Create(archiveProcessor, safeArea, worldRoot,
                    "environment", "ЖИЗНЕОБЕСПЕЧЕНИЕ",
                    "Практика подтверждается только фактической сдачей полной многокомпонентной партии биомассы в Житницу.");
                DLWFarmlandsProcessorController processorController = null;
                GameObject[] roots = targetScene.GetRootGameObjects();
                for (int i = 0; i < roots.Length && processorController == null; i++)
                    processorController = roots[i].GetComponentInChildren<DLWFarmlandsProcessorController>(true);
                if (processorController == null)
                    gameObject.AddComponent<DLWFarmlandsProcessorController>();
            }
            DLWPlayerCapsuleController capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (capsule != null)
            {
                capsule.transform.SetAsLastSibling();
                capsule.RefreshObstacles();
            }
        }

        private static RectTransform FindWorldRoot(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                RectTransform[] rects = roots[i].GetComponentsInChildren<RectTransform>(true);
                for (int j = 0; j < rects.Length; j++)
                {
                    if (rects[j].name == "WorldObjects")
                        return rects[j];
                }
            }
            return null;
        }

        private static RectTransform FindNamedRect(Scene scene, string objectName)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                RectTransform[] rects = roots[i].GetComponentsInChildren<RectTransform>(true);
                for (int j = 0; j < rects.Length; j++)
                    if (rects[j].name == objectName) return rects[j];
            }
            return null;
        }

        private static void BuildEnvironment(RectTransform worldRoot, string sceneName, DLWEnvironmentTheme theme)
        {
            DLWEnvironmentThemeSpec spec = DLWEnvironmentCatalog.GetSpec(theme);
            bool isFarmlands = sceneName == "DLW_Farmlands";
            string[] resourcePaths = isFarmlands
                ? new[]
                {
                    "DynastyLegacy/dlw_farmlands_food_station_v1",
                    "DynastyLegacy/dlw_farmlands_medicinal_station_v1",
                    "DynastyLegacy/dlw_farmlands_technical_station_v1",
                    "DynastyLegacy/dlw_env_biosphere_seed_vault_v4"
                }
                : new[] { spec.ResourcePath, spec.SecondaryResourcePath, spec.TertiaryResourcePath };
            Sprite[] sprites = new Sprite[resourcePaths.Length];
            for (int i = 0; i < resourcePaths.Length; i++)
                sprites[i] = global::DownloadedResources.Load<Sprite>(resourcePaths[i]);
            for (int i = 0; i < sprites.Length; i++)
            {
                if (sprites[i] == null)
                {
                    Debug.LogError("[DynastyLegacy] Environment sprite is missing: " + resourcePaths[i]);
                    return;
                }
            }

            RectTransform environmentRoot = new GameObject("LocationStructures", typeof(RectTransform)).GetComponent<RectTransform>();
            environmentRoot.SetParent(worldRoot, false);
            environmentRoot.anchorMin = new Vector2(0.5f, 0.5f);
            environmentRoot.anchorMax = new Vector2(0.5f, 0.5f);
            environmentRoot.pivot = new Vector2(0.5f, 0.5f);
            environmentRoot.anchoredPosition = Vector2.zero;
            environmentRoot.sizeDelta = DLWOrbitalSceneLayout.WorldHalfSize * 2f;
            environmentRoot.SetSiblingIndex(Mathf.Min(1, worldRoot.childCount - 1));

            int seed = StableHash(sceneName);
            Vector2[] positions = SelectLayout(seed, theme, sceneName);
            bool createAura = !isFarmlands;
            float driftMultiplier = isFarmlands ? 3f : 1f;
            float rotationSpeed = isFarmlands ? 0.22f : spec.RotationSpeed;
            int count = sprites.Length;
            Vector2[] farmlandsSizes =
            {
                new Vector2(1000f, 1000f),
                new Vector2(1000f, 1000f),
                new Vector2(1000f, 1000f),
                spec.TertiarySize
            };
            float[] farmlandsScales = { 1.88f, 1.82f, 1.84f, 1.72f };
            string[] farmlandsNames =
            {
                "FarmlandsStation_01_FoodCrops",
                "FarmlandsStation_02_MedicinalCrops",
                "FarmlandsStation_03_TechnicalCrops",
                "FarmlandsStation_04_ArchiveProcessor"
            };
            for (int i = 0; i < count; i++)
            {
                Vector2 baseSize = isFarmlands
                    ? farmlandsSizes[i]
                    : i == 0 ? spec.PrimarySize : i == 1 ? spec.SecondarySize : spec.TertiarySize;
                float scale = isFarmlands
                    ? farmlandsScales[i]
                    : i == 0 ? 1f : 0.62f + Mathf.Repeat(seed * 0.00017f + i * 0.19f, 0.16f);
                float angle = isFarmlands ? 0f : Mathf.Repeat(seed * 0.013f + i * 113f, 360f);
                bool mirrored = !isFarmlands && ((seed >> (i + 2)) & 1) != 0;
                string objectName = isFarmlands ? farmlandsNames[i] : spec.ObjectName;
                CreateStructure(environmentRoot, sprites[i], baseSize, spec, objectName, positions[i], scale, angle,
                    mirrored, createAura, driftMultiplier,
                    isFarmlands && (i & 1) != 0 ? -rotationSpeed : rotationSpeed,
                    seed, i, isFarmlands ? 0.44f : 0.34f, isFarmlands);
            }
        }

        private static void CreateStructure(
            RectTransform parent,
            Sprite sprite,
            Vector2 baseSize,
            DLWEnvironmentThemeSpec spec,
            string objectName,
            Vector2 position,
            float scale,
            float angle,
            bool mirrored,
            bool createAura,
            float driftMultiplier,
            float rotationSpeed,
            int seed,
            int index,
            float collisionCoverage,
            bool fullOrbitalDrift)
        {
            string runtimeName = objectName.StartsWith("FarmlandsStation_", StringComparison.Ordinal)
                ? objectName
                : objectName + "_" + (index + 1);
            bool slumsScene = parent.gameObject.scene.name == "DLW_ShadowsQuarter";
            if (slumsScene &&
                DLWDeveloperObjectTransformRegistry.TryGet("34", runtimeName, out Vector3 saved))
            {
                position = new Vector2(saved.x, saved.y);
                angle = saved.z;
            }
            if (slumsScene && runtimeName == DLWMissingChildQuest.PersonalHangarStationId)
            {
                Sprite airlock = DLWPersonalAirlockExteriorArt.LoadFallbackSprite();
                if (airlock != null)
                {
                    sprite = airlock;
                    baseSize = new Vector2(670f, 447f);
                    scale = 1f;
                    mirrored = false;
                }
            }
            GameObject rootObject = new GameObject(runtimeName, typeof(RectTransform));
            RectTransform root = rootObject.GetComponent<RectTransform>();
            if (objectName == "DerelictHabitat" && slumsScene)
            {
                string title = index == 0 ? DLWCrewTavernRuntime.LastLightTitle : index == 1 ? GameLocalization.Text("dlw.slums.info.airlock") : GameLocalization.Text("dlw.slums.info.beacon");
                string lore = index == 0
                    ? DLWCrewTavernRuntime.LastLightLore
                    : index == 1
                    ? GameLocalization.Text("dlw.slums.info.airlock_lore")
                    : GameLocalization.Text("dlw.slums.info.beacon_lore");
                DLWNavigationTarget.Attach(root, title, 650f, lore);
            }
            root.SetParent(parent, false);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = position;
            root.sizeDelta = baseSize * scale;
            root.localRotation = Quaternion.Euler(0f, 0f, angle);
            root.localScale = new Vector3(mirrored ? -1f : 1f, 1f, 1f);

            // Selected arena art only; retain generated transforms, drift and sibling arenas.
            if (parent.gameObject.scene.name == "DLW_Arena" && runtimeName == "OrbitalArena_1")
                sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_orbital_arena_1_v14") ?? sprite;

            if (createAura && !slumsScene)
            {
                Image aura = CreateLayer(root, "EnergyAura", sprite, baseSize * scale * 1.08f);
                Color auraColor = spec.Accent;
                auraColor.a = 0.11f;
                aura.color = auraColor;
            }

            Image body = CreateLayer(root, "StructureBody", sprite, baseSize * scale);
            body.color = Color.Lerp(Color.white, spec.Accent, index == 0 ? 0.025f : 0.08f);
            if (runtimeName == DLWFoodCropsStationV10Art.StationId)
                DLWFoodCropsStationV10Art.Apply(root, body);
            if (runtimeName == DLWTechnicalCropsStationV03Art.StationId)
                DLWTechnicalCropsStationV03Art.Apply(root, body);
            if (runtimeName == DLWMedicinalCropsStationV09Art.StationId)
                DLWMedicinalCropsStationV09Art.Apply(root, body);
            if (runtimeName == DLWGranaryStationV10Art.StationId)
                DLWGranaryStationV10Art.Apply(root, body);
            if (slumsScene && runtimeName == DLWLastLightExteriorArt.StationId)
                DLWLastLightExteriorArt.Apply(root, body);
            if (slumsScene && runtimeName == DLWMissingChildQuest.BlindBeaconStationId)
                DLWBlindBeaconExteriorArt.Apply(root, body);
            if (slumsScene && runtimeName == DLWMissingChildQuest.PersonalHangarStationId)
                DLWPersonalAirlockExteriorArt.Apply(body);

            DLWOrbitalObstacle obstacle = rootObject.AddComponent<DLWOrbitalObstacle>();
            if (slumsScene && runtimeName == DLWMissingChildQuest.BlindBeaconStationId)
            {
                Vector2 size = root.sizeDelta;
                obstacle.Configure(new Vector2(-size.x * 0.09f, 0f), new Vector2(size.x * 0.30f, size.y * 0.43f));
                rootObject.AddComponent<DLWOrbitalObstacle>().Configure(
                    new Vector2(size.x * 0.34f, size.y * 0.16f), new Vector2(size.x * 0.14f, size.y * 0.075f));
                rootObject.AddComponent<DLWOrbitalObstacle>().Configure(
                    new Vector2(size.x * 0.34f, -size.y * 0.18f), new Vector2(size.x * 0.14f, size.y * 0.075f));
            }
            else
            {
                obstacle.Configure(Vector2.zero, new Vector2(root.sizeDelta.x * collisionCoverage, root.sizeDelta.y * collisionCoverage));
            }

            DLWEnvironmentDrift drift = rootObject.AddComponent<DLWEnvironmentDrift>();
            float genericAmplitude = spec.DriftAmplitude * driftMultiplier * (0.75f + index * 0.14f);
            Vector2 movementAmplitude = fullOrbitalDrift
                ? root.sizeDelta * 0.15f
                : new Vector2(genericAmplitude, genericAmplitude * 0.48f);
            drift.Configure(
                position,
                movementAmplitude,
                0.07f + Mathf.Repeat(seed * 0.00031f + index * 0.031f, 0.055f),
                seed * 0.007f + index * 1.83f,
                rotationSpeed * (mirrored ? -1f : 1f),
                fullOrbitalDrift);
        }

        private static Image CreateLayer(RectTransform parent, string name, Sprite sprite, Vector2 size)
        {
            GameObject layerObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform layer = layerObject.GetComponent<RectTransform>();
            layer.SetParent(parent, false);
            layer.anchorMin = new Vector2(0.5f, 0.5f);
            layer.anchorMax = new Vector2(0.5f, 0.5f);
            layer.pivot = new Vector2(0.5f, 0.5f);
            layer.anchoredPosition = Vector2.zero;
            layer.sizeDelta = size;
            Image image = layerObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static Vector2[] SelectLayout(int seed, DLWEnvironmentTheme theme, string sceneName)
        {
            Vector2[][] layouts =
            {
                new[] { new Vector2(-3000f, 1380f), new Vector2(350f, -1780f), new Vector2(3260f, 980f) },
                new[] { new Vector2(-3360f, -1050f), new Vector2(-120f, 1740f), new Vector2(3300f, -980f) },
                new[] { new Vector2(-2760f, 1780f), new Vector2(-2700f, -1480f), new Vector2(3050f, 250f) },
                new[] { new Vector2(-3500f, 360f), new Vector2(120f, -1840f), new Vector2(3350f, 1480f) }
            };

            int index = Mathf.Abs(seed) % layouts.Length;
            Vector2[] selected = layouts[index];
            if (sceneName == "DLW_Farmlands")
                return new[]
                {
                    new Vector2(-3500f, 1650f),
                    new Vector2(3500f, 1650f),
                    new Vector2(0f, -2050f),
                    new Vector2(0f, 250f)
                };
            if (theme == DLWEnvironmentTheme.Arena)
                return new[] { Vector2.zero, selected[1], selected[2] };
            if (theme == DLWEnvironmentTheme.Slums)
                return new[] { new Vector2(-185.96118f, -1157.0015f), new Vector2(2050f, -1880f),
                    new Vector2(-3122.2139f, -1123.6465f) };
            if (theme == DLWEnvironmentTheme.Military)
                return new[] { new Vector2(-3150f, 1200f), new Vector2(3150f, 1200f), Vector2.zero };
            return selected;
        }

        private static int StableHash(string value)
        {
            unchecked
            {
                int hash = 23;
                for (int i = 0; i < value.Length; i++)
                    hash = hash * 31 + value[i];
                return hash == int.MinValue ? 0 : hash;
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWEnvironmentDrift : MonoBehaviour
    {
        // Infrastructure is stationary in every sector. Keep the existing setup API
        // and canonical origin for saved transforms and multi-step editor undo.
        private RectTransform rect;
        private Vector2 origin;

        private void Awake() => CaptureOrigin();

        private void CaptureOrigin()
        {
            rect = transform as RectTransform;
            origin = rect != null ? rect.anchoredPosition : Vector2.zero;
            enabled = false;
        }

        internal void Configure(Vector2 movementOrigin, float movementAmplitude, float movementSpeed,
            float movementPhase, float degreesPerSecond) => Rebase(movementOrigin);

        internal void Configure(Vector2 movementOrigin, Vector2 movementAmplitude, float movementSpeed,
            float movementPhase, float degreesPerSecond, bool inertialSmoothing = false) => Rebase(movementOrigin);

        internal Vector2 MovementOrigin => origin;

        internal void Rebase(Vector2 newOrigin)
        {
            if (rect == null) rect = transform as RectTransform;
            origin = newOrigin;
            if (rect != null) rect.anchoredPosition = newOrigin;
            enabled = false;
        }
    }

    internal static class DLWEnvironmentCatalog
    {
        internal static bool TryResolve(string sceneName, out DLWEnvironmentTheme theme)
        {
            switch (sceneName)
            {
                case "DLW_ImperialPalace":
                    // The central sector stays empty until the dedicated Imperial Citadel asset is built.
                    theme = default;
                    return false;

                case DynastyDistrictCatalog.WastelandScene:
                    // Пустошь uses its dedicated K-0 Zero Ulcer composition. Generic scenery would
                    // weaken the quarantine-space silhouette and interfere with future enemy waves.
                    theme = default;
                    return false;

                case DynastyDistrictCatalog.MilitaryDistrictScene:
                    // Sector 4 is reserved for military shipbuilding; keep generic stations out.
                    theme = default;
                    return false;

                case DynastyDistrictCatalog.AntNestScene:
                    // Sector 36 installs its own Shadow and Meridian structures.
                    theme = default;
                    return false;

                case DynastyDistrictCatalog.PrisonScene:
                    // №29 has a dedicated central orbital prison station.
                    theme = default;
                    return false;

                case "DLW_CityHospital":
                    // Sector 26 is the Imperial Techforge now. Its dedicated production cluster
                    // replaces the three generic civilian structures; shared transition rings
                    // and navigation are still installed by the district scene layout.
                    theme = default;
                    return false;

                case DynastyDistrictCatalog.EngineeringSectorScene:
                    // Sector 35 is a clean expansion contour. Its central local teleport
                    // platform is the only structure until dedicated production is placed.
                    theme = default;
                    return false;

                case DynastyDistrictCatalog.SolarCrownScene:
                    // The user requested a clean sector shell: background, capsule and transit only.
                    theme = default;
                    return false;

                case "DLW_ResidentialDistrict":
                case "DLW_RichQuarter":
                case "DLW_CapitalCenter":
                case "DLW_TreasuryMint":
                    theme = DLWEnvironmentTheme.Civilian;
                    return true;

                case "DLW_Gate":
                case "DLW_GateGuard":
                case "DLW_MilitaryInfirmary":
                case "DLW_MercenaryGuild":
                case "DLW_ImperialGarrison":
                case "DLW_ImperialWall":
                    theme = DLWEnvironmentTheme.Military;
                    return true;

                case "DLW_LibraryMagicHouse":
                    // Sector 2 has its own unique Archive of Knowledge station.
                    theme = default;
                    return false;

                case "DLW_Academies":
                    // Sector 8 has three dedicated academy stations. Keep the shared arcane
                    // scenery out of this scene so no decorative structures duplicate them.
                    theme = default;
                    return false;

                case "DLW_SacredQuarter":
                case "DLW_AlchemyQuarter":
                case "DLW_Temple":
                case "DLW_DoctorsGuild":
                case "DLW_AlchemistsGuild":
                    theme = DLWEnvironmentTheme.Arcane;
                    return true;

                case "DLW_CraftsmenDistrict":
                case "DLW_CraftsmenGuild":
                case "DLW_Docks":
                case "DLW_SailorsGuild":
                    theme = DLWEnvironmentTheme.Industrial;
                    return true;

                case "DLW_Stables":
                    // №20 временно оставлен чистым: только космический фон, капсула и
                    // транспортные кольца до сборки отдельной композиции космопорта.
                    theme = default;
                    return false;

                case "DLW_ImperialStorage":
                    // №3 has a dedicated large-world storage layout and logistics traffic.
                    theme = default;
                    return false;

                case "DLW_Market":
                case "DLW_MerchantsGuild":
                case "DLW_Caravanserai":
                    theme = DLWEnvironmentTheme.Caravan;
                    return true;

                case "DLW_RecreationZone":
                    // №13/30 has a dedicated White Circle layout: Cathedral and Inquisition Chamber.
                    theme = default;
                    return false;

                case "DLW_Baths":
                case "DLW_HerbFields":
                case "DLW_HerbalistsGuild":
                case "DLW_Farmlands":
                case "DLW_FarmersGuild":
                    theme = DLWEnvironmentTheme.Biosphere;
                    return true;

                case "DLW_Slums":
                case "DLW_ResourceFields":
                case "DLW_MinersGuild":
                    theme = DLWEnvironmentTheme.Resource;
                    return true;

                case "DLW_SpyGuild":
                case "DLW_ThievesGuild":
                    theme = DLWEnvironmentTheme.Shadow;
                    return true;

                case "DLW_ShadowsQuarter":
                    theme = DLWEnvironmentTheme.Slums;
                    return true;

                case "DLW_CorrosionFront":
                    theme = DLWEnvironmentTheme.Corrosion;
                    return true;

                case "DLW_DynastyQuarter":
                case "DLW_ChronicleArchive":
                    theme = DLWEnvironmentTheme.Dynasty;
                    return true;

                case "DLW_Arena":
                    theme = DLWEnvironmentTheme.Arena;
                    return true;

                case "DLW_Vineyards":
                    // №31 has a dedicated runtime: resource state, mining, service traffic and bespoke obstacles.
                    // The generic environment would duplicate its tanker, harvester and reservoir sprites.
                    theme = default;
                    return false;

                default:
                    theme = DLWEnvironmentTheme.Industrial;
                    return sceneName.StartsWith("DLW_", StringComparison.Ordinal);
            }
        }

        internal static DLWEnvironmentThemeSpec GetSpec(DLWEnvironmentTheme theme)
        {
            switch (theme)
            {
                case DLWEnvironmentTheme.Civilian:
                    return new DLWEnvironmentThemeSpec("DynastyLegacy/dlw_env_civilian_habitat_v1", "DynastyLegacy/dlw_env_civilian_residential_v2", "DynastyLegacy/dlw_env_civilian_communal_plaza_v3", "CivilianHabitat", new Vector2(1040f, 950f), new Vector2(980f, 980f), new Vector2(1000f, 1000f), new Color(1f, 0.7f, 0.2f, 1f), 20f, 0.018f);
                case DLWEnvironmentTheme.Military:
                    return new DLWEnvironmentThemeSpec("DynastyLegacy/dlw_env_military_bastion_v1", "DynastyLegacy/dlw_env_military_patrol_dock_v2", "DynastyLegacy/dlw_env_military_interceptor_hangar_v3", "DefenseBastion", new Vector2(940f, 870f), new Vector2(720f, 1120f), new Vector2(1040f, 960f), new Color(0.2f, 0.82f, 1f, 1f), 13f, 0.01f);
                case DLWEnvironmentTheme.Arcane:
                    return new DLWEnvironmentThemeSpec("DynastyLegacy/dlw_env_arcane_academy_v1", "DynastyLegacy/dlw_env_arcane_temple_v2", "DynastyLegacy/dlw_env_arcane_alchemical_observatory_v3", "ArcaneStation", new Vector2(900f, 830f), new Vector2(920f, 920f), new Vector2(1000f, 950f), new Color(0.66f, 0.35f, 1f, 1f), 24f, 0.026f);
                case DLWEnvironmentTheme.Industrial:
                    return new DLWEnvironmentThemeSpec("DynastyLegacy/dlw_env_industrial_shipyard_v1", "DynastyLegacy/dlw_env_industrial_depot_v2", "DynastyLegacy/dlw_env_industrial_salvage_foundry_v3", "IndustrialPlatform", new Vector2(1160f, 775f), new Vector2(1080f, 720f), new Vector2(1180f, 790f), new Color(0.95f, 0.55f, 0.18f, 1f), 16f, 0.006f);
                case DLWEnvironmentTheme.Biosphere:
                    return new DLWEnvironmentThemeSpec("DynastyLegacy/dlw_env_biosphere_gardens_v1", "DynastyLegacy/dlw_env_biosphere_farm_v2", "DynastyLegacy/dlw_env_biosphere_seed_vault_v3", "BiosphereGarden", new Vector2(930f, 975f), new Vector2(940f, 940f), new Vector2(1000f, 930f), new Color(0.3f, 0.92f, 0.58f, 1f), 20f, 0.013f);
                case DLWEnvironmentTheme.Resource:
                    return new DLWEnvironmentThemeSpec("DynastyLegacy/dlw_env_resource_extractor_v1", "DynastyLegacy/dlw_env_resource_refinery_v2", "DynastyLegacy/dlw_env_resource_asteroid_rig_v3", "ResourceExtractor", new Vector2(1160f, 775f), new Vector2(980f, 900f), new Vector2(1000f, 1000f), new Color(0.9f, 0.58f, 0.18f, 1f), 12f, 0.007f);
                case DLWEnvironmentTheme.Shadow:
                    return new DLWEnvironmentThemeSpec("DynastyLegacy/dlw_env_shadow_listener_v1", "DynastyLegacy/dlw_env_shadow_smuggler_dock_v2", "DynastyLegacy/dlw_env_shadow_intelligence_relay_v3", "HiddenListeningStation", new Vector2(875f, 960f), new Vector2(1100f, 740f), new Vector2(1160f, 770f), new Color(0.75f, 0.2f, 0.82f, 1f), 27f, 0.021f);
                case DLWEnvironmentTheme.Slums:
                    return new DLWEnvironmentThemeSpec("DynastyLegacy/dlw_env_slums_derelict_v1", "DynastyLegacy/dlw_env_slums_shelter_v2", "DynastyLegacy/dlw_blind_beacon_station_top_v3", "DerelictHabitat", new Vector2(1200f, 800f), new Vector2(650f, 1050f), new Vector2(1180f, 785f), new Color(0.9f, 0.36f, 0.18f, 1f), 32f, 0.014f);
                case DLWEnvironmentTheme.Corrosion:
                    return new DLWEnvironmentThemeSpec("DynastyLegacy/dlw_env_corrosion_ruin_v1", "DynastyLegacy/dlw_env_corrosion_swarm_v2", "DynastyLegacy/dlw_env_corrosion_monolith_v3", "CorrosionRuin", new Vector2(1200f, 800f), new Vector2(900f, 900f), new Vector2(1000f, 940f), new Color(0.95f, 0.12f, 0.2f, 1f), 42f, 0.033f);
                case DLWEnvironmentTheme.Dynasty:
                    return new DLWEnvironmentThemeSpec("DynastyLegacy/dlw_env_dynasty_sanctuary_v1", "DynastyLegacy/dlw_env_dynasty_archive_v2", "DynastyLegacy/dlw_env_dynasty_memorial_garden_v3", "DynastySanctuary", new Vector2(930f, 975f), new Vector2(1000f, 850f), new Vector2(930f, 1000f), new Color(1f, 0.7f, 0.16f, 1f), 18f, 0.012f);
                case DLWEnvironmentTheme.Arena:
                    return new DLWEnvironmentThemeSpec("DynastyLegacy/dlw_env_arena_leisure_v1", "DynastyLegacy/dlw_env_arena_training_v2", "DynastyLegacy/dlw_env_arena_zero_g_v3", "OrbitalArena", new Vector2(1160f, 775f), new Vector2(900f, 900f), new Vector2(1160f, 775f), new Color(1f, 0.55f, 0.16f, 1f), 15f, 0.006f);
                case DLWEnvironmentTheme.Cryo:
                    return new DLWEnvironmentThemeSpec("DynastyLegacy/dlw_env_cryo_reservoir_v1", "DynastyLegacy/dlw_env_cryo_tanker_v2", "DynastyLegacy/dlw_env_cryo_ice_harvester_v3", "CryoReservoir", new Vector2(930f, 975f), new Vector2(1160f, 650f), new Vector2(1160f, 775f), new Color(0.35f, 0.82f, 1f, 1f), 17f, 0.009f);
                case DLWEnvironmentTheme.Caravan:
                    return new DLWEnvironmentThemeSpec("DynastyLegacy/dlw_env_caravan_hub_v1", "DynastyLegacy/dlw_env_caravan_customs_v2", "DynastyLegacy/dlw_env_caravan_auction_platform_v3", "CaravanCargoHub", new Vector2(1160f, 775f), new Vector2(950f, 850f), new Vector2(1160f, 775f), new Color(0.95f, 0.62f, 0.24f, 1f), 22f, 0.008f);
                default:
                    throw new ArgumentOutOfRangeException(nameof(theme), theme, null);
            }
        }
    }
}
