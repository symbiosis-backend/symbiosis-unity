using System;
using System.Collections;
using System.Collections.Generic;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWAntNestMiningTrafficRuntime : MonoBehaviour
    {
        [Serializable]
        private sealed class ShipState
        {
            public int shipId;
            public string title;
            public string locationId;
            public string stage;
            public string status = "";
            public float x;
            public float y;
            public float angle;
            public float velocityX;
            public float velocityY;
            public int cargoAmount;
        }

        [Serializable]
        private sealed class Response
        {
            public bool success;
            public ShipState ship;
        }

        private sealed class Visual
        {
            internal string SectorId;
            internal RectTransform Rect;
            internal TMP_Text Label;
            internal ShipState State;
        }

        private const string Endpoint = "/dynasty/world/ant-nest/tungsten-extraction/state";
        private const string ShipPath = "DynastyLegacy/dlw_ant_nest_tungsten_miner_v1";
        private readonly List<Visual> visuals = new List<Visual>();
        private readonly List<UnityWebRequest> requests = new List<UnityWebRequest>();

        internal static void Create(RectTransform worldRoot)
        {
            if (worldRoot == null || worldRoot.Find("AntNestMiningTrafficRuntime") != null) return;
            Sprite sprite = global::DownloadedResources.Load<Sprite>(ShipPath);
            if (sprite == null)
            {
                Debug.LogError("[DLW Ant Nest] Missing central tungsten miner sprite.");
                return;
            }

            RectTransform root = new GameObject("AntNestMiningTrafficRuntime", typeof(RectTransform))
                .GetComponent<RectTransform>();
            root.SetParent(worldRoot, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = Vector2.zero;
            var runtime = root.gameObject.AddComponent<DLWAntNestMiningTrafficRuntime>();
            runtime.AddMiner(root, sprite, "142", "КОСТЕГРЫЗ · СЕВЕРНЫЙ ПРОМЫСЕЛ");
            runtime.AddMiner(root, sprite, "143", "КОСТЕГРЫЗ · ЮЖНЫЙ ПРОМЫСЕЛ");
            runtime.StartCoroutine(runtime.Poll());
        }

        private void AddMiner(RectTransform root, Sprite sprite, string sectorId, string title)
        {
            RectTransform rect = new GameObject("AntNestCentralMiner" + sectorId,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(root, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(1150f, 1725f);
            Image image = rect.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            TMP_Text label = DLWObjectWindowUi.Label(rect, "LiveMiningTraffic", "LIVE · ПОЛУЧЕНИЕ МАРШРУТА...",
                17f, new Vector2(-.35f, -.09f), new Vector2(1.35f, -.015f));
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.color = new Color(.68f, 1f, .28f, 1f);
            DLWNavigationTarget.Attach(rect, title, 1000f,
                "Реальный корабль Союза доставляет запечатанный вольфрам в центральное хранилище.");
            rect.gameObject.SetActive(false);
            visuals.Add(new Visual { SectorId = sectorId, Rect = rect, Label = label });
        }

        private IEnumerator Poll()
        {
            while (this != null)
            {
                string token = ProfileService.GetCurrentSessionToken();
                if (!string.IsNullOrWhiteSpace(token))
                    foreach (Visual visual in visuals) StartCoroutine(Load(visual, token));
                yield return new WaitForSecondsRealtime(5f);
            }
        }

        private IEnumerator Load(Visual visual, string token)
        {
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, Endpoint) +
                "?sectorId=" + UnityWebRequest.EscapeURL(visual.SectorId);
            using (var request = UnityWebRequest.Get(url))
            {
                requests.Add(request);
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request, token);
                request.timeout = 12;
                yield return request.SendWebRequest();
                requests.Remove(request);
                if (token != ProfileService.GetCurrentSessionToken() || BackendEndpoints.RequestFailed(request))
                    yield break;
                Response response = null;
                try { response = JsonUtility.FromJson<Response>(request.downloadHandler.text); }
                catch (ArgumentException) { }
                if (response == null || !response.success || response.ship == null) yield break;
                visual.State = response.ship;
                Apply(visual);
            }
        }

        private static void Apply(Visual visual)
        {
            bool inAntNest = visual.State != null && visual.State.locationId == "36";
            visual.Rect.gameObject.SetActive(inAntNest);
            if (!inAntNest) return;
            visual.Rect.anchoredPosition = new Vector2(visual.State.x, visual.State.y);
            visual.Rect.localEulerAngles = new Vector3(0f, 0f, visual.State.angle);
            visual.Label.text = "LIVE · " + Stage(visual.State.stage, visual.State.status).ToUpperInvariant() +
                " · ГРУЗ " + visual.State.cargoAmount + " W";
        }

        private void Update()
        {
            foreach (Visual visual in visuals)
            {
                if (visual.State == null || visual.State.locationId != "36" || !visual.Rect.gameObject.activeSelf)
                    continue;
                visual.Rect.anchoredPosition += new Vector2(visual.State.velocityX, visual.State.velocityY) *
                    Time.unscaledDeltaTime;
            }
        }

        private static string Stage(string value, string shipStatus)
        {
            if (value == "miner_service_dock")
                return shipStatus == "awaiting_miner_service_inputs"
                    ? "ожидание деталей" : "обслуживание в доке";
            if (value == "miner_service_transit")
                return shipStatus == "returning_to_mine"
                    ? "возвращение после обслуживания" : "полёт на обслуживание";
            switch (value)
            {
                case "inbound_to_ant_nest": return "подлёт к хранилищу";
                case "holding_central": return "манёвр в очереди";
                case "unloading_central": return "разгрузка W";
                case "returning_to_gate": return "возвращение к промыслу";
                default: return "добывающий рейс";
            }
        }

        private void OnDestroy()
        {
            foreach (UnityWebRequest request in requests.ToArray()) request?.Abort();
            requests.Clear();
            StopAllCoroutines();
        }
    }
}
