using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWOnlineCarrierStatusSnapshot
    {
        public float health = 100f;
        public float maximumHealth = 100f;
    }

    [Serializable]
    internal sealed class DLWOnlinePlayerEffectSnapshot
    {
        public string id;
        public string category;
        public string target;
        public int stacks;
        public int maximumStacks;
        public float intensity;
        public string source;
        public int chancePercent;
        public int bonusAmount;
        public double accumulatedSeconds;
        public double appliedAtUnix;
        public double updatedAtUnix;
        public double expiresAtUnix;
        public string conditionKey;
        public string needId;
        public string influenceKey;
        public float purchasePricePercent;
        public float questRewardPercent;
        public float needValue;
        public double recoveryAtUnix;
    }

    [Serializable]
    internal sealed class DLWOnlinePlayerStatusSnapshot
    {
        public long revision = 1;
        public DLWOnlineCarrierStatusSnapshot carrier = new DLWOnlineCarrierStatusSnapshot();
        public DLWOnlinePlayerEffectSnapshot[] effects = Array.Empty<DLWOnlinePlayerEffectSnapshot>();
        public DLWOnlinePlayerEffectSnapshot[] reputationEffects = Array.Empty<DLWOnlinePlayerEffectSnapshot>();
    }

    internal static class DLWPlayerStatusService
    {
        internal const string CorrosionContaminationId = "corrosion_contamination";
        internal const string DirtyDealingsId = "dirty_dealings";
        internal const string OrhanScrapBonusId = "orhan_scrap_bonus";
        private static DLWOnlinePlayerStatusSnapshot current = CreateHealthyStatus();
        private static string currentSession;
        private static string currentCharacter;

        static DLWPlayerStatusService()
        {
            ProfileService.ProfileChanged += InvalidateChangedContext;
            DLWOnlineCharacterRosterService.Changed += InvalidateChangedContext;
        }

        internal static event Action Changed;
        internal static DLWOnlinePlayerStatusSnapshot Current => current;
        internal static bool IsCurrentContext =>
            !string.IsNullOrWhiteSpace(currentSession) &&
            !string.IsNullOrWhiteSpace(currentCharacter) &&
            string.Equals(currentSession, ProfileService.GetCurrentSessionToken(), StringComparison.Ordinal) &&
            string.Equals(currentCharacter, DLWOnlineCharacterRosterService.ActiveCharacterId,
                StringComparison.Ordinal);

        internal static void ApplyServer(DLWOnlinePlayerStatusSnapshot snapshot)
        {
            if (snapshot == null)
                return;
            string session = ProfileService.GetCurrentSessionToken();
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (string.IsNullOrWhiteSpace(session) || string.IsNullOrWhiteSpace(character))
            {
                Invalidate();
                return;
            }
            snapshot.carrier ??= new DLWOnlineCarrierStatusSnapshot();
            snapshot.carrier.maximumHealth = Mathf.Max(1f, snapshot.carrier.maximumHealth);
            snapshot.carrier.health = Mathf.Clamp(snapshot.carrier.health, 0f, snapshot.carrier.maximumHealth);
            snapshot.effects ??= Array.Empty<DLWOnlinePlayerEffectSnapshot>();
            snapshot.reputationEffects ??= Array.Empty<DLWOnlinePlayerEffectSnapshot>();
            bool changed = !string.Equals(currentSession, session, StringComparison.Ordinal) ||
                !string.Equals(currentCharacter, character, StringComparison.Ordinal) ||
                !Equivalent(current, snapshot);
            current = snapshot;
            currentSession = session;
            currentCharacter = character;
            if (changed)
                Changed?.Invoke();
        }

        private static void InvalidateChangedContext()
        {
            if (!IsCurrentContext)
                Invalidate();
        }

        private static void Invalidate()
        {
            bool hadContext = !string.IsNullOrEmpty(currentSession) || !string.IsNullOrEmpty(currentCharacter);
            current = CreateHealthyStatus();
            currentSession = null;
            currentCharacter = null;
            if (hadContext)
                Changed?.Invoke();
        }

        private static bool Equivalent(DLWOnlinePlayerStatusSnapshot left,
            DLWOnlinePlayerStatusSnapshot right)
        {
            if (left == null || right == null || left.revision != right.revision ||
                left.carrier == null || right.carrier == null ||
                !Mathf.Approximately(left.carrier.health, right.carrier.health) ||
                !Mathf.Approximately(left.carrier.maximumHealth, right.carrier.maximumHealth))
                return false;
            return Equivalent(left.effects, right.effects) &&
                Equivalent(left.reputationEffects, right.reputationEffects);
        }

        private static bool Equivalent(DLWOnlinePlayerEffectSnapshot[] left,
            DLWOnlinePlayerEffectSnapshot[] right)
        {
            if (ReferenceEquals(left, right)) return true;
            if (left == null || right == null || left.Length != right.Length) return false;
            for (int i = 0; i < left.Length; i++)
            {
                DLWOnlinePlayerEffectSnapshot a = left[i];
                DLWOnlinePlayerEffectSnapshot b = right[i];
                if (ReferenceEquals(a, b)) continue;
                if (a == null || b == null || a.id != b.id || a.category != b.category ||
                    a.target != b.target || a.stacks != b.stacks ||
                    a.maximumStacks != b.maximumStacks || !Mathf.Approximately(a.intensity, b.intensity) ||
                    a.source != b.source || a.chancePercent != b.chancePercent ||
                    a.bonusAmount != b.bonusAmount || a.accumulatedSeconds != b.accumulatedSeconds ||
                    a.appliedAtUnix != b.appliedAtUnix || a.updatedAtUnix != b.updatedAtUnix ||
                    a.expiresAtUnix != b.expiresAtUnix || a.conditionKey != b.conditionKey || a.needId != b.needId || a.influenceKey != b.influenceKey ||
                    a.purchasePricePercent != b.purchasePricePercent || a.questRewardPercent != b.questRewardPercent ||
                    !Mathf.Approximately(a.needValue,b.needValue) || a.recoveryAtUnix != b.recoveryAtUnix)
                    return false;
            }
            return true;
        }

        internal static DLWOnlinePlayerEffectSnapshot FindEffect(string effectId)
        {
            DLWOnlinePlayerEffectSnapshot[] effects = current.effects;
            if (effects == null) return null;
            for (int i = 0; i < effects.Length; i++)
                if (effects[i] != null && string.Equals(effects[i].id, effectId, StringComparison.Ordinal))
                    return effects[i];
            return null;
        }

        internal static DLWOnlinePlayerEffectSnapshot FindReputationEffect(string effectId)
        {
            DLWOnlinePlayerEffectSnapshot[] effects = current.reputationEffects;
            if (effects == null) return null;
            for (int i = 0; i < effects.Length; i++)
                if (effects[i] != null && string.Equals(effects[i].id, effectId, StringComparison.Ordinal))
                    return effects[i];
            return null;
        }

        private static DLWOnlinePlayerStatusSnapshot CreateHealthyStatus() => new DLWOnlinePlayerStatusSnapshot
        {
            revision = 1,
            carrier = new DLWOnlineCarrierStatusSnapshot { health = 100f, maximumHealth = 100f },
            effects = Array.Empty<DLWOnlinePlayerEffectSnapshot>(),
            reputationEffects = Array.Empty<DLWOnlinePlayerEffectSnapshot>()
        };
    }

    [DisallowMultipleComponent]
    internal sealed class DLWPlayerStatusSceneBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure(scene);

        private static void Ensure(Scene scene)
        {
            if (!scene.IsValid() || !scene.name.StartsWith("DLW_", StringComparison.Ordinal))
                return;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                if (roots[i].GetComponentInChildren<DLWPlayerStatusSceneBootstrap>(true) != null)
                    return;
            GameObject host = new GameObject("DLW_PlayerStatusSceneRuntime");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWPlayerStatusSceneBootstrap>();
        }

        private IEnumerator Start()
        {
            float expires = Time.unscaledTime + 8f;
            while (Time.unscaledTime < expires)
            {
                RectTransform[] rects = FindObjectsByType<RectTransform>(FindObjectsInactive.Include);
                for (int i = 0; i < rects.Length; i++)
                {
                    if (rects[i].name != "SafeArea" || rects[i].gameObject.scene != gameObject.scene)
                        continue;
                    DLWPlayerStatusWindow.Create(rects[i]);
                    DLWActiveEffectsHudRuntime.Create(rects[i]);
                    yield break;
                }
                yield return null;
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWPlayerStatusWindow : MonoBehaviour
    {
        private static readonly Color Cyan = new Color(0.18f, 0.86f, 1f, 1f);
        private static readonly Color Red = new Color(1f, 0.24f, 0.2f, 1f);
        private static readonly Color Green = new Color(0.3f, 0.92f, 0.58f, 1f);
        private static readonly Color Sector34Ink = new Color(.125f, .153f, .161f, 1f);
        private static readonly Color Sector34Copper = new Color(.82f, .66f, .43f, 1f);
        private static readonly Color Sector34Text = new Color(.90f, .85f, .75f, 1f);

        private GameObject window;
        private bool sector34, detachedWindow;
        private GameObject statusPage;
        private GameObject reputationPage;
        private Image statusTabImage;
        private Image reputationTabImage;
        private TMP_Text carrierHealth;
        private TMP_Text carrierState;
        private TMP_Text carrierEffects;
        private Image carrierHealthFill;
        private TMP_Text shipName;
        private TMP_Text shipHealth;
        private TMP_Text shipEffects;
        private Image shipHealthFill;
        private TMP_Text reputationSummary;
        private TMP_Text reputationEffects;

        internal static void Create(RectTransform parent)
        {
            if (parent == null || parent.GetComponentInChildren<DLWPlayerStatusWindow>(true) != null)
                return;
            RectTransform host = new GameObject("PlayerStatusUI", typeof(RectTransform)).GetComponent<RectTransform>();
            host.SetParent(parent, false);
            host.anchorMin = Vector2.zero;
            host.anchorMax = Vector2.one;
            host.offsetMin = Vector2.zero;
            host.offsetMax = Vector2.zero;
            DLWPlayerStatusWindow ui = host.gameObject.AddComponent<DLWPlayerStatusWindow>();
            ui.Build(host);
        }

        private void Build(RectTransform parent)
        {
            sector34 = parent.gameObject.scene.name == "DLW_ShadowsQuarter";
            Button tab = DLWMarketUi.CreateButton(parent, "StatusTab", Local("Состояние", "Status", "Durum", "Status"),
                new Color(0.018f, 0.07f, 0.085f, 0.96f), Cyan, Toggle, 15f);
            DLWMarketUi.SetAnchors(tab.image.rectTransform, new Vector2(0.235f, 0.018f), new Vector2(0.36f, 0.072f));
            DLWCollapsibleHudColumns.Register(tab.image.rectTransform,
                DLWCollapsibleHudColumns.Side.Left);

            RectTransform windowParent = parent;
            if (sector34 && parent.GetComponentInParent<Canvas>() is Canvas canvas)
            {
                windowParent = canvas.rootCanvas.transform as RectTransform;
                detachedWindow = windowParent != null && windowParent != parent;
            }
            Image overlay = DLWMarketUi.CreatePanel(windowParent, "StatusWindow",
                new Color(0.006f, 0.018f, 0.028f, 0.995f), Cyan);
            DLWMarketUi.SetAnchors(overlay.rectTransform, sector34 ? Vector2.zero : new Vector2(0.025f, 0.035f),
                sector34 ? Vector2.one : new Vector2(0.975f, 0.965f));
            overlay.raycastTarget = true;
            if (sector34) ApplySector34Surface(overlay, false);
            window = overlay.gameObject;
            DLWGameplayModalGuard.Attach(window);
            if (sector34 && overlay.GetComponent<DLWSector34InformationFullscreen>() == null)
                overlay.gameObject.AddComponent<DLWSector34InformationFullscreen>();

            TMP_Text title = DLWMarketUi.CreateText(overlay.rectTransform, "Title", Local("Состояние носителя", "Carrier status", "Taşıyıcı durumu", "Trägerstatus"),
                sector34 ? 50f : 25f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, sector34 ? new Vector2(.055f,.885f) : new Vector2(0.035f, 0.885f),
                sector34 ? new Vector2(.76f,.97f) : new Vector2(0.72f, 0.965f));
            title.color = sector34 ? Sector34Text : new Color(0.9f, 0.96f, 1f, 1f);
            if (sector34) Readable(title, 50f, 36f);
            TMP_Text subtitle = DLWMarketUi.CreateText(overlay.rectTransform, "Subtitle",
                Local("Физическое состояние · активные эффекты · целостность корабля", "Physical condition · active effects · ship integrity", "Fiziksel durum · etkin etkiler · gemi bütünlüğü", "Körperlicher Zustand · aktive Effekte · Schiffsintegrität"),
                sector34 ? 27f : 12f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(subtitle.rectTransform, sector34 ? new Vector2(.055f,.82f) : new Vector2(0.035f, 0.835f),
                sector34 ? new Vector2(.84f,.85f) : new Vector2(0.72f, 0.89f));
            subtitle.color = sector34 ? new Color(.68f,.61f,.50f) : new Color(0.45f, 0.72f, 0.82f);
            if (sector34) Readable(subtitle, 27f, 21f);

            Button close = DLWMarketUi.CreateButton(overlay.rectTransform, "Close", sector34 ? string.Empty : Local("Закрыть", "Close", "Kapat", "Schließen"),
                new Color(0.04f, 0.085f, 0.105f, 1f), Cyan, Close, 14f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, sector34 ? new Vector2(.91f,.865f) : new Vector2(0.79f, 0.845f),
                sector34 ? new Vector2(.975f,.97f) : new Vector2(0.965f, 0.975f));
            if (sector34) ApplySector34Close(close);
            if (sector34) DLWMenuScreenHeader.Attach(overlay.rectTransform,title,close);

            Button statusTab = DLWMarketUi.CreateButton(overlay.rectTransform, "ConditionPageTab", Local("Состояние", "Status", "Durum", "Status"),
                new Color(0.025f, 0.095f, 0.12f, 1f), Cyan, ShowStatusPage, 14f);
            DLWMarketUi.SetAnchors(statusTab.image.rectTransform, sector34 ? new Vector2(.055f,.70f) : new Vector2(0.035f, 0.70f),
                sector34 ? new Vector2(.34f,.79f) : new Vector2(0.27f, 0.83f));
            statusTabImage = statusTab.image;
            Button reputationTab = DLWMarketUi.CreateButton(overlay.rectTransform, "ReputationPageTab", Local("Репутация", "Reputation", "İtibar", "Ruf"),
                new Color(0.035f, 0.055f, 0.075f, 1f), new Color(0.78f, 0.28f, 0.72f, 1f), ShowReputationPage, 14f);
            DLWMarketUi.SetAnchors(reputationTab.image.rectTransform, sector34 ? new Vector2(.355f,.70f) : new Vector2(0.285f, 0.70f),
                sector34 ? new Vector2(.635f,.79f) : new Vector2(0.52f, 0.83f));
            reputationTabImage = reputationTab.image;
            if (sector34)
            {
                ApplySector34Surface(statusTab.image, true); ApplySector34Surface(reputationTab.image, true);
                Readable(statusTab.GetComponentInChildren<TMP_Text>(true), 34f, 26f);
                Readable(reputationTab.GetComponentInChildren<TMP_Text>(true), 34f, 26f);
            }

            RectTransform statusRoot = CreatePage(overlay.rectTransform, "ConditionPage");
            statusPage = statusRoot.gameObject;
            Image carrierPanel = DLWMarketUi.CreatePanel(statusRoot, "CarrierPanel",
                new Color(0.015f, 0.055f, 0.07f, 0.98f), Cyan);
            DLWMarketUi.SetAnchors(carrierPanel.rectTransform, new Vector2(0f, 0f), new Vector2(0.49f, 1f));
            BuildCarrierPanel(carrierPanel.rectTransform);

            Image shipPanel = DLWMarketUi.CreatePanel(statusRoot, "ShipPanel",
                new Color(0.035f, 0.045f, 0.065f, 0.98f), new Color(0.74f, 0.58f, 1f, 1f));
            DLWMarketUi.SetAnchors(shipPanel.rectTransform, new Vector2(0.51f, 0f), new Vector2(1f, 1f));
            BuildShipPanel(shipPanel.rectTransform);

            RectTransform reputationRoot = CreatePage(overlay.rectTransform, "ReputationPage");
            reputationPage = reputationRoot.gameObject;
            BuildReputationPage(reputationRoot);
            ShowStatusPage();

            window.SetActive(false);
            DLWPlayerStatusService.Changed += Refresh;
            DLWPlayerShipHangarService.Changed += Refresh;
            AppSettings.OnLanguageChanged += OnLanguageChanged;
            Refresh();
        }

        private static RectTransform CreatePage(RectTransform parent, string name)
        {
            RectTransform page = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            page.SetParent(parent, false);
            bool slums = parent.gameObject.scene.name == "DLW_ShadowsQuarter";
            DLWMarketUi.SetAnchors(page, slums ? new Vector2(.055f,.07f) : new Vector2(0.035f, 0.045f),
                slums ? new Vector2(.945f,.66f) : new Vector2(0.965f, 0.68f));
            return page;
        }

        private void BuildReputationPage(RectTransform page)
        {
            Color violet = new Color(0.78f, 0.28f, 0.72f, 1f);
            Image summaryPanel = DLWMarketUi.CreatePanel(page, "ReputationSummary",
                new Color(0.035f, 0.025f, 0.06f, 0.98f), violet);
            DLWMarketUi.SetAnchors(summaryPanel.rectTransform, new Vector2(0f, 0f), new Vector2(0.34f, 1f));
            if (sector34) ApplySector34Surface(summaryPanel, false);
            TMP_Text summaryTitle = DLWMarketUi.CreateText(summaryPanel.rectTransform, "Title", Local("Репутация носителя", "Carrier reputation", "Taşıyıcı itibarı", "Träger-Ruf"),
                sector34 ? 36f : 20f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(summaryTitle.rectTransform, new Vector2(0.07f, 0.84f), new Vector2(0.93f, 0.95f));
            summaryTitle.color = sector34 ? Sector34Copper : violet;
            reputationSummary = CreateScrollText(summaryPanel.rectTransform, "Summary", new Vector2(.07f,.10f), new Vector2(.93f,.79f), sector34 ? 30f : 15f);

            Image effectsPanel = DLWMarketUi.CreatePanel(page, "ReputationEffects",
                new Color(0.045f, 0.025f, 0.045f, 0.98f), new Color(1f, 0.34f, 0.48f, 1f));
            DLWMarketUi.SetAnchors(effectsPanel.rectTransform, new Vector2(0.36f, 0f), new Vector2(1f, 1f));
            if (sector34) ApplySector34Surface(effectsPanel, false);
            TMP_Text effectsTitle = DLWMarketUi.CreateText(effectsPanel.rectTransform, "Title", Local("Репутационные эффекты", "Reputation effects", "İtibar etkileri", "Rufeffekte"),
                sector34 ? 36f : 20f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(effectsTitle.rectTransform, new Vector2(0.055f, 0.84f), new Vector2(0.945f, 0.95f));
            effectsTitle.color = sector34 ? Sector34Copper : new Color(1f, 0.42f, 0.55f, 1f);
            reputationEffects = CreateScrollText(effectsPanel.rectTransform, "Effects", new Vector2(.055f,.10f), new Vector2(.945f,.8f), sector34 ? 30f : 16f);
        }

        private void BuildCarrierPanel(RectTransform panel)
        {
            if (sector34) ApplySector34Surface(panel.GetComponent<Image>(), false);
            TMP_Text header = DLWMarketUi.CreateText(panel, "Header", Local("Носитель · капсула", "Carrier · capsule", "Taşıyıcı · kapsül", "Träger · Kapsel"),
                sector34 ? 36f : 20f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(header.rectTransform, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.96f));
            header.color = sector34 ? Sector34Copper : Cyan;
            carrierState = DLWMarketUi.CreateText(panel, "State", string.Empty,
                sector34 ? 30f : 14f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(carrierState.rectTransform, new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.84f));
            carrierHealth = DLWMarketUi.CreateText(panel, "Health", string.Empty,
                sector34 ? 30f : 15f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(carrierHealth.rectTransform, new Vector2(0.06f, 0.63f), new Vector2(0.94f, 0.73f));
            carrierHealthFill = BuildBar(panel, "HealthBar", new Vector2(0.06f, 0.58f), new Vector2(0.94f, 0.63f));

            TMP_Text effectsTitle = DLWMarketUi.CreateText(panel, "EffectsTitle", Local("Активные состояния", "Active conditions", "Etkin durumlar", "Aktive Zustände"),
                sector34 ? 29f : 13f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(effectsTitle.rectTransform, new Vector2(0.06f, 0.47f), new Vector2(0.94f, 0.55f));
            effectsTitle.color = new Color(0.62f, 0.78f, 0.84f, 1f);
            carrierEffects = CreateScrollText(panel, "Effects", new Vector2(.06f,.08f), new Vector2(.94f,.46f), sector34 ? 28f : 15f);
        }

        private void BuildShipPanel(RectTransform panel)
        {
            if (sector34) ApplySector34Surface(panel.GetComponent<Image>(), false);
            TMP_Text header = DLWMarketUi.CreateText(panel, "Header", Local("Активный корабль", "Active ship", "Etkin gemi", "Aktives Schiff"),
                sector34 ? 36f : 20f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(header.rectTransform, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.96f));
            header.color = sector34 ? Sector34Copper : new Color(0.74f, 0.58f, 1f, 1f);
            shipName = DLWMarketUi.CreateText(panel, "ShipName", string.Empty,
                sector34 ? 32f : 16f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(shipName.rectTransform, new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.84f));
            shipHealth = DLWMarketUi.CreateText(panel, "Health", string.Empty,
                sector34 ? 30f : 15f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(shipHealth.rectTransform, new Vector2(0.06f, 0.63f), new Vector2(0.94f, 0.73f));
            shipHealthFill = BuildBar(panel, "HealthBar", new Vector2(0.06f, 0.58f), new Vector2(0.94f, 0.63f));

            TMP_Text effectsTitle = DLWMarketUi.CreateText(panel, "EffectsTitle", Local("Эффекты корабля", "Ship effects", "Gemi etkileri", "Schiffseffekte"),
                sector34 ? 29f : 13f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(effectsTitle.rectTransform, new Vector2(0.06f, 0.47f), new Vector2(0.94f, 0.55f));
            effectsTitle.color = new Color(0.68f, 0.64f, 0.82f, 1f);
            shipEffects = CreateScrollText(panel, "Effects", new Vector2(.06f,.08f), new Vector2(.94f,.46f), sector34 ? 28f : 15f);
        }

        private static Image BuildBar(RectTransform parent, string name, Vector2 minimum, Vector2 maximum)
        {
            Image track = DLWMarketUi.CreateImage(parent, name + "Track", new Color(0.04f, 0.08f, 0.1f, 1f));
            DLWMarketUi.SetAnchors(track.rectTransform, minimum, maximum);
            Image fill = DLWMarketUi.CreateImage(track.rectTransform, name + "Fill", Green);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(2f, 2f);
            fill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            return fill;
        }

        private static string Local(string ru, string en, string tr, string de)
        {
            if (AppSettings.I == null) return ru;
            switch (AppSettings.I.Language)
            {
                case GameLanguage.English: return en;
                case GameLanguage.Turkish: return tr;
                case GameLanguage.German: return de;
                default: return ru;
            }
        }

        private static void Readable(TMP_Text text, float maximum, float minimum)
        {
            if (text == null) return;
            DLWCharacterSelectionMenuSkin.ApplyFont(text);
            text.fontSize = text.fontSizeMax = maximum; text.fontSizeMin = minimum;
            text.enableAutoSizing = true; text.raycastTarget = false;
        }

        private static void ApplySector34Surface(Image image, bool button)
        {
            if (image == null) return;
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            image.overrideSprite = null;
            image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/" + (button ? "button" : "panel"));
            image.type = Image.Type.Sliced; image.color = Color.white;
            if (image.GetComponent<Outline>() is Outline outline) outline.enabled = false;
            foreach (Shadow shadow in image.GetComponents<Shadow>()) shadow.enabled = false;
        }

        private static void ApplySector34Close(Button button)
        {
            if (button == null) return;
            ApplySector34Surface(button.image, true);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.gameObject.SetActive(false);
            DLWSector34CloseGlyph glyph = button.transform.Find("StatusCloseGlyph")?.GetComponent<DLWSector34CloseGlyph>();
            if (glyph == null)
            {
                glyph = new GameObject("StatusCloseGlyph", typeof(RectTransform), typeof(CanvasRenderer),
                    typeof(DLWSector34CloseGlyph)).GetComponent<DLWSector34CloseGlyph>();
                glyph.transform.SetParent(button.transform, false);
            }
            glyph.color = Sector34Copper; glyph.raycastTarget = false;
            glyph.rectTransform.anchorMin = glyph.rectTransform.anchorMax = new Vector2(.5f, .5f);
            glyph.rectTransform.sizeDelta = new Vector2(44f, 44f);
        }

        private static TMP_Text CreateScrollText(RectTransform parent, string name, Vector2 minimum, Vector2 maximum,
            float size)
        {
            RectTransform viewport = new GameObject(name + "Viewport", typeof(RectTransform), typeof(Image),
                typeof(RectMask2D), typeof(ScrollRect)).GetComponent<RectTransform>();
            viewport.SetParent(parent, false);
            DLWMarketUi.SetAnchors(viewport, minimum, maximum);
            Image viewportImage = viewport.GetComponent<Image>();
            viewportImage.color = new Color(0f, 0f, 0f, .035f);
            viewportImage.raycastTarget = true;
            TMP_Text text = DLWMarketUi.CreateText(viewport, name, string.Empty, size, FontStyles.Normal,
                TextAlignmentOptions.TopLeft);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.margin = new Vector4(8f, 6f, 8f, 8f);
            text.raycastTarget = false;
            if (parent.gameObject.scene.name == "DLW_ShadowsQuarter")
            {
                DLWCharacterSelectionMenuSkin.ApplyFont(text);
                // Scroll content must keep its intended reading size: shrinking TMP text
                // invalidates ContentSizeFitter's height and makes long effects unreadable.
                text.enableAutoSizing = false;
                text.fontSize = text.fontSizeMin = text.fontSizeMax = size;
                text.color = Sector34Text;
            }
            text.rectTransform.anchorMin = new Vector2(0f, 1f); text.rectTransform.anchorMax = new Vector2(1f, 1f);
            text.rectTransform.pivot = new Vector2(.5f, 1f);
            text.rectTransform.anchoredPosition = Vector2.zero;
            text.rectTransform.sizeDelta = Vector2.zero;
            text.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect scroll = viewport.GetComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = text.rectTransform; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 42f;
            return text;
        }

        private void ShowStatusPage()
        {
            if (statusPage != null) statusPage.SetActive(true);
            if (reputationPage != null) reputationPage.SetActive(false);
            if (statusTabImage != null) statusTabImage.color = sector34 ? Color.white : new Color(.78f, .96f, 1f, 1f);
            if (reputationTabImage != null) reputationTabImage.color = sector34 ? new Color(.72f,.68f,.60f) : new Color(.82f, .88f, .92f, 1f);
        }

        private void ShowReputationPage()
        {
            if (statusPage != null) statusPage.SetActive(false);
            if (reputationPage != null) reputationPage.SetActive(true);
            if (statusTabImage != null) statusTabImage.color = sector34 ? new Color(.72f,.68f,.60f) : new Color(.82f, .88f, .92f, 1f);
            if (reputationTabImage != null) reputationTabImage.color = sector34 ? Color.white : new Color(1f, .80f, 1f, 1f);
            Refresh();
        }

        private void Toggle()
        {
            window.SetActive(!window.activeSelf);
            if (window.activeSelf)
            {
                window.transform.SetAsLastSibling();
                Refresh();
            }
        }

        private void Close() => window.SetActive(false);

        private void OnLanguageChanged(GameLanguage language)
        {
            if (window == null) return;
            if (window.transform.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text title)
                title.text = Local("Состояние носителя", "Carrier status", "Taşıyıcı durumu", "Trägerstatus");
            if (window.transform.Find("Subtitle")?.GetComponent<TMP_Text>() is TMP_Text subtitle)
                subtitle.text = Local("Физическое состояние · активные эффекты · целостность корабля", "Physical condition · active effects · ship integrity", "Fiziksel durum · etkin etkiler · gemi bütünlüğü", "Körperlicher Zustand · aktive Effekte · Schiffsintegrität");
            if (window.transform.Find("ConditionPageTab")?.GetComponentInChildren<TMP_Text>(true) is TMP_Text condition)
                condition.text = Local("Состояние", "Status", "Durum", "Status");
            if (window.transform.Find("ReputationPageTab")?.GetComponentInChildren<TMP_Text>(true) is TMP_Text reputation)
                reputation.text = Local("Репутация", "Reputation", "İtibar", "Ruf");
            SetStaticLabel("ConditionPage/CarrierPanel/Header", Local("Носитель · капсула", "Carrier · capsule", "Taşıyıcı · kapsül", "Träger · Kapsel"));
            SetStaticLabel("ConditionPage/CarrierPanel/EffectsTitle", Local("Активные состояния", "Active conditions", "Etkin durumlar", "Aktive Zustände"));
            SetStaticLabel("ConditionPage/ShipPanel/Header", Local("Активный корабль", "Active ship", "Etkin gemi", "Aktives Schiff"));
            SetStaticLabel("ConditionPage/ShipPanel/EffectsTitle", Local("Эффекты корабля", "Ship effects", "Gemi etkileri", "Schiffseffekte"));
            SetStaticLabel("ReputationPage/ReputationSummary/Title", Local("Репутация носителя", "Carrier reputation", "Taşıyıcı itibarı", "Träger-Ruf"));
            SetStaticLabel("ReputationPage/ReputationEffects/Title", Local("Репутационные эффекты", "Reputation effects", "İtibar etkileri", "Rufeffekte"));
            Refresh();
        }

        private void SetStaticLabel(string path, string value)
        {
            if (window?.transform.Find(path)?.GetComponent<TMP_Text>() is TMP_Text label) label.text = value;
        }

        private void Refresh()
        {
            DLWOnlinePlayerStatusSnapshot status = DLWPlayerStatusService.Current;
            float carrierMaximum = Mathf.Max(1f, status.carrier.maximumHealth);
            float carrier01 = Mathf.Clamp01(status.carrier.health / carrierMaximum);
            carrierHealth.text = Local("Целостность носителя", "Carrier integrity", "Taşıyıcı bütünlüğü", "Trägerintegrität") + "  ·  " + Mathf.CeilToInt(status.carrier.health) + "/" +
                Mathf.CeilToInt(carrierMaximum);
            SetBar(carrierHealthFill, carrier01);

            DLWOnlinePlayerEffectSnapshot contamination =
                DLWPlayerStatusService.FindEffect(DLWPlayerStatusService.CorrosionContaminationId);
            if (contamination == null)
            {
                carrierState.text = Local("Состояние · стабильно", "Condition · stable", "Durum · stabil", "Zustand · stabil");
                carrierState.color = Green;
                carrierEffects.text = Local("Нарушений не обнаружено\n\nНоситель не несёт активных бафов или дебафов.",
                    "No anomalies detected\n\nThe carrier has no active buffs or debuffs.",
                    "Anormallik algılanmadı\n\nTaşıyıcıda etkin güçlendirme veya zayıflatma yok.",
                    "Keine Anomalien erkannt\n\nDer Träger hat keine aktiven Stärkungen oder Schwächungen.");
                carrierEffects.color = new Color(0.65f, 0.78f, 0.82f, 1f);
            }
            else
            {
                carrierState.text = Local("Состояние", "Condition", "Durum", "Zustand") + "  ·  " + ContaminationStage(contamination.stacks);
                carrierState.color = Red;
                carrierEffects.text = "<color=#FF4B45><b>" + Local("Загрязнение коррозией", "Corrosion contamination", "Korozyon bulaşması", "Korrosionskontamination") + "</b></color>\n" +
                    Local("Стадия", "Stage", "Aşama", "Stufe") + "  " + contamination.stacks + "/" + Mathf.Max(1, contamination.maximumStacks) +
                    "\n\n" + Local("Чужеродная техномагическая материя закрепилась на носителе. Эффект сохраняется в online-мире до будущего очищения.",
                        "Foreign technomagical matter has attached to the carrier. The effect remains in the online world until a future cleansing.",
                        "Yabancı teknomajik madde taşıyıcıya yerleşti. Etki gelecekteki arınmaya kadar çevrimiçi dünyada sürer.",
                        "Fremde technomagische Materie hat sich am Träger festgesetzt. Der Effekt bleibt bis zu einer späteren Reinigung in der Online-Welt bestehen.");
                carrierEffects.color = new Color(0.92f, 0.9f, 0.88f, 1f);
            }

            RefreshReputation();

            DLWPlayerShipSlotRecord active = DLWPlayerShipHangarService.ActiveShip;
            DLWPlayerShipDefinition definition = DLWPlayerShipHangarService.ActiveShipDefinition;
            if (active == null || definition == null)
            {
                shipName.text = Local("Корабль не выбран", "No ship selected", "Gemi seçilmedi", "Kein Schiff ausgewählt");
                shipHealth.text = Local("Капсула работает как носитель", "The capsule acts as the carrier", "Kapsül taşıyıcı olarak çalışıyor", "Die Kapsel fungiert als Träger");
                SetBar(shipHealthFill, 0f);
                shipEffects.text = Local("Эффекты отсутствуют\n\nВыберите корабль, чтобы видеть состояние корпуса и его модификаторы.",
                    "No effects\n\nSelect a ship to see hull condition and modifiers.",
                    "Etki yok\n\nGövde durumunu ve değiştiricileri görmek için bir gemi seçin.",
                    "Keine Effekte\n\nWähle ein Schiff, um Rumpfzustand und Modifikatoren zu sehen.");
                shipEffects.color = new Color(0.62f, 0.7f, 0.78f, 1f);
                return;
            }

            float shipMaximum = Mathf.Max(1f, definition.MaximumHealth);
            float ship01 = Mathf.Clamp01(active.health / shipMaximum);
            shipName.text = definition.DisplayName + "  ·  " + definition.ClassLabel;
            shipHealth.text = Local("Целостность корпуса", "Hull integrity", "Gövde bütünlüğü", "Rumpfintegrität") + "  ·  " + Mathf.CeilToInt(active.health) + "/" +
                Mathf.CeilToInt(shipMaximum);
            SetBar(shipHealthFill, ship01);
            shipEffects.text = Local("Нарушений не обнаружено\n\nОтдельные бафы и дебафы корабля будут отображаться в этом блоке.",
                "No anomalies detected\n\nShip-specific buffs and debuffs will appear here.",
                "Anormallik algılanmadı\n\nGeminin güçlendirme ve zayıflatmaları burada görünür.",
                "Keine Anomalien erkannt\n\nSchiffsspezifische Stärkungen und Schwächungen erscheinen hier.");
            shipEffects.color = new Color(0.65f, 0.74f, 0.82f, 1f);
        }

        private void RefreshReputation()
        {
            DLWOnlinePlayerEffectSnapshot dirtyDealings =
                DLWPlayerStatusService.FindReputationEffect(DLWPlayerStatusService.DirtyDealingsId);
            if (dirtyDealings == null)
            {
                reputationSummary.text = "<color=#59EB98><b>" + Local("Общий статус · чист", "Overall status · clear", "Genel durum · temiz", "Gesamtstatus · sauber") + "</b></color>\n\n" +
                    Local("Компрометирующих связей пока не обнаружено.\n\nЗдесь будут отображаться отношения с Империей, фракциями и отдельными организациями.",
                        "No compromising connections have been detected.\n\nRelations with the Empire, factions and organizations will appear here.",
                        "Henüz şüpheli bağlantı tespit edilmedi.\n\nİmparatorluk, fraksiyonlar ve kuruluşlarla ilişkiler burada görünür.",
                        "Noch wurden keine kompromittierenden Verbindungen festgestellt.\n\nBeziehungen zum Imperium, Fraktionen und Organisationen erscheinen hier.");
                reputationEffects.text = Local("Активных репутационных эффектов нет\n\nПребывание в особых секторах и будущие решения игрока смогут изменить отношение окружающих.",
                    "No active reputation effects\n\nTime in special sectors and future decisions can change how others respond.",
                    "Etkin itibar etkisi yok\n\nÖzel sektörlerde geçirilen zaman ve gelecekteki kararlar çevrenin tavrını değiştirebilir.",
                    "Keine aktiven Rufeffekte\n\nAufenthalte in besonderen Sektoren und künftige Entscheidungen können die Reaktion anderer verändern.");
                return;
            }

            int stage = Mathf.Clamp(dirtyDealings.stacks, 1, 5);
            reputationSummary.text = "<color=#FF6578><b>" + Local("Общий статус · сомнительный", "Overall status · questionable", "Genel durum · şüpheli", "Gesamtstatus · fragwürdig") + "</b></color>\n\n" +
                Local("Зафиксировано длительное присутствие в Секторе Теней №34.", "Extended presence in Shadows Sector 34 has been recorded.", "Gölgeler Sektörü 34'te uzun süreli bulunma kaydedildi.", "Ein längerer Aufenthalt im Schattensektor 34 wurde erfasst.") + "\n\n" +
                Local("Уровень компрометации", "Compromise level", "Uzlaşma seviyesi", "Kompromittierungsstufe") + "\n" + stage + "/" + Mathf.Max(1, dirtyDealings.maximumStacks) +
                "  ·  " + DirtyDealingsStage(stage);
            reputationEffects.text = "<color=#FF526C><b>" + Local("Грязные делишки", "Dirty dealings", "Kirli işler", "Schmutzige Geschäfte") + "</b></color>\n" +
                Local("Репутационный дебаф · уровень", "Reputation debuff · level", "İtibar zayıflatması · seviye", "Rufschwächung · Stufe") + " " + stage + "/" +
                Mathf.Max(1, dirtyDealings.maximumStacks) + "\n\n" +
                Local("Время в Секторе Теней", "Time in Shadows Sector", "Gölgeler Sektöründeki süre", "Zeit im Schattensektor") + "  ·  " + FormatDuration(dirtyDealings.accumulatedSeconds) + "\n\n" +
                Local("Нелегальные маршруты оставляют след в имперских реестрах. Пока эффект является заготовкой: позже он повлияет на торговлю, лицензии, проверки и отношение отдельных фракций.\n\nЭффект сохраняется после выхода из сектора.",
                    "Illegal routes leave a trace in Imperial records. This effect is currently preparatory: it will later affect trade, licences, inspections and some faction relations.\n\nThe effect persists after leaving the sector.",
                    "Yasadışı rotalar İmparatorluk kayıtlarında iz bırakır. Bu etki şimdilik hazırlık aşamasındadır: ileride ticareti, lisansları, denetimleri ve bazı fraksiyon ilişkilerini etkiler.\n\nEtki sektörden çıktıktan sonra da sürer.",
                    "Illegale Routen hinterlassen Spuren in imperialen Registern. Dieser Effekt ist derzeit vorbereitend: Später beeinflusst er Handel, Lizenzen, Kontrollen und einige Fraktionsbeziehungen.\n\nDer Effekt bleibt nach dem Verlassen des Sektors bestehen.");
        }

        private static string DirtyDealingsStage(int stage)
        {
            switch (Mathf.Clamp(stage, 1, 5))
            {
                case 1: return Local("Замечен в Тенях", "Seen in the Shadows", "Gölgelerde görüldü", "In den Schatten gesehen");
                case 2: return Local("Сомнительные связи", "Questionable ties", "Şüpheli bağlar", "Fragwürdige Verbindungen");
                case 3: return Local("Подпольные контакты", "Underground contacts", "Yeraltı bağlantıları", "Untergrundkontakte");
                case 4: return Local("Связи с теневой сетью", "Ties to the shadow network", "Gölge ağı bağları", "Verbindungen zum Schattendienst");
                default: return Local("Чёрная метка канцелярии", "Chancellery black mark", "Kançılarya kara işareti", "Schwarze Marke der Kanzlei");
            }
        }

        private static string FormatDuration(double totalSeconds)
        {
            int seconds = Mathf.Max(0, Mathf.FloorToInt((float)totalSeconds));
            int hours = seconds / 3600;
            int minutes = seconds % 3600 / 60;
            int remainder = seconds % 60;
            if (hours > 0) return hours + " " + Local("ч", "h", "sa", "Std.") + " " + minutes + " " + Local("мин", "min", "dk", "Min.");
            if (minutes > 0) return minutes + " " + Local("мин", "min", "dk", "Min.") + " " + remainder + " " + Local("с", "s", "sn", "Sek.");
            return remainder + " " + Local("с", "s", "sn", "Sek.");
        }

        private static string ContaminationStage(int stacks)
        {
            switch (Mathf.Clamp(stacks, 1, 5))
            {
                case 1: return Local("Следы загрязнения", "Contamination traces", "Bulaşma izleri", "Kontaminationsspuren");
                case 2: return Local("Загрязнение", "Contamination", "Bulaşma", "Kontamination");
                case 3: return Local("Инфильтрация", "Infiltration", "Sızma", "Infiltration");
                case 4: return Local("Глубокое заражение", "Deep infection", "Derin bulaşma", "Tiefe Infektion");
                default: return Local("Критическая ассимиляция", "Critical assimilation", "Kritik asimilasyon", "Kritische Assimilation");
            }
        }

        private static void SetBar(Image fill, float amount)
        {
            if (fill == null) return;
            float value = Mathf.Clamp01(amount);
            fill.rectTransform.anchorMax = new Vector2(value, 1f);
            fill.color = Color.Lerp(Red, Green, value);
        }

        private void OnDestroy()
        {
            DLWPlayerStatusService.Changed -= Refresh;
            DLWPlayerShipHangarService.Changed -= Refresh;
            AppSettings.OnLanguageChanged -= OnLanguageChanged;
            if (detachedWindow && window != null) Destroy(window);
        }
    }
}
