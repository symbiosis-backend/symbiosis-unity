using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWProfessionInfrastructureCatalog
    {
        internal sealed class Definition
        {
            internal string SceneName, ObjectId, Title, ResourcePath, Description;
            internal Vector2 Position, Size;
            internal Color Accent;
            internal string[] SkillIds;
        }

        internal static readonly Definition[] NewFacilities =
        {
            D(DynastyDistrictCatalog.EngineeringSectorScene, "ImperialConstructionDirectorate",
                "ИМПЕРСКОЕ УПРАВЛЕНИЕ ПРОЕКТИРОВАНИЯ И ПРИЁМКИ",
                "DynastyLegacy/dlw_construction_directorate_art_v05",
                6500f, -2500f, 2200f, 1900f, .24f, .84f, 1f,
                "Единый профессиональный узел проектирования, снабжения, орбитального монтажа и приёмки сооружений. Персональные результаты будут подтверждаться серверными заданиями; сам объект не начисляет опыт.",
                "construction-design", "orbital-assembly", "construction-supply", "commissioning"),
            D(DynastyDistrictCatalog.AntNestScene, "AntNestForbiddenConclave",
                "ЗАПРЕТНЫЙ КОНКЛАВ ПЯТИ ШКОЛ",
                "DynastyLegacy/dlw_ant_nest_forbidden_conclave_v1",
                0f, 0f, 3900f, 3900f, .72f, .2f, .62f,
                "Единственный профессиональный центр пяти запретных школ. Некромантия, магия крови, проклятия, магия Тени и магия Хаоса открываются и практикуются только в Муравейнике; сервер изолирует результат и учитывает экспозицию.",
                "necromancy", "blood-magic", "curses", "shadow-magic", "chaos-magic")
        };

        internal static void Build(RectTransform worldRoot, RectTransform safeArea, string sceneName)
        {
            if (worldRoot == null || safeArea == null || string.IsNullOrEmpty(sceneName)) return;
            for (int i = 0; i < NewFacilities.Length; i++)
            {
                Definition definition = NewFacilities[i];
                if (!string.Equals(definition.SceneName, sceneName, StringComparison.Ordinal) ||
                    worldRoot.Find(definition.ObjectId) != null) continue;

                Sprite sprite = global::DownloadedResources.Load<Sprite>(definition.ResourcePath);
                if (sprite == null && definition.ObjectId == "ImperialConstructionDirectorate")
                    sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_imperial_construction_directorate_v1");
                if (sprite == null)
                {
                    Debug.LogError("[DLW Professions] Missing infrastructure sprite: " + definition.ResourcePath);
                    continue;
                }

                RectTransform station = new GameObject(definition.ObjectId, typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
                station.SetParent(worldRoot, false);
                station.anchorMin = station.anchorMax = station.pivot = new Vector2(.5f, .5f);
                station.anchoredPosition = definition.Position;
                station.sizeDelta = definition.Size;
                station.localRotation = Quaternion.identity;
                station.SetSiblingIndex(Mathf.Min(1, worldRoot.childCount - 1));

                Image image = station.GetComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;

                TMP_Text label = DLWObjectWindowUi.Label(station, "StationLabel", definition.Title,
                    18f, new Vector2(0f, -.075f), new Vector2(1f, 0f));
                label.alignment = TextAlignmentOptions.Center;
                label.fontStyle = FontStyles.Bold;
                label.color = definition.Accent;

                station.gameObject.AddComponent<DLWOrbitalObstacle>()
                    .Configure(Vector2.zero, definition.Size * .32f);
                DLWNavigationTarget.Attach(station, definition.Title,
                    Mathf.Max(definition.Size.x, definition.Size.y) * .58f);
                if (string.Equals(definition.ObjectId, "ImperialConstructionDirectorate",
                        StringComparison.Ordinal))
                    DLWProfessionConstructionRuntime.Create(worldRoot, safeArea, station);
                else if (string.Equals(definition.ObjectId, "AntNestForbiddenConclave",
                        StringComparison.Ordinal))
                    DLWForbiddenProfessionRuntime.Create(worldRoot, safeArea, station);
                else
                    DLWProfessionInfrastructureHub.Create(worldRoot, safeArea, station, definition);
            }
        }

        private static Definition D(string sceneName, string objectId, string title, string resourcePath,
            float x, float y, float width, float height, float r, float g, float b,
            string description, params string[] skillIds) => new Definition
        {
            SceneName = sceneName,
            ObjectId = objectId,
            Title = title,
            ResourcePath = resourcePath,
            Position = new Vector2(x, y),
            Size = new Vector2(width, height),
            Accent = new Color(r, g, b, 1f),
            Description = description,
            SkillIds = skillIds ?? Array.Empty<string>()
        };
    }

    [DisallowMultipleComponent]
    internal sealed class DLWProfessionInfrastructureHub : MonoBehaviour
    {
        private RectTransform worldRoot, safeArea, station;
        private DLWProfessionInfrastructureCatalog.Definition definition;
        private GameObject window;
        private bool presented, minimized;

        internal static void Create(RectTransform worldRoot, RectTransform safeArea, RectTransform station,
            DLWProfessionInfrastructureCatalog.Definition definition)
        {
            var host = new GameObject("ProfessionHub_" + definition.ObjectId);
            host.transform.SetParent(safeArea, false);
            var runtime = host.AddComponent<DLWProfessionInfrastructureHub>();
            runtime.worldRoot = worldRoot;
            runtime.safeArea = safeArea;
            runtime.station = station;
            runtime.definition = definition;
            runtime.Build();
        }

        private void Build()
        {
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => station, "ПРОФЕССИОНАЛЬНЫЙ ЦЕНТР",
                Open, () => !presented && Near(), definition.Description, "abilities",
                new DLWObjectActionRuntime.InformationCard
                {
                    Title = "НАЗНАЧЕНИЕ", IconKey = "info", Description = definition.Description
                },
                new DLWObjectActionRuntime.InformationCard
                {
                    Title = "НАВЫКИ", IconKey = "abilities", Description = SkillsText()
                });

            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "ProfessionInfrastructureWindow",
                definition.Title, Close, Minimize);
            window = frame.gameObject;
            TMP_Text body = DLWObjectWindowUi.ScrollText(frame, "InfrastructureDescription", 24f);
            body.text = definition.Description + "\n\nНАПРАВЛЕНИЯ ПОДГОТОВКИ\n" + SkillsText() +
                "\n\nСТАТУС\nФизическая инфраструктура подготовлена локально. Допуски, задания, ресурсы, последствия и опыт должны подтверждаться профильной server-authoritative механикой.";

            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => station,
                "ПРОФЕССИОНАЛЬНЫЙ ЦЕНТР", Restore,
                () => presented && minimized && Near(), "Развернуть окно профессионального центра.");
            window.SetActive(false);
        }

        private bool Near()
        {
            var capsule = worldRoot != null
                ? worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true)
                : null;
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            float range = definition != null ? Mathf.Max(1200f, Mathf.Max(
                definition.Size.x, definition.Size.y) * .58f) : 1200f;
            return player != null && station != null &&
                Vector2.Distance(player.anchoredPosition, station.anchoredPosition) <= range;
        }

        private string SkillsText()
        {
            return definition == null || definition.SkillIds == null
                ? string.Empty
                : string.Join("\n", definition.SkillIds);
        }

        private void Open()
        {
            if (!Near()) return;
            presented = true;
            minimized = false;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
        }

        private void Close()
        {
            presented = false;
            minimized = false;
            window.SetActive(false);
        }

        private void Minimize()
        {
            if (!presented) return;
            minimized = true;
            window.SetActive(false);
        }

        private void Restore()
        {
            if (!presented || !Near()) return;
            minimized = false;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
        }
    }
}
