using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Vector presentation for SlumsHive02 / Old Dock postal storage.
    // Item ownership and pickup remain server-authoritative in DLWMissingChildQuest.
    internal static class DLWPostalStorageArt
    {
        internal const string LayerResource = "DynastyLegacy/PostalStorageV114";
        internal const string RasterResource = "DynastyLegacy/PostalStorageV114/postal_storage_v114_raster";
        internal const string HitMapResource = "DynastyLegacy/PostalStorageV114/postal_storage_v114_hit_map";
        private const int ExpectedLayerCount = 25;
        private const int ExpectedParcelCount = 34;

        [Serializable]
        private sealed class PostalParcelMap
        {
            public int version;
            public PostalParcelHit[] parcels;
        }

        [Serializable]
        internal sealed class PostalParcelHit
        {
            public string id;
            public float xMin, yMin, xMax, yMax;
        }

        internal static RectTransform Build(RectTransform panel, Action<string> inspectParcel)
        {
            Sprite raster = global::DownloadedResources.Load<Sprite>(RasterResource);
            Sprite[] layers = Array.Empty<Sprite>();
            Material material = null;
            if (raster == null)
            {
                layers = global::DownloadedResources.LoadAll<Sprite>(LayerResource);
                Array.Sort(layers, (left, right) => string.CompareOrdinal(left.name, right.name));
                material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            }
            TextAsset hitMapAsset = global::DownloadedResources.Load<TextAsset>(HitMapResource);
            PostalParcelMap hitMap = hitMapAsset == null ? null : JsonUtility.FromJson<PostalParcelMap>(hitMapAsset.text);
            bool validBackground = raster != null || (layers.Length == ExpectedLayerCount && material != null);
            if (!validBackground || hitMap?.parcels == null ||
                hitMap.parcels.Length != ExpectedParcelCount)
                return null;

            var viewport = new GameObject("PostalStorageViewport", typeof(RectTransform), typeof(Image))
                .GetComponent<RectTransform>();
            viewport.SetParent(panel, false);
            DLWMarketUi.SetAnchors(viewport, Vector2.zero, Vector2.one);
            viewport.offsetMin = new Vector2(4f, 4f);
            viewport.offsetMax = new Vector2(-4f, -4f);
            viewport.SetAsLastSibling();
            var clip = viewport.GetComponent<Image>();
            clip.color = Color.white;
            clip.raycastTarget = false;
            DLWPhoneHudStyle.Round(clip, 30f, Color.clear);
            if (clip.GetComponent<Outline>() is Outline outline) outline.enabled = false;
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            DLWSlumsInteriorPresentation.Fullscreen(panel, viewport);

            var artwork = new GameObject("PostalStorageArtV114", typeof(RectTransform)).GetComponent<RectTransform>();
            artwork.SetParent(viewport, false);
            DLWMarketUi.SetAnchors(artwork, Vector2.zero, Vector2.one);
            var fit = artwork.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 1600f / 900f;

            if (raster != null)
            {
                var background = artwork.gameObject.AddComponent<Image>();
                background.sprite = raster;
                background.color = Color.white;
                background.preserveAspect = false;
                background.raycastTarget = false;
            }
            else
            {
                foreach (Sprite layer in layers)
                {
                    var layerRect = new GameObject("Vector_" + layer.name, typeof(RectTransform)).GetComponent<RectTransform>();
                    layerRect.SetParent(artwork, false);
                    DLWMarketUi.SetAnchors(layerRect, Vector2.zero, Vector2.one);
                    var graphic = layerRect.gameObject.AddComponent<DLWVectorStationGraphic>();
                    graphic.sprite = layer;
                    graphic.material = material;
                    graphic.color = Color.white;
                    graphic.preserveAspect = false;
                    graphic.raycastTarget = false;
                }
            }

            var selection = new GameObject("SelectedParcel", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            selection.transform.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(selection.rectTransform, Vector2.zero, Vector2.one);
            selection.color = Color.white;
            selection.raycastTarget = false;
            selection.gameObject.SetActive(false);

            string selectedId = null;
            var inspect = DLWObjectWindowUi.Button(artwork, "InspectSelectedParcel",
                GameLocalization.Text("dlw.slums.postal_storage.inspect"), () =>
                {
                    if (!string.IsNullOrEmpty(selectedId)) inspectParcel?.Invoke(selectedId);
                }, new Vector2(.34f, .075f), new Vector2(.66f, .155f));
            DLWPhoneHudStyle.StationButton(inspect);
            inspect.image.rectTransform.anchorMin = inspect.image.rectTransform.anchorMax = new Vector2(.5f,.115f);
            inspect.image.rectTransform.anchoredPosition = Vector2.zero;
            DLWSlumsInteriorPresentation.Plaque(inspect);
            inspect.gameObject.SetActive(false);
            var notice = DLWObjectWindowUi.Label(artwork, "PickupAuthorityNotice",
                GameLocalization.Text("dlw.slums.postal_storage.pickup_limited"), 24f,
                new Vector2(.16f, .012f), new Vector2(.84f, .072f));
            notice.alignment = TextAlignmentOptions.Center;
            notice.color = new Color(.94f, .88f, .74f, .96f);

            var touch = new GameObject("ParcelTouchSurface", typeof(RectTransform), typeof(Image), typeof(Button))
                .GetComponent<Image>();
            touch.transform.SetParent(artwork, false);
            DLWMarketUi.SetAnchors(touch.rectTransform, Vector2.zero, Vector2.one);
            touch.color = Color.clear;
            touch.raycastTarget = true;
            var touchButton = touch.GetComponent<Button>();
            touchButton.transition = Selectable.Transition.None;
            DLWStationClickSound.Bind(touchButton);
            touch.gameObject.AddComponent<DLWPostalParcelTouchSurface>().Configure(hitMap.parcels, hit =>
            {
                selectedId = hit.id;
                selection.sprite = global::DownloadedResources.Load<Sprite>(LayerResource + "/Selection/" + hit.id);
                selection.gameObject.SetActive(selection.sprite != null);
                selection.transform.SetAsLastSibling();
                inspect.gameObject.SetActive(true);
                inspect.transform.SetAsLastSibling();
                notice.transform.SetAsLastSibling();
            });
            touch.transform.SetSiblingIndex(raster != null ? 1 : layers.Length);

            foreach (string header in new[] { "Title", "BackBounds", "MinimizeBounds", "CloseBounds" })
                panel.Find(header)?.SetAsLastSibling();
            return artwork;
        }

    }

    internal sealed class DLWPostalParcelTouchSurface : MonoBehaviour, IPointerClickHandler
    {
        private const float MinimumTouchPixels = 48f;
        private DLWPostalStorageArt.PostalParcelHit[] hits;
        private Action<DLWPostalStorageArt.PostalParcelHit> selected;

        internal void Configure(DLWPostalStorageArt.PostalParcelHit[] parcelHits,
            Action<DLWPostalStorageArt.PostalParcelHit> onSelected)
        {
            hits = parcelHits;
            selected = onSelected;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (hits == null || selected == null || transform is not RectTransform rect ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position,
                    eventData.pressEventCamera, out Vector2 local))
                return;
            Rect bounds = rect.rect;
            if (bounds.width <= 0f || bounds.height <= 0f) return;
            Vector2 normalized = new Vector2((local.x - bounds.xMin) / bounds.width,
                (local.y - bounds.yMin) / bounds.height);
            Canvas parentCanvas = rect.GetComponentInParent<Canvas>();
            float canvasScale = parentCanvas == null ? 1f : Mathf.Max(.01f, parentCanvas.scaleFactor);
            float minimumLocal = MinimumTouchPixels / canvasScale;
            float minimumHalfX = minimumLocal * .5f / bounds.width;
            float minimumHalfY = minimumLocal * .5f / bounds.height;
            DLWPostalStorageArt.PostalParcelHit nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (var hit in hits)
            {
                if (hit == null) continue;
                float centerX = (hit.xMin + hit.xMax) * .5f;
                float centerY = (hit.yMin + hit.yMax) * .5f;
                float halfX = Mathf.Max((hit.xMax - hit.xMin) * .5f, minimumHalfX);
                float halfY = Mathf.Max((hit.yMax - hit.yMin) * .5f, minimumHalfY);
                if (Mathf.Abs(normalized.x - centerX) > halfX ||
                    Mathf.Abs(normalized.y - centerY) > halfY) continue;
                float dx = (centerX - normalized.x) * bounds.width;
                float dy = (centerY - normalized.y) * bounds.height;
                float distance = dx * dx + dy * dy;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = hit;
                }
            }
            if (nearest != null) selected(nearest);
        }
    }
}
