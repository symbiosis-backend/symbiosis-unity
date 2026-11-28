using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Candidate tablet-only presentation for the Dynasty: Legacy settings page.
    /// It only restyles the real SettingsMenuUI controls; all actions stay owned by SettingsMenuUI.
    /// </summary>
    internal static class DLWMainMenuSettingsSkin
    {
        private const string RootName = "DynastyTabletSettingsSkin";
        private const string PanelShellPath = "DynastyLegacy/MainMenuSettingsV02/panel-shell";
        private const string ControlShellPath = "DynastyLegacy/MainMenuSettingsV02/control-shell";
        private const string FontPath = "DynastyLegacy/FirstPageV08/FirstPageSans";

        private static readonly Color Graphite = new Color(.035f, .055f, .062f, 1f);
        private static readonly Color GraphiteRaised = new Color(.075f, .095f, .102f, 1f);
        private static readonly Color GraphiteDanger = new Color(.82f, .69f, .63f, 1f);
        private static readonly Color Amber = new Color(.94f, .69f, .31f, 1f);
        private static readonly Color Ivory = new Color(.94f, .93f, .87f, 1f);
        private static readonly Color Muted = new Color(.58f, .68f, .69f, 1f);
        private static TMP_FontAsset settingsFont;

        internal static void Apply(
            RectTransform page,
            Image pageSurface,
            Image overlaySurface,
            Button sound,
            Button music,
            Button vibration,
            Button hints,
            Button russian,
            Button english,
            Button turkish,
            Button german,
            Button changeProfile,
            Button logout,
            Button deleteAccount,
            Button guide,
            Button close,
            bool soundEnabled,
            bool musicEnabled,
            bool vibrationEnabled,
            bool hintsEnabled,
            GameLanguage language)
        {
            if (page == null)
                return;

            ResolveSafeViewport(page, out Vector2 viewportCenter, out Vector2 viewportSize);
            SetRect(page, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                viewportCenter, viewportSize);
            page.localScale = Vector3.one;

            float width = viewportSize.x;
            float height = viewportSize.y;
            const float horizontalMargin = 60f;
            const float cardGap = 20f;
            const float accountGap = 24f;
            float cardWidth = Mathf.Max(1f, (width - horizontalMargin * 2f - cardGap * 3f) / 4f);
            float accountWidth = Mathf.Max(1f, (width - horizontalMargin * 2f - accountGap) / 2f);
            float firstCardX = -width * .5f + horizontalMargin + cardWidth * .5f;
            float firstAccountX = -width * .5f + horizontalMargin + accountWidth * .5f;
            float toggleY = height * .5f - height * .29f;
            float languageY = height * .5f - height * .50f;
            float accountY = height * .5f - height * .70f;
            float guideY = height * .5f - height * .87f;

            if (overlaySurface != null)
            {
                overlaySurface.enabled = true;
                overlaySurface.sprite = null;
                overlaySurface.color = Color.clear;
                overlaySurface.raycastTarget = true;
            }

            if (pageSurface != null)
            {
                pageSurface.enabled = true;
                pageSurface.sprite = null;
                pageSurface.color = Color.clear;
                pageSurface.raycastTarget = true;
                SetChildActive(pageSurface.transform, "GlassSurface", false);
            }

            RectTransform skin = EnsureRect(page, RootName);
            skin.gameObject.SetActive(true);
            Stretch(skin);
            skin.SetAsFirstSibling();

            Image panel = EnsureImage(skin, "OpaquePanel");
            Stretch(panel.rectTransform);
            panel.sprite = global::DownloadedResources.Load<Sprite>(PanelShellPath);
            panel.type = Image.Type.Simple;
            panel.preserveAspect = false;
            panel.color = panel.sprite != null ? Color.white : Graphite;
            panel.raycastTarget = false;

            Image headerLine = EnsureImage(skin, "HeaderAmberRule");
            SetTopLeft(headerLine.rectTransform, horizontalMargin, 88f, width - horizontalMargin * 2f, 2f);
            headerLine.sprite = null;
            headerLine.color = new Color(Amber.r, Amber.g, Amber.b, .72f);
            headerLine.raycastTarget = false;

            Image footerLine = EnsureImage(skin, "FooterAmberRule");
            SetTopLeft(footerLine.rectTransform, horizontalMargin, height - 36f,
                width - horizontalMargin * 2f, 2f);
            footerLine.sprite = null;
            footerLine.color = new Color(Amber.r, Amber.g, Amber.b, .48f);
            footerLine.raycastTarget = false;

            TMP_Text title = page.Find("DynastySettingsTitle")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                title.gameObject.SetActive(true);
                title.text = GameLocalization.Text("main.info.settings.title");
                ConfigureText(title, 34f, FontStyles.Bold, TextAlignmentOptions.Left, Ivory);
                title.fontSizeMin = 28f;
                SetTopLeft(title.rectTransform, horizontalMargin, 28f, 330f, 46f);
            }

            TMP_Text subtitle = EnsureText(skin, "SettingsSubtitle");
            subtitle.text = GameLocalization.Text("dlw.settings.subtitle");
            ConfigureText(subtitle, 15f, FontStyles.Normal, TextAlignmentOptions.Left, Muted);
            SetTopLeft(subtitle.rectTransform, 450f, 46f, Mathf.Max(220f, width - 610f), 22f);

            ConfigureSectionLabel(skin, "ControlsSection", "dlw.settings.section.controls",
                height * .17f, width, horizontalMargin);
            ConfigureSectionLabel(skin, "LanguageSection", "dlw.settings.section.language",
                height * .39f, width, horizontalMargin);
            ConfigureSectionLabel(skin, "AccountSection", "dlw.settings.section.account",
                height * .60f, width, horizontalMargin);

            float[] cardX = new float[4];
            for (int i = 0; i < cardX.Length; i++)
                cardX[i] = firstCardX + i * (cardWidth + cardGap);
            StyleToggle(sound, cardX[0], toggleY, cardWidth, 104f, "settings.sound", soundEnabled);
            StyleToggle(music, cardX[1], toggleY, cardWidth, 104f, "settings.music", musicEnabled);
            StyleToggle(vibration, cardX[2], toggleY, cardWidth, 104f, "settings.vibration", vibrationEnabled);
            StyleToggle(hints, cardX[3], toggleY, cardWidth, 104f, "dlw.settings.info_hints", hintsEnabled);

            StyleLanguage(russian, cardX[0], languageY, cardWidth, 88f, "settings.language_ru",
                "Mahjong/Sprites/RuButton", language == GameLanguage.Russian);
            StyleLanguage(english, cardX[1], languageY, cardWidth, 88f, "settings.language_en",
                "Mahjong/Sprites/EngButton", language == GameLanguage.English);
            StyleLanguage(turkish, cardX[2], languageY, cardWidth, 88f, "settings.language_tr",
                "Mahjong/Sprites/TrButton", language == GameLanguage.Turkish);
            StyleLanguage(german, cardX[3], languageY, cardWidth, 88f, "settings.language_de",
                "Mahjong/Sprites/ButtonDE", language == GameLanguage.German);

            if(changeProfile!=null)changeProfile.gameObject.SetActive(false);
            StyleAction(logout, firstAccountX, accountY,
                accountWidth, "settings.logout", false, 80f);
            StyleAction(deleteAccount, firstAccountX + accountWidth + accountGap, accountY,
                accountWidth, "dlw.settings.delete_account", true, 80f);
            StyleAction(guide, 0f, guideY, Mathf.Min(600f, width - horizontalMargin * 2f),
                "dlw.main.change_guide", false, 64f);
            StyleClose(close);

            SetReveal(page, 1f);
        }

        internal static void Deactivate(RectTransform page, params Button[] buttons)
        {
            if (page == null)
                return;

            Transform root = page.Find(RootName);
            if (root != null)
                root.gameObject.SetActive(false);

            if (buttons != null)
            {
                for (int i = 0; i < buttons.Length; i++)
                {
                    Button button = buttons[i];
                    if (button == null)
                        continue;

                    button.transform.localScale = Vector3.one;
                    SetChildActive(button.transform, "SettingsState", false);
                    SetChildActive(button.transform, "SettingsStatusDot", false);
                    SetChildActive(button.transform, "SettingsFlag", false);
                    SetChildActive(button.transform, "SettingsSelection", false);
                    SetChildActive(button.transform, "SettingsAccent", false);
                    SetChildActive(button.transform, "SettingsCloseGlyph", false);
                    TMP_Text label = FindPrimaryLabel(button);
                    if (label != null)
                        label.gameObject.SetActive(true);
                    ResetCanvasGroup(button.transform);
                }
            }

            TMP_Text title = page.Find("DynastySettingsTitle")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                title.fontSize = 56f;
                title.fontSizeMin = 49f;
                title.fontSizeMax = 56f;
                title.fontStyle = FontStyles.Bold;
                title.alignment = TextAlignmentOptions.MidlineLeft;
                MainLobbyButtonStyle.ApplyFont(title);
                SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(.75f, 1f),
                    new Vector2(0f, 1f), new Vector2(60f, -38f), new Vector2(-60f, 94f));
                ResetCanvasGroup(title.transform);
            }
            page.localScale = Vector3.one;
        }

        /// <summary>
        /// Called by DLWAnimatedMainMenuRuntime while the page is opening or closing.
        /// Progress is visual visibility: 0 = hidden, 1 = fully shown. Passing it backwards
        /// naturally reverses the row order without changing the page root transform.
        /// </summary>
        internal static void SetReveal(RectTransform page, float progress)
        {
            if (page == null)
                return;

            progress = Mathf.Clamp01(progress);
            SetRevealValue(page.Find(RootName), progress, 0f, .20f, false);
            SetRevealValue(page.Find("DynastySettingsTitle"), progress, .04f, .24f, false);
            SetRevealValue(page.Find(RootName + "/SettingsSubtitle"), progress, .07f, .25f, false);
            SetRevealValue(page.Find("BtnClose"), progress, .08f, .27f, true);

            SetRevealValue(page.Find("BtnSound"), progress, .14f, .38f, true);
            SetRevealValue(page.Find("BtnMusic"), progress, .18f, .42f, true);
            SetRevealValue(page.Find("BtnVibration"), progress, .22f, .46f, true);
            SetRevealValue(page.Find("BtnInfoHints"), progress, .26f, .50f, true);

            SetRevealValue(page.Find("BtnLanguageRU"), progress, .34f, .56f, true);
            SetRevealValue(page.Find("BtnLanguageEN"), progress, .38f, .60f, true);
            SetRevealValue(page.Find("BtnLanguageTR"), progress, .42f, .64f, true);
            SetRevealValue(page.Find("BtnLanguageDE"), progress, .46f, .68f, true);

            SetRevealValue(page.Find("BtnChangeProfile"), progress, .52f, .74f, true);
            SetRevealValue(page.Find("BtnLogoutProfile"), progress, .57f, .79f, true);
            SetRevealValue(page.Find("BtnDeleteAccount"), progress, .62f, .84f, true);
            SetRevealValue(page.Find("ChangeGuide"), progress, .70f, .94f, true);
        }

        private static void ConfigureSectionLabel(RectTransform root, string name, string key,
            float top, float viewportWidth, float horizontalMargin)
        {
            TMP_Text label = EnsureText(root, name);
            label.text = GameLocalization.Text(key);
            ConfigureText(label, 14f, FontStyles.Bold, TextAlignmentOptions.Left, Amber);
            SetTopLeft(label.rectTransform, horizontalMargin, top,
                viewportWidth - horizontalMargin * 2f, 20f);
        }

        private static void StyleToggle(Button button, float x, float y, float width, float height,
            string labelKey, bool enabled)
        {
            if (button == null)
                return;

            SetCentered(button.image.rectTransform, new Vector2(x, y), new Vector2(width, height));
            StyleControlSurface(button, enabled ? Color.white : new Color(.76f, .79f, .78f, 1f));
            SetChildActive(button.transform, "SettingToggleIcon", false);

            TMP_Text label = FindPrimaryLabel(button);
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.text = GameLocalization.Text(labelKey);
                ConfigureText(label, 23f, FontStyles.Bold, TextAlignmentOptions.Left, Ivory);
                SetAnchors(label.rectTransform, new Vector2(.08f, .38f), new Vector2(.70f, .86f), Vector2.zero, Vector2.zero);
            }

            TMP_Text state = EnsureText((RectTransform)button.transform, "SettingsState");
            state.gameObject.SetActive(true);
            state.text = GameLocalization.Text(enabled ? "dlw.settings.state.on" : "dlw.settings.state.off");
            ConfigureText(state, 20f, FontStyles.Bold, TextAlignmentOptions.Right, enabled ? Amber : Muted);
            SetAnchors(state.rectTransform, new Vector2(.63f, .18f), new Vector2(.91f, .72f), Vector2.zero, Vector2.zero);

            Image dot = EnsureImage((RectTransform)button.transform, "SettingsStatusDot");
            dot.gameObject.SetActive(true);
            SetAnchors(dot.rectTransform, new Vector2(.08f, .16f), new Vector2(.115f, .25f), Vector2.zero, Vector2.zero);
            dot.sprite = null;
            dot.color = enabled ? Amber : new Color(.27f, .33f, .34f, 1f);
            dot.raycastTarget = false;
        }

        private static void StyleLanguage(Button button, float x, float y, float width, float height,
            string labelKey, string flagPath, bool selected)
        {
            if (button == null)
                return;

            SetCentered(button.image.rectTransform, new Vector2(x, y), new Vector2(width, height));
            StyleControlSurface(button, selected ? Color.white : new Color(.72f, .75f, .74f, 1f));

            Image flag = EnsureImage((RectTransform)button.transform, "SettingsFlag");
            flag.gameObject.SetActive(true);
            flag.sprite = global::DownloadedResources.Load<Sprite>(flagPath);
            flag.preserveAspect = true;
            flag.color = selected ? Color.white : new Color(.75f, .78f, .78f, .58f);
            flag.raycastTarget = false;
            SetAnchors(flag.rectTransform, new Vector2(.08f, .22f), new Vector2(.32f, .78f), Vector2.zero, Vector2.zero);

            TMP_Text label = FindPrimaryLabel(button);
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.text = GameLocalization.Text(labelKey);
                ConfigureText(label, 22f, selected ? FontStyles.Bold : FontStyles.Normal,
                    TextAlignmentOptions.Left, selected ? Ivory : Muted);
                SetAnchors(label.rectTransform, new Vector2(.39f, .12f), new Vector2(.91f, .88f), Vector2.zero, Vector2.zero);
            }

            Image selection = EnsureImage((RectTransform)button.transform, "SettingsSelection");
            selection.gameObject.SetActive(true);
            selection.sprite = null;
            selection.color = selected ? Amber : new Color(.22f, .28f, .29f, .7f);
            selection.raycastTarget = false;
            SetAnchors(selection.rectTransform, new Vector2(.05f, .05f), new Vector2(.95f, .075f), Vector2.zero, Vector2.zero);
        }

        private static void StyleAction(Button button, float x, float y, float width, string labelKey, bool danger, float height = 72f)
        {
            if (button == null)
                return;

            SetCentered(button.image.rectTransform, new Vector2(x, y), new Vector2(width, height));
            button.image.overrideSprite = null;
            button.image.sprite = global::DownloadedResources.Load<Sprite>(ControlShellPath);
            button.image.type = Image.Type.Simple;
            button.image.preserveAspect = false;
            button.image.color = danger ? GraphiteDanger : Color.white;
            button.image.raycastTarget = true;
            ConfigureButtonTransition(button);

            TMP_Text label = FindPrimaryLabel(button);
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.text = GameLocalization.Text(labelKey);
                ConfigureText(label, 22f, FontStyles.Bold, TextAlignmentOptions.Center, danger ? new Color(1f, .72f, .57f) : Ivory);
                SetAnchors(label.rectTransform, new Vector2(.07f, .12f), new Vector2(.93f, .88f), Vector2.zero, Vector2.zero);
            }

            Image accent = EnsureImage((RectTransform)button.transform, "SettingsAccent");
            accent.gameObject.SetActive(true);
            accent.sprite = null;
            accent.color = danger ? new Color(.72f, .43f, .31f, .80f) : new Color(Amber.r, Amber.g, Amber.b, .75f);
            accent.raycastTarget = false;
            SetAnchors(accent.rectTransform, new Vector2(.04f, .24f), new Vector2(.05f, .76f), Vector2.zero, Vector2.zero);
        }

        private static void StyleClose(Button close)
        {
            if (close == null)
                return;

            RectTransform rect = close.image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-30f, -24f);
            rect.sizeDelta = new Vector2(70f, 60f);
            close.image.overrideSprite = null;
            close.image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/PostLoginV01/corner-shell");
            close.image.type = Image.Type.Simple;
            close.image.preserveAspect = false;
            close.image.color = Color.white;
            close.image.raycastTarget = true;
            ConfigureButtonTransition(close);

            TMP_Text label = FindPrimaryLabel(close);
            if (label != null)
                label.gameObject.SetActive(false);

            Transform oldIcon = close.transform.Find("TabletCloseIcon");
            if (oldIcon != null)
                oldIcon.gameObject.SetActive(false);

            TMP_Text closeGlyph = EnsureText((RectTransform)close.transform, "SettingsCloseGlyph");
            closeGlyph.text = "×";
            ConfigureText(closeGlyph, 38f, FontStyles.Normal, TextAlignmentOptions.Center, Amber);
            Stretch(closeGlyph.rectTransform);
        }

        private static void StyleControlSurface(Button button, Color tint)
        {
            button.image.overrideSprite = null;
            button.image.sprite = global::DownloadedResources.Load<Sprite>(ControlShellPath);
            button.image.type = Image.Type.Simple;
            button.image.preserveAspect = false;
            button.image.color = button.image.sprite != null ? tint : GraphiteRaised;
            button.image.raycastTarget = true;
            SetChildActive(button.transform, "GlassSurface", false);
            ConfigureButtonTransition(button);
        }

        private static void ConfigureButtonTransition(Button button)
        {
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(.76f, .76f, .76f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(.4f, .4f, .4f, .65f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
        }

        private static TMP_Text FindPrimaryLabel(Button button)
        {
            if (button == null)
                return null;

            TMP_Text[] labels = button.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                string name = labels[i].gameObject.name;
                if (name != "SettingsState" && name != "SettingsCloseGlyph")
                    return labels[i];
            }
            return null;
        }

        private static void ConfigureText(TMP_Text text, float size, FontStyles style,
            TextAlignmentOptions alignment, Color color)
        {
            if (text == null)
                return;

            TMP_FontAsset font = ResolveFont();
            if (font != null)
            {
                text.font = font;
                text.fontSharedMaterial = font.material;
            }
            else
            {
                MainLobbyButtonStyle.ApplyFont(text);
            }

            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Max(12f, size - 7f);
            text.fontSizeMax = size;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
        }

        private static TMP_FontAsset ResolveFont()
        {
            if (settingsFont != null)
                return settingsFont;

            Font source = global::DownloadedResources.Load<Font>(FontPath);
            if (source == null)
                return null;

            settingsFont = TMP_FontAsset.CreateFontAsset(source);
            settingsFont.name = "DLW Settings Sans Runtime";
            settingsFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            LocalizedTextStyle.EnsureRuntimeFallbacks(settingsFont);
            return settingsFont;
        }

        private static void SetRevealValue(Transform target, float progress, float start, float end, bool interactive)
        {
            if (target == null)
                return;

            float value = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, progress));
            CanvasGroup group = target.GetComponent<CanvasGroup>();
            if (group == null)
                group = target.gameObject.AddComponent<CanvasGroup>();
            group.alpha = value;
            group.interactable = interactive && value >= .995f;
            group.blocksRaycasts = interactive && value >= .995f;
            if (interactive)
                target.localScale = Vector3.one * Mathf.Lerp(.965f, 1f, value);
        }

        private static void ResetCanvasGroup(Transform target)
        {
            if (target == null || !target.TryGetComponent(out CanvasGroup group))
                return;
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
            target.localScale = Vector3.one;
        }

        private static TMP_Text EnsureText(RectTransform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null && existing.TryGetComponent(out TMP_Text found))
                return found;

            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            return go.GetComponent<TMP_Text>();
        }

        private static Image EnsureImage(RectTransform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null && existing.TryGetComponent(out Image found))
                return found;

            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Image>();
        }

        private static RectTransform EnsureRect(RectTransform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null && existing.TryGetComponent(out RectTransform found))
                return found;

            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static void SetChildActive(Transform parent, string name, bool active)
        {
            Transform child = parent != null ? parent.Find(name) : null;
            if (child != null)
                child.gameObject.SetActive(active);
        }

        private static void ResolveSafeViewport(RectTransform page, out Vector2 center, out Vector2 size)
        {
            center = Vector2.zero;
            size = new Vector2(1500f, 720f);

            RectTransform parent = page != null ? page.parent as RectTransform : null;
            Rect safeArea = Screen.safeArea;
            if (parent == null || safeArea.width <= 1f || safeArea.height <= 1f)
                return;

            Vector2 screenMin = new Vector2(safeArea.xMin, safeArea.yMin);
            Vector2 screenMax = new Vector2(safeArea.xMax, safeArea.yMax);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenMin, null, out Vector2 localMin) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenMax, null, out Vector2 localMax))
            {
                return;
            }

            Vector2 convertedSize = new Vector2(Mathf.Abs(localMax.x - localMin.x), Mathf.Abs(localMax.y - localMin.y));
            if (convertedSize.x <= 1f || convertedSize.y <= 1f)
                return;

            // ScreenPointToLocalPoint is relative to the parent's pivot, while an element
            // anchored at .5/.5 measures anchoredPosition from the parent's centre anchor.
            Vector2 centreAnchorInParentLocal = new Vector2(
                (.5f - parent.pivot.x) * parent.rect.width,
                (.5f - parent.pivot.y) * parent.rect.height);
            center = (localMin + localMax) * .5f - centreAnchorInParentLocal;
            size = convertedSize;
        }

        private static void SetCentered(RectTransform rect, Vector2 position, Vector2 size)
        {
            SetRect(rect, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), position, size);
        }

        private static void SetTopLeft(RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 position, Vector2 size)
        {
            if (rect == null)
                return;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            SetAnchors(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
