using MahjongGame.Cosmic;
using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame
{
    // Shared presentation only. A session clock keeps the cosmos continuous across entry pages.
    internal sealed class DLWEntryCosmosV26 : MonoBehaviour
    {
        private const string Folder = "DynastyLegacy/FirstPageV08/";
        private const float CompactScale = .38f;
        private static readonly List<DLWEntryCosmosV26> drivers = new List<DLWEntryCosmosV26>();
        private static float epoch = -1;
        private static float compactProgress;
        private static float constructionProgress;
        private static float formSceneProgress;
        private static float mainMenuProgress;
        private UnityEngine.UI.Image upgradedHull, upgradedWindows;
        private readonly RectTransform[] newPods = new RectTransform[4];
        private readonly RectTransform[] newMounts = new RectTransform[4];
        private readonly RectTransform[,] newJaws = new RectTransform[4,2];
        private readonly RectTransform[] newRails = new RectTransform[4];
        private readonly UnityEngine.UI.Image[] newLights = new UnityEngine.UI.Image[4];
        internal static void SetMainMenuProgress(float value)
        {
            mainMenuProgress = Mathf.Clamp01(value);
            for (int i = drivers.Count - 1; i >= 0; i--)
                if (drivers[i] != null) drivers[i].ApplyLayout();
        }
        internal static float FormSceneProgress => formSceneProgress;
        internal static float BrandingVisibility => 1f - Smooth((formSceneProgress - .12f) / .55f);
        internal static void ApplyBrandingDeparture(RectTransform stage, float unit)
        {
            float departure = 1f - BrandingVisibility;
            float scale = Mathf.Lerp(1f, .92f, departure);
            Vector2 logoCenter = new Vector2(147f - 750f, 360f - 102f) * unit;
            stage.localScale = Vector3.one * scale;
            stage.anchoredPosition += (1f - scale) * logoCenter + new Vector2(0f, 14f * unit * departure);
        }
        private DLWVectorStationGraphic axialModules, axialSeats;
        private bool growingStation;
        private readonly DLWVectorStationGraphic[] growingModules = new DLWVectorStationGraphic[3];
        private DLWVectorStationGraphic coreLight, firstWindows, secondWindows;
        private RectTransform root, far, near, station, tilt, compression, rotor;
        internal RectTransform Root => root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSessionState()
        {
            epoch = -1;
            compactProgress = 0;
            constructionProgress = 0;
            formSceneProgress = 0;
            mainMenuProgress = 0;
            drivers.Clear();
        }

        // Shared entry-page state. Call every transition frame; newly attached pages use the retained value.
        internal static void SetCompactProgress(float value)
        {
            compactProgress = Mathf.Clamp01(value);
            for (int i = drivers.Count - 1; i >= 0; i--)
            {
                var driver = drivers[i];
                if (driver == null)
                {
                    drivers.RemoveAt(i);
                    continue;
                }
                driver.ApplyLayout();
            }
        }

        internal static void SetFormSceneProgress(float value)
        {
            formSceneProgress = Mathf.Clamp01(value);
            for (int i = drivers.Count - 1; i >= 0; i--)
            {
                if (drivers[i] == null) { drivers.RemoveAt(i); continue; }
                drivers[i].ApplyLayout();
            }
        }

        internal static void SetConstructionProgress(float value)
        {
            constructionProgress = Mathf.Clamp(value, 0f, 2f);
            for (int i = drivers.Count - 1; i >= 0; i--)
            {
                if (drivers[i] == null) { drivers.RemoveAt(i); continue; }
                drivers[i].ApplyLayout();
            }
        }

        internal static DLWEntryCosmosV26 Attach(RectTransform owner, Material material)
        {
            var root = new GameObject("SharedEntryCosmosV26", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(owner, false);
            var driver = root.gameObject.AddComponent<DLWEntryCosmosV26>();
            driver.root = root;
            if (epoch < 0 || epoch > Time.unscaledTime) epoch = Time.unscaledTime;
            driver.Art(root, "Space", "v22-space", material);
            driver.far = driver.Art(root, "Far", "v22-far", material);
            driver.near = driver.Art(root, "Near", "v22-near", material);
            driver.station = Rect(root, "Station");
            Sprite hull = global::DownloadedResources.Load<Sprite>(Folder + "v33-station-hull");
            Sprite light = global::DownloadedResources.Load<Sprite>(Folder + "v32-station-light");
            driver.growingStation = hull != null && light != null;
            if (driver.growingStation)
            {
                string[] names = { "upper", "middle", "lower" };
                for (int i = 0; i < names.Length; i++)
                {
                    RectTransform module = driver.Art(driver.station, "GrowingModule_" + names[i],
                        "v33-station-pair-" + names[i], material);
                    driver.growingModules[i] = module.GetComponent<DLWVectorStationGraphic>();
                }
                driver.axialModules = driver.Art(driver.station, "ThirdStageAxialModules", "v34-station-axial", material)
                    .GetComponent<DLWVectorStationGraphic>();
                driver.Art(driver.station, "SeedHull", "v33-station-hull", material);
                driver.firstWindows = driver.Art(driver.station, "FirstStageWindows", "v33-station-windows-first", material)
                    .GetComponent<DLWVectorStationGraphic>();
                driver.secondWindows = driver.Art(driver.station, "SecondStageWindows", "v33-station-windows-second", material)
                    .GetComponent<DLWVectorStationGraphic>();
                driver.axialSeats = driver.Art(driver.station, "ThirdStageNeckSeats", "v34-station-seats", material)
                    .GetComponent<DLWVectorStationGraphic>();
                driver.BuildFourthStage();
                driver.coreLight = driver.Art(driver.station, "LivingCoreLight", "v32-station-light", material)
                    .GetComponent<DLWVectorStationGraphic>();
            }
            else
            {
                driver.station.anchorMin = Vector2.zero;
                driver.station.anchorMax = Vector2.one;
                driver.station.offsetMin = driver.station.offsetMax = Vector2.zero;
                // Authored coordinates are measured from the top-left of the 1280x720 composition.
                driver.station.pivot = new Vector2(925f / 1280f, 1f - 272f / 720f);
                driver.tilt = Rect(driver.station, "StationTilt");
                driver.tilt.localRotation = Quaternion.Euler(0,0,19);
                driver.compression = Rect(driver.tilt, "Compression");
                driver.compression.sizeDelta = new Vector2(800,800);
                driver.compression.localScale = new Vector3(.84f,.84f*.78f,1);
                driver.rotor = driver.Art(driver.compression, "Rotor", "v22-rotor", material);
                driver.Art(driver.station, "Core", "v22-fixed", material);
            }
            driver.Art(root, "Shading", "v25-fullscreen-shading", material);
            driver.LateUpdate();
            return driver;
        }

        private void BuildFourthStage()
        {
            var hullRect = Rect(station, "FourthStageHull");
            hullRect.sizeDelta = new Vector2(800,800);
            upgradedHull = hullRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            upgradedHull.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/PostLoginV01/core-unlit");
            upgradedHull.raycastTarget = false;
            var windowsRect = Rect(station, "FourthStageWindows");
            windowsRect.sizeDelta = new Vector2(800,800);
            upgradedWindows = windowsRect.gameObject.AddComponent<UnityEngine.UI.Image>();
            upgradedWindows.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/PostLoginV01/core-lit");
            upgradedWindows.raycastTarget = false;
            for (int i = 0; i < 4; i++)
            {
                var axis = Rect(station, "FourthStageAxis" + i);
                axis.sizeDelta = new Vector2(800, 800);
                axis.localRotation = Quaternion.Euler(0, 0, 45 + 90 * i);
                newRails[i] = Solid(axis, "TelescopicRail", new Color32(32,52,62,255));
                newPods[i] = Rect(axis, "ExpandingCassette");
                newPods[i].sizeDelta = new Vector2(120,100);
                var pod = newPods[i].gameObject.AddComponent<UnityEngine.UI.Image>();
                pod.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/PostLoginV01/pod-0");
                pod.raycastTarget = false;
                var lit = Rect(newPods[i], "WindowsLit");
                lit.sizeDelta = new Vector2(120,100);
                newLights[i] = lit.gameObject.AddComponent<UnityEngine.UI.Image>();
                newLights[i].sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/PostLoginV01/pod-lit-0");
                newLights[i].raycastTarget = false;
                newMounts[i] = Solid(axis, "HullReceiver", new Color32(23,42,52,255));
                for (int jaw = 0; jaw < 2; jaw++)
                    newJaws[i,jaw] = Solid(axis, "RetainingJaw" + jaw, new Color32(43,65,75,255));
            }
        }
        private static RectTransform Solid(Transform parent, string name, Color color)
        {
            var rect = Rect(parent, name);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color; image.raycastTarget = false;
            return rect;
        }
        private void ApplyFourthStage()
        {
            bool fourthStage = mainMenuProgress > .05f;
            if (upgradedHull != null) upgradedHull.gameObject.SetActive(fourthStage);
            if (upgradedWindows != null) upgradedWindows.gameObject.SetActive(fourthStage);
            for (int childIndex = 0; childIndex < station.childCount; childIndex++)
            {
                var child = station.GetChild(childIndex);
                if (!child.name.StartsWith("FourthStage", System.StringComparison.Ordinal) && child.name != "LivingCoreLight")
                    child.gameObject.SetActive(!fourthStage);
            }
            float t = mainMenuProgress * 6f;
            float mount = Smooth((t - .3f) / .65f);
            float travel = Smooth((t - 1.75f) / 1.25f);
            float spread = Smooth((t - 3.1f) / .9f);
            float light = Smooth((t - 4.9f) / .7f);
            float opening = Smooth((t - 1.05f) / .55f);
            float locking = Smooth((t - 4.15f) / .5f);
            if (upgradedWindows != null) upgradedWindows.color = new Color(1,1,1,light);
            for (int i = 0; i < 4; i++)
            {
                if (newMounts[i] == null) continue;
                newMounts[i].gameObject.SetActive(mount > 0);
                newMounts[i].sizeDelta = new Vector2(68, 25 * mount);
                newMounts[i].anchoredPosition = new Vector2(0,209 + 12.5f * mount);
                newRails[i].gameObject.SetActive(t >= 1.75f);
                newRails[i].sizeDelta = new Vector2(32, 30 + 58 * travel);
                newRails[i].anchoredPosition = new Vector2(0, 224 + 29 * travel);
                newPods[i].gameObject.SetActive(t >= 1.75f);
                newPods[i].anchoredPosition = new Vector2(0, 300 - 70 * (1-travel));
                newPods[i].localScale = new Vector3(Mathf.Lerp(.18f,1,spread),1,1);
                newLights[i].color = new Color(1,1,1,light);
                for (int jaw = 0; jaw < 2; jaw++)
                {
                    newJaws[i,jaw].gameObject.SetActive(mount > 0);
                    newJaws[i,jaw].sizeDelta = new Vector2(30,19 * mount);
                    newJaws[i,jaw].anchoredPosition = new Vector2((jaw == 0 ? -1 : 1) * (16 + 16 * opening - 9 * locking), 212 + 9.5f * mount);
                }
            }
        }

        private void OnEnable()
        {
            if (!drivers.Contains(this)) drivers.Add(this);
            ApplyLayout();
        }

        private void OnDisable()
        {
            drivers.Remove(this);
        }
        private static RectTransform Rect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
            return rect;
        }
        private RectTransform Art(Transform parent, string name, string key, Material material)
        {
            var rect = Rect(parent,name);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var graphic = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
            graphic.sprite = global::DownloadedResources.Load<Sprite>(Folder+key);
            graphic.material = material; graphic.raycastTarget = false;
            if (key.StartsWith("v33-station-", System.StringComparison.Ordinal) ||
                key.StartsWith("v34-station-", System.StringComparison.Ordinal))
                rect.gameObject.AddComponent<DLWVectorEdgeAntialias>();
            return rect;
        }
        private static float Smooth(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        private void LateUpdate()
        {
            ApplyLayout();
        }

        private void ApplyLayout()
        {
            if (root == null || station == null) return;
            var owner = root.parent as RectTransform;
            if (owner == null) return;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null) canvas = canvas.rootCanvas;
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(owner,Vector2.zero,camera,out Vector2 min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(owner,new Vector2(Screen.width,Screen.height),camera,out Vector2 max);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f,.5f);
            root.localPosition = (min+max)*.5f; root.sizeDelta = max-min;
            float elapsed = Time.unscaledTime-epoch;
            float stars = Mathf.Repeat(elapsed,90)/90*Mathf.PI*2;
            float sx = root.rect.width/1280f, sy = root.rect.height/720f;
            far.anchoredPosition = new Vector2(14*Mathf.Sin(stars)*sx,-5*(Mathf.Cos(stars)-1)*sy);
            near.anchoredPosition = new Vector2(36*Mathf.Sin(stars)*sx,-12*(Mathf.Cos(stars)-1)*sy);
            if (growingStation)
            {
                float unit = Mathf.Min(sx, sy) * 1.1f;
                station.anchorMin = station.anchorMax = station.pivot = new Vector2(.5f, .5f);
                station.sizeDelta = Vector2.one * (800f * unit);
                station.anchoredPosition = new Vector2(
                    (Mathf.Lerp(925f, 1110f, compactProgress) - 640f) * sx,
                    (360f - Mathf.Lerp(272f, 155f, compactProgress)) * sy);
                station.localScale = Vector3.one * Mathf.Lerp(1f, .32f, compactProgress);
                station.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Repeat(elapsed, 160f) / 160f * 360f);
                if (formSceneProgress > 0f)
                {
                    float progress = formSceneProgress;
                    float x, y, size;
                    if (progress < .38f)
                    {
                        float leave = Smooth(progress / .38f);
                        x = Mathf.Lerp(1110f, 1660f, leave);
                        y = Mathf.Lerp(155f, 110f, leave);
                        size = .32f;
                    }
                    else
                    {
                        float arrive = Smooth((progress - .38f) / .62f);
                        x = Mathf.Lerp(1820f, 1280f, arrive);
                        y = Mathf.Lerp(440f, 360f, arrive);
                        // Reserve vertical room for the axial habitats throughout a full rotation.
                        // The center remains on the right edge: only half the station is shown.
                        size = Mathf.Lerp(.32f, .76f, arrive);
                    }
                    station.anchoredPosition = new Vector2((x - 640f) * sx, (360f - y) * sy);
                    station.localScale = Vector3.one * size;
                }
                if (mainMenuProgress > 0f)
                {
                    float arrival = Smooth(mainMenuProgress / .35f);
                    station.anchoredPosition = new Vector2((Mathf.Lerp(1280,1205,arrival)-640)*sx, (360-Mathf.Lerp(360,397,arrival))*sy);
                    station.localScale = Vector3.one * Mathf.Lerp(.76f,1.12f,arrival);
                }
                ApplyFourthStage();
                if (axialModules != null)
                {
                    float axialGrowth = Smooth((formSceneProgress - .64f) / .36f);
                    axialModules.rectTransform.localScale = new Vector3(1f, Mathf.Lerp(.43f, 1f, axialGrowth), 1f);
                    axialModules.color = new Color(1f, 1f, 1f, Smooth(axialGrowth / .35f));
                    if (axialSeats != null)
                        axialSeats.color = new Color(1f, 1f, 1f, Smooth((axialGrowth - .8f) / .2f));
                }
                // Stage two is the approved symmetric six-block assembly.
                // Later account-form steps retain it until a third stage is authored.
                float growth = Mathf.Clamp01(constructionProgress);
                for (int i = 0; i < growingModules.Length; i++)
                {
                    var module = growingModules[i]; if (module == null) continue;
                    float phase = Smooth((growth - i * .10f) / (.80f - i * .02f));
                    // Pair geometry includes both necks. It emerges from behind
                    // the intact seed, using the same curve as the approved preview.
                    module.rectTransform.localScale = Vector3.one * Mathf.Lerp(.35f, 1f, phase);
                    module.color = new Color(1f, 1f, 1f, Smooth(phase / .55f));
                }
                float windows = Smooth((growth - .15f) / .75f);
                if (firstWindows != null) firstWindows.color = new Color(1f, 1f, 1f, 1f - windows);
                if (secondWindows != null) secondWindows.color = new Color(1f, 1f, 1f, windows);
                if (coreLight != null)
                    coreLight.color = new Color(1f, 1f, 1f, .97f + .03f * Mathf.Sin(elapsed * Mathf.PI * 2f / 7f));
                return;
            }
            tilt.anchoredPosition = new Vector2((925-640)*sx,(360-272)*sy);
            tilt.localScale = new Vector3(sx,sy,1);
            float factor = Mathf.Lerp(1f, CompactScale, compactProgress);
            // Move the group pivot from authored (925,272) to (1110,130), clamped to this viewport.
            Vector2 originalPivot = new Vector2((925-640)*sx, (360-272)*sy);
            Vector2 compactOffset = new Vector2((1110-925)*sx, (272-130)*sy);
            Vector2 half = root.rect.size * .5f;
            Vector2 target = compactOffset * compactProgress;
            station.anchoredPosition = new Vector2(
                Mathf.Clamp(target.x, -half.x - originalPivot.x, half.x - originalPivot.x),
                Mathf.Clamp(target.y, -half.y - originalPivot.y, half.y - originalPivot.y));
            station.localScale = new Vector3(factor, factor, 1);
            rotor.localRotation = Quaternion.Euler(0,0,-Mathf.Repeat(elapsed,180)/180*360);
        }
    }
}
