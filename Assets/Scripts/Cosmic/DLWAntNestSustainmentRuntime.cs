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
    internal sealed class DLWAntNestSustainmentFleetRuntime : MonoBehaviour
    {
        [Serializable]
        private sealed class ShipState
        {
            public string objectId, title, resourceId, locationId, status;
            public bool visible;
            public float x, y, angle, velocityX, velocityY;
            public int cargoAmount;
            public long nextDeliveryUnix;
        }

        [Serializable] private sealed class DepotState
        {
            public int food, waterIce, ammoniaPropellant, residentCount;
            public string status;
        }

        [Serializable]
        private sealed class Response { public bool success; public DepotState depot; public ShipState[] ships; }
        private sealed class Visual { public string Id; public RectTransform Rect; public TMP_Text Caption; public ShipState State; }

        private const string Endpoint = "/dynasty/world/ant-nest/sustainment/state";
        private const string SpritePath = "DynastyLegacy/dlw_ant_nest_sustainment_collector_v1";
        private readonly List<Visual> visuals = new List<Visual>();
        private RectTransform worldRoot;
        private string locationId;
        private UnityWebRequest pending;
        private TMP_Text depotLiveLabel;

        internal static void Create(RectTransform worldRoot, string locationId)
        {
            if (worldRoot == null || worldRoot.Find("AntNestSustainmentFleetRuntime") != null) return;
            RectTransform root = new GameObject("AntNestSustainmentFleetRuntime", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(worldRoot, false); root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f,.5f);
            var runtime = root.gameObject.AddComponent<DLWAntNestSustainmentFleetRuntime>();
            runtime.worldRoot = worldRoot; runtime.locationId = locationId; runtime.Build();
        }

        private void Build()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(SpritePath);
            if (sprite == null) { Debug.LogError("[DLW Ant Nest] Missing sustainment collector sprite."); return; }
            if (locationId == "36")
            {
                Add("AntNestNutrientFreighter3601", sprite);
                Add("AntNestWaterHauler14201", sprite);
                Add("AntNestFuelTender14301", sprite);
            }
            else if (locationId == "142") Add("AntNestWaterHauler14201", sprite);
            else if (locationId == "143") Add("AntNestFuelTender14301", sprite);
            if (locationId == "36")
            {
                RectTransform depot = worldRoot.Find("AntNestCivicSustainmentDepot") as RectTransform;
                if (depot != null)
                {
                    depotLiveLabel = DLWObjectWindowUi.Label(depot, "SustainmentLiveLabel", "LIVE · СИНХРОНИЗАЦИЯ...", 18f,
                        new Vector2(-.12f,-.17f), new Vector2(1.12f,-.09f));
                    depotLiveLabel.alignment = TextAlignmentOptions.Center;
                    depotLiveLabel.fontStyle = FontStyles.Bold;
                    depotLiveLabel.color = new Color(.35f,1f,.55f,1f);
                }
            }
            StartCoroutine(Poll());
        }

        private void Add(string id, Sprite sprite)
        {
            RectTransform rect = new GameObject(id, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(worldRoot, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
            rect.sizeDelta = new Vector2(980f,1470f);
            Image image = rect.GetComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            TMP_Text caption = DLWObjectWindowUi.Label(rect, "LiveRouteStatus", "", 16f,
                new Vector2(-.25f,-.09f), new Vector2(1.25f,-.02f));
            caption.alignment = TextAlignmentOptions.Center; caption.fontStyle = FontStyles.Bold;
            caption.color = new Color(.68f,1f,.28f,1f);
            rect.gameObject.SetActive(false); visuals.Add(new Visual { Id=id, Rect=rect, Caption=caption });
        }

        private IEnumerator Poll()
        {
            while (this != null)
            {
                string token = ProfileService.GetCurrentSessionToken();
                if (!string.IsNullOrWhiteSpace(token)) yield return Load(token);
                yield return new WaitForSecondsRealtime(5f);
            }
        }

        private IEnumerator Load(string token)
        {
            string url = BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                Endpoint + "?locationId=" + UnityWebRequest.EscapeURL(locationId));
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                pending=request; BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request,token); request.timeout=12;
                yield return request.SendWebRequest(); pending=null;
                if (BackendEndpoints.RequestFailed(request)) yield break;
                Response response=null; try { response=JsonUtility.FromJson<Response>(request.downloadHandler.text); }
                catch (ArgumentException) { }
                if (response==null || !response.success) yield break;
                if (depotLiveLabel != null && response.depot != null)
                {
                    long next = long.MaxValue;
                    foreach (ShipState ship in response.ships ?? Array.Empty<ShipState>())
                        if (ship != null && ship.nextDeliveryUnix > 0) next = Math.Min(next, ship.nextDeliveryUnix);
                    long seconds = next == long.MaxValue ? 0 : Math.Max(0,next-DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                    depotLiveLabel.text = "LIVE · ЕДА " + response.depot.food + " · ВОДА " + response.depot.waterIce +
                        " · ТОПЛИВО " + response.depot.ammoniaPropellant + " · СЛЕД. РАЗГРУЗКА " + Clock(seconds);
                    depotLiveLabel.color = response.depot.status == "operational" ? new Color(.35f,1f,.55f,1f) : new Color(1f,.42f,.28f,1f);
                }
                foreach (Visual visual in visuals)
                {
                    ShipState state=response.ships==null?null:Array.Find(response.ships,x=>x!=null&&x.objectId==visual.Id);
                    visual.State=state; bool shown=state!=null&&state.visible&&state.locationId==locationId;
                    visual.Rect.gameObject.SetActive(shown); if(!shown)continue;
                    visual.Rect.anchoredPosition=new Vector2(state.x,state.y);
                    visual.Rect.localRotation=Quaternion.Euler(0f,0f,state.angle); visual.Rect.SetAsLastSibling();
                    if (visual.Caption != null) visual.Caption.text=Resource(state.resourceId)+" · "+Stage(state.status)+
                        " · ГРУЗ "+state.cargoAmount+" · "+Clock(Math.Max(0,state.nextDeliveryUnix-DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
                }
            }
        }

        private void Update()
        {
            foreach (Visual visual in visuals) if(visual.Rect!=null&&visual.Rect.gameObject.activeSelf&&visual.State!=null)
                visual.Rect.anchoredPosition+=new Vector2(visual.State.velocityX,visual.State.velocityY)*Time.unscaledDeltaTime;
        }

        private static string Clock(long seconds) => (seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
        private static string Resource(string id) => id=="food"?"ПИЩА":id=="water_ice"?"ВОДА":"ТОПЛИВО";
        private static string Stage(string value) => value=="delivering"?"РАЗГРУЗКА":value=="blocked_depot_full"?"СКЛАД ПОЛОН":"РЕЙС";

        private void OnDestroy(){if(pending!=null)pending.Abort();StopAllCoroutines();}
    }
}
