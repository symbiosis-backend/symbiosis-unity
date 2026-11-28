using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Shared compact Imperial patrol outpost used by the four defensive-belt sectors.
    /// The scene controllers decide its position and identity; this builder owns the
    /// common visual, collision, navigation and patrol launch checkpoint.
    /// </summary>
    internal static class DLWImperialPatrolOutpostRuntime
    {
        private const string ResourcePath = "DynastyLegacy/dlw_imperial_patrol_outpost_v1";
        private static readonly Color Gold = new Color(1f, 0.68f, 0.2f, 1f);

        internal static RectTransform Create(RectTransform worldRoot, string objectName, string displayName,
            string spawnId, Vector2 position, Vector2 size, Vector2 launchDirection, float phase)
        {
            if (worldRoot == null)
                return null;

            Sprite sprite = global::DownloadedResources.Load<Sprite>(ResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Imperial patrol outpost sprite is missing: " + ResourcePath);
                return null;
            }

            RectTransform root = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(worldRoot, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = position;
            root.sizeDelta = size;

            Image body = CreateImage(root, "OutpostBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            Stretch(body.rectTransform);
            // User-selected manual vector art for ARGUS PRIME only.
            if (spawnId == "DLW15.PatrolOutpost" || spawnId == "DLW15N.PatrolOutpost" ||
                spawnId == "DLW24L.PatrolOutpost" || spawnId == "DLW24P.PatrolOutpost")
                DLWArgusPatrolOutpostV31Art.Apply(root, body);

            TMP_Text label = CreateText(root, "OutpostLabel", displayName);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            label.rectTransform.sizeDelta = new Vector2(Mathf.Max(620f, size.x), 38f);

            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(new Vector2(0f, 8f), new Vector2(size.x * 0.43f, size.y * 0.43f));
            DLWNavigationTarget.Attach(root, displayName, Mathf.Max(size.x, size.y) * 0.58f);
            root.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(2.2f, 0.08f, phase);

            Vector2 direction = launchDirection.sqrMagnitude > 0.001f ? launchDirection.normalized : Vector2.down;
            RectTransform launchPoint = new GameObject("PatrolLaunchPoint", typeof(RectTransform))
                .GetComponent<RectTransform>();
            launchPoint.SetParent(root, false);
            launchPoint.anchorMin = launchPoint.anchorMax = new Vector2(0.5f, 0.5f);
            launchPoint.pivot = new Vector2(0.5f, 0.5f);
            launchPoint.anchoredPosition = new Vector2(direction.x * size.x * 0.56f,
                direction.y * size.y * 0.56f);
            launchPoint.sizeDelta = new Vector2(24f, 24f);
            launchPoint.gameObject.AddComponent<DLWMilitaryUnitSpawnPoint>().Configure(spawnId, direction);

            return root;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            item.transform.SetParent(parent, false);
            Image image = item.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            item.transform.SetParent(parent, false);
            TextMeshProUGUI text = item.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = 13f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.color = new Color(Gold.r, Gold.g, Gold.b, 0.9f);
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
