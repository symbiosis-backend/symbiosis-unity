using System.Collections.Generic;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Read-only profession roadmap, built on demand in the shared safe-area HUD.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    internal sealed class DLWProfessionsPanel : MonoBehaviour
    {
        private static readonly Color Ink = new Color(.87f, .93f, .96f);
        private static readonly Color Gold = new Color(.88f, .73f, .44f);
        private static readonly Color Cyan = new Color(.3f, .84f, .94f);
        private static readonly Color Surface = new Color(.035f, .075f, .105f, 1f);
        private static readonly Color Sector34Ink = new Color(.89f, .84f, .74f, 1f);
        private static readonly Color Sector34Copper = new Color(.84f, .66f, .40f, 1f);
        private const string Sector34PanelPath = "DynastyLegacy/UI/Sector34InformationV01/panel";
        private const string Sector34ButtonPath = "DynastyLegacy/UI/Sector34InformationV01/button";
        private DLWProfessionCatalog catalog;
        private RectTransform directions, directionsView, skills, skillView, activeAbilities;
        private TMP_Text activeAbilitiesTitle, activeAbilityInfo;
        private Image scannerLock, scannerIcon;
        private TMP_Text title, subtitle, detail;
        private Button back, geoscannerAction;
        private Button progressFilter;
        private Button decreaseSkill, increaseSkill, toggleSkillLock;
        private bool adjustingSkill;
        private bool adjustmentFailed;
        private TMP_Text emptyProgress;
        private bool onlyWithProgress;
        private bool showingDirection;
        private CanvasGroup dragWindow;
        private bool dragMinimized, refreshAfterDrag;
        private float dragPreviousAlpha;
        private bool dragPreviousRaycasts, dragPreviousInteractable;
        private readonly Dictionary<Graphic,bool> dragGraphics=new Dictionary<Graphic,bool>();
        private ScrollRect directionsScroll, skillsScroll, detailScroll;
        private bool sector34Style;
        private string directionId, skillId;
        private readonly List<Button> directionButtons = new List<Button>();
        private readonly List<Button> skillButtons = new List<Button>();
        private static readonly Dictionary<string, Sprite> artIcons = new Dictionary<string, Sprite>();

        internal static DLWProfessionsPanel Create(RectTransform parent, bool embedded = false)
        {
            RectTransform root = Rect(parent, "ProfessionsOverlay");
            root.gameObject.SetActive(false);
            var panel = root.gameObject.AddComponent<DLWProfessionsPanel>();
            panel.Build(root, embedded);
            return panel;
        }

        internal void Show()
        {
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        internal void MinimizeForQuickSlotDrag()
        {
            if(dragMinimized||!isActiveAndEnabled)return;
            // Unity's missing-component wrapper is not CLR null: do not use ?? here.
            if(!TryGetComponent<CanvasGroup>(out dragWindow))
                dragWindow=gameObject.AddComponent<CanvasGroup>();
            dragPreviousAlpha=dragWindow.alpha;dragPreviousRaycasts=dragWindow.blocksRaycasts;dragPreviousInteractable=dragWindow.interactable;
            dragMinimized=true;
            // Keep the pressed source alive: disabling the window would cancel Unity's drag.
            dragWindow.alpha=0;dragWindow.blocksRaycasts=false;dragWindow.interactable=false;
            foreach(var graphic in GetComponentsInChildren<Graphic>(true))
            {
                dragGraphics[graphic]=graphic.enabled;
                graphic.enabled=false;
            }
        }
        internal void RestoreAfterQuickSlotDrag()
        {
            if(!dragMinimized)return;
            dragMinimized=false;
            if(dragWindow!=null){dragWindow.alpha=dragPreviousAlpha;dragWindow.blocksRaycasts=dragPreviousRaycasts;dragWindow.interactable=dragPreviousInteractable;}
            foreach(var pair in dragGraphics)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            dragGraphics.Clear();
            refreshAfterDrag=true;
        }
        private void LateUpdate()
        {
            // Defer rebuilding rows until the source has finished OnEndDrag/OnDisable.
            if(refreshAfterDrag&&!dragMinimized){refreshAfterDrag=false;RefreshLive();}
        }

        private void Build(RectTransform root, bool embedded)
        {
            sector34Style = !embedded && root.gameObject.scene.name == "DLW_ShadowsQuarter";
            // The HUD phone uses a 390-unit scaled coordinate system. A full page
            // belongs to the canvas, otherwise fonts and sliced borders are enlarged again.
            if(!embedded)
            {
                Canvas owner=root.GetComponentInParent<Canvas>();
                if(owner!=null){root.SetParent(owner.rootCanvas.transform,false);root.localScale=Vector3.one;}
            }
            Fill(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            if (!embedded && root.GetComponent<DLWSector34InformationFullscreen>() == null)
                root.gameObject.AddComponent<DLWSector34InformationFullscreen>();
            var blocker = root.gameObject.AddComponent<Image>();
            blocker.color = embedded ? Color.clear : sector34Style
                ? new Color(.125f, .153f, .161f, 1f) : new Color(0, 0, 0, .7f);
            blocker.raycastTarget = !embedded;
            var background = Rect(root, "Window");
            Fill(background, Vector2.zero, Vector2.one,
                sector34Style ? Vector2.zero : new Vector2(10, 10),
                sector34Style ? Vector2.zero : new Vector2(-10, -10));
            var image = background.gameObject.AddComponent<Image>();
            image.color = embedded ? Color.clear : Surface;
            image.raycastTarget = !embedded;
            if (!embedded) DLWPhoneHudStyle.ApplyGlass(image);
            StyleSector34Surface(image, true);
            var header = Rect(background, "ProfessionsHeader");
            Fill(header, new Vector2(0, 1), Vector2.one,
                sector34Style ? new Vector2(28, -144) : new Vector2(10, -88),
                sector34Style ? new Vector2(-28, -16) : new Vector2(-10, -9));
            if (!embedded) DLWPhoneHudStyle.GlassPanel(header.gameObject.AddComponent<Image>(), 18f);
            StyleSector34Surface(header.GetComponent<Image>(), false);
            title = Label(header, "Title", sector34Style ? 44 : 24);
            title.color = sector34Style ? Sector34Ink : Gold;
            title.enableAutoSizing = true;
            title.fontSizeMin = sector34Style ? 30 : 16;
            title.fontSizeMax = sector34Style ? 44 : 24;
            Fill(title.rectTransform, new Vector2(0, 1), Vector2.one,
                sector34Style ? new Vector2(86, -68) : new Vector2(56, -39),
                sector34Style ? new Vector2(-100, -12) : new Vector2(-57, -7));
            back = Button(header, "BackToDirections", "‹", () => { showingDirection = false; Refresh(); });
            Fill(back.image.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                sector34Style ? new Vector2(10, -66) : new Vector2(8, -38),
                sector34Style ? new Vector2(72, -8) : new Vector2(44, -6));
            StyleSector34Button(back);
            ControlIcon(back, "back");
            Button close = Button(header, "Close", "×", () => gameObject.SetActive(false));
            Fill(close.image.rectTransform, Vector2.one, Vector2.one,
                sector34Style ? new Vector2(-72, -66) : new Vector2(-44, -38),
                sector34Style ? new Vector2(-10, -8) : new Vector2(-8, -6));
            StyleSector34Button(close);
            ControlIcon(close, "close");
            if(sector34Style)
            {
                if(header.GetComponent<Image>() is Image legacyHeader)legacyHeader.enabled=true;
                DLWMenuScreenHeader.Attach(background,title,close,back);
            }
            close.gameObject.SetActive(!embedded);

            subtitle = Label(header, "Summary", sector34Style ? 24 : 13);
            subtitle.alignment = TextAlignmentOptions.MidlineLeft;
            subtitle.textWrappingMode = TextWrappingModes.Normal;
            subtitle.enableAutoSizing = true;
            subtitle.fontSizeMin = sector34Style ? 19 : 10;
            subtitle.fontSizeMax = sector34Style ? 24 : 13;
            subtitle.color = sector34Style ? new Color(.72f, .69f, .61f) : Ink;
            Fill(subtitle.rectTransform, new Vector2(0, 1), Vector2.one,
                sector34Style ? new Vector2(18, -130) : new Vector2(15, -74),
                sector34Style ? new Vector2(-330, -74) : new Vector2(-212, -39));
            progressFilter = Button(header, "OnlyWithProgress", string.Empty, () =>
            {
                onlyWithProgress = !onlyWithProgress;
                Refresh();
            });
            Fill(progressFilter.image.rectTransform, Vector2.one, Vector2.one,
                sector34Style ? new Vector2(-310, -130) : new Vector2(-202, -72),
                sector34Style ? new Vector2(-12, -74) : new Vector2(-9, -41));
            StyleSector34Button(progressFilter);
            var filterCaption = progressFilter.GetComponentInChildren<TMP_Text>();
            filterCaption.alignment = TextAlignmentOptions.Center;
            filterCaption.enableAutoSizing = true;
            filterCaption.fontSizeMin = sector34Style ? 18 : 10;
            filterCaption.fontSizeMax = sector34Style ? 24 : 15;
            decreaseSkill = Button(header, "DeveloperMinus", "−1", () => AdjustSkill(-1));
            increaseSkill = Button(header, "DeveloperPlus", "+1", () => AdjustSkill(1));
            toggleSkillLock = Button(header, "DeveloperSkillLock", "", ToggleSkillLock);
            Fill(toggleSkillLock.image.rectTransform, Vector2.one, Vector2.one,
                sector34Style ? new Vector2(-288, -112) : new Vector2(-202, -72),
                sector34Style ? new Vector2(-230, -66) : new Vector2(-166, -41));
            Fill(decreaseSkill.image.rectTransform, Vector2.one, Vector2.one,
                sector34Style ? new Vector2(-218, -112) : new Vector2(-158, -72),
                sector34Style ? new Vector2(-120, -66) : new Vector2(-87, -41));
            Fill(increaseSkill.image.rectTransform, Vector2.one, Vector2.one,
                sector34Style ? new Vector2(-108, -112) : new Vector2(-80, -72),
                sector34Style ? new Vector2(-12, -66) : new Vector2(-9, -41));
            StyleSector34Button(toggleSkillLock); StyleSector34Button(decreaseSkill); StyleSector34Button(increaseSkill);
            var body = Rect(background, "Body");
            Fill(body, Vector2.zero, Vector2.one,
                sector34Style ? new Vector2(28, 24) : new Vector2(10, 10),
                sector34Style ? new Vector2(-28, -174) : new Vector2(-10, -96));
            if (sector34Style)
                directions = DirectionGrid(body, out directionsView, out directionsScroll);
            else
            {
                directions = directionsView = Rect(body, "DirectionsGrid4x4");
                Fill(directions, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
            emptyProgress = Label(directionsView, "NoProgress", sector34Style ? 28 : 16);
            emptyProgress.alignment = TextAlignmentOptions.Center;
            Fill(emptyProgress.rectTransform, Vector2.zero, Vector2.one, new Vector2(20, 20), new Vector2(-20, -20));
            skillView = Rect(body, "DirectionDetails");
            Fill(skillView, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            skills = List(skillView, "Skills", 0f, sector34Style ? .37f : .28f, out skillsScroll);
            StyleSector34Surface(skillsScroll.GetComponent<Image>(), true);
            activeAbilities=Rect(skillView,"ActiveAbilities");
            Fill(activeAbilities,new Vector2(sector34Style ? .39f : .30f,1),Vector2.one,
                new Vector2(0,sector34Style ? -120 : -94),Vector2.zero);
            DLWPhoneHudStyle.ApplyGlass(activeAbilities.gameObject.AddComponent<Image>());
            StyleSector34Surface(activeAbilities.GetComponent<Image>(), false);
            activeAbilitiesTitle=Label(activeAbilities,"AbilitiesTitle",sector34Style ? 24 : 12);
            Fill(activeAbilitiesTitle.rectTransform,new Vector2(0,1),Vector2.one,
                new Vector2(sector34Style ? 86 : 12,sector34Style ? -38 : -25),
                new Vector2(-12,-5));
            geoscannerAction=Button(activeAbilities,"GeoscannerSlot","",()=>{gameObject.SetActive(false);DLWGeologyRuntime.Open();});
            Fill(geoscannerAction.image.rectTransform,new Vector2(0,1),new Vector2(0,1),
                new Vector2(12,sector34Style ? -104 : -84),new Vector2(sector34Style ? 74 : 68,-28));
            StyleSector34Button(geoscannerAction);
            scannerIcon=DLWPhoneHudStyle.Icon(geoscannerAction.image.rectTransform,"scan",Cyan,sector34Style ? 42 : 32,0,"ActiveSkillIcon");
            scannerIcon.rectTransform.anchorMin=scannerIcon.rectTransform.anchorMax=scannerIcon.rectTransform.pivot=new Vector2(.5f,.5f);
            scannerIcon.rectTransform.anchoredPosition=Vector2.zero;
            scannerLock=DLWPhoneHudStyle.Icon(geoscannerAction.image.rectTransform,"locked",Gold,17,0,"AbilityLock");
            scannerLock.rectTransform.anchorMin=scannerLock.rectTransform.anchorMax=new Vector2(1,0);
            scannerLock.rectTransform.pivot=new Vector2(1,0);scannerLock.rectTransform.anchoredPosition=new Vector2(-3,3);
            activeAbilityInfo=Label(activeAbilities,"AbilityInfo",sector34Style ? 22 : 13);
            activeAbilityInfo.alignment=TextAlignmentOptions.MidlineLeft;
            activeAbilityInfo.enableAutoSizing=true;
            activeAbilityInfo.fontSizeMin=sector34Style ? 17 : 10;
            activeAbilityInfo.fontSizeMax=sector34Style ? 22 : 13;
            Fill(activeAbilityInfo.rectTransform,Vector2.zero,Vector2.one,
                new Vector2(sector34Style ? 92 : 82,8),new Vector2(-12,-28));
            RectTransform detailContent = List(skillView, "SkillDetails", sector34Style ? .39f : .30f, 1f, out detailScroll);
            StyleSector34Surface(detailScroll.GetComponent<Image>(), true);
            detail = Label(detailContent, "Description", sector34Style ? 32 : 14);
            detail.alignment = TextAlignmentOptions.TopLeft;
            detail.textWrappingMode = TextWrappingModes.Normal;
            detail.gameObject.AddComponent<LayoutElement>().minHeight = sector34Style ? 360f : 80f;
            catalog = global::DownloadedResources.Load<DLWProfessionCatalog>("DynastyLegacy/ProfessionCatalog");
            if (catalog != null && catalog.directions.Length > 0)
                directionId = catalog.directions[0].id;
            if (sector34Style)
                foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
                    StyleSector34Text(label);
        }

        private void OnEnable()
        {
            AppSettings.OnLanguageChanged += LanguageChanged;
            DLWOnlineCharacterRosterService.Changed += RefreshLive;
            DLWOnlineCharacterRosterService.ProgressChanged += RefreshLive;
            DLWPilotingService.Changed += RefreshLive;
            DLWPlayerShipHangarService.Changed += RefreshLive;
            DLWGeologyService.Changed += RefreshLive;
            Refresh();
            StartCoroutine(DLWGeologyService.Send("state",r=>{}));
            StartCoroutine(PollProgress());
        }
        private void OnDisable()
        {
            RestoreAfterQuickSlotDrag();
            AppSettings.OnLanguageChanged -= LanguageChanged;
            DLWOnlineCharacterRosterService.Changed -= RefreshLive;
            DLWOnlineCharacterRosterService.ProgressChanged -= RefreshLive;
            DLWPilotingService.Changed -= RefreshLive;
            DLWPlayerShipHangarService.Changed -= RefreshLive;
            DLWGeologyService.Changed -= RefreshLive;
            StopAllCoroutines();
            adjustingSkill = false;
        }
        private void AdjustSkill(int delta)
        {
            if (adjustingSkill || !DLWDeveloperProfessionService.Available || string.IsNullOrEmpty(skillId)) return;
            adjustingSkill = true; adjustmentFailed = false;
            string selectedSkill = skillId;
            RefreshLive();
            StartCoroutine(DLWDeveloperProfessionService.Adjust(selectedSkill, delta, success =>
            { adjustingSkill = false; adjustmentFailed = !success; RefreshLive(); }));
        }
        private void ToggleSkillLock()
        {
            if(adjustingSkill || !DLWDeveloperProfessionService.Available || string.IsNullOrEmpty(skillId)) return;
            DLWOnlineCharacterRosterService.TryGetActive(out var character);
            if(character==null) return;
            bool unlocked=!DLWProfessionProgress.IsUnlocked(character.professionSkills,skillId);
            string selected=skillId;
            adjustingSkill=true; adjustmentFailed=false;
            RefreshLive();
            StartCoroutine(DLWDeveloperProfessionService.SetUnlocked(selected,unlocked,success=>
            { adjustingSkill=false; adjustmentFailed=!success; RefreshLive(); }));
        }
        private IEnumerator PollProgress()
        {
            while (isActiveAndEnabled)
            {
                if (!string.IsNullOrEmpty(ProfileService.GetCurrentSessionToken()))
                    yield return DLWOnlineCharacterRosterService.Refresh(null);
                yield return new WaitForSecondsRealtime(5f);
            }
        }
        private void RefreshLive()
        {
            float position = detailScroll != null ? detailScroll.verticalNormalizedPosition : 1f;
            Refresh();
            if (detailScroll != null) detailScroll.verticalNormalizedPosition = position;
        }
        private void LanguageChanged(GameLanguage language) => Refresh();

        private void Refresh()
        {
            if(dragMinimized){refreshAfterDrag=true;return;}
            if (title == null) return;
            title.text = GameLocalization.Text("dlw.professions.title");
            back.gameObject.SetActive(showingDirection);
            directionsView.gameObject.SetActive(!showingDirection);
            skillView.gameObject.SetActive(showingDirection);
            progressFilter.gameObject.SetActive(!showingDirection);
            bool developerControls = showingDirection && DLWDeveloperProfessionService.Available;
            decreaseSkill.gameObject.SetActive(developerControls);
            increaseSkill.gameObject.SetActive(developerControls);
            toggleSkillLock.gameObject.SetActive(developerControls);
            progressFilter.GetComponentInChildren<TMP_Text>().text = GameLocalization.Text(onlyWithProgress
                ? "dlw.professions.filter_on" : "dlw.professions.filter_off");
            Select(progressFilter, onlyWithProgress);
            DLWOnlineCharacterRosterService.TryGetActive(out var character);
            var progress = character != null ? character.professionSkills : null;
            float selectedMastery = DLWProfessionProgress.Skill(progress, skillId);
            decreaseSkill.interactable = !adjustingSkill && character != null && selectedMastery > 0;
            increaseSkill.interactable = !adjustingSkill && character != null && selectedMastery < 100;
            if (catalog == null)
            {
                subtitle.text = GameLocalization.Text("dlw.professions.unavailable");
                return;
            }
            subtitle.text = GameLocalization.Text(progress == null
                ? "dlw.professions.progress_pending" : "dlw.professions.progress_rule");
            if (developerControls) subtitle.text = GameLocalization.Text(adjustmentFailed
                ? "dlw.professions.dev_error" : "dlw.professions.dev_hint");
            Clear(directionButtons);
            int visibleIndex = 0;
            for (int index = 0; index < catalog.directions.Length; index++)
            {
                var direction = catalog.directions[index];
                string id = direction.id;
                float directionProgress = DLWProfessionProgress.Direction(catalog, id, progress);
                if (onlyWithProgress && !DLWProfessionProgress.HasDirectionProgress(catalog, id, progress)) continue;
                string caption = GameLocalization.Text(direction.nameKey);
                Button button = Button(directions, "Direction_" + id, caption, () =>
                {
                    directionId = id; skillId = null; showingDirection = true; Refresh();
                    skills.GetComponentInParent<ScrollRect>().verticalNormalizedPosition = 1f;
                });
                int column = visibleIndex % 4, row = visibleIndex / 4;
                visibleIndex++;
                if (sector34Style)
                {
                    var layout = button.gameObject.AddComponent<LayoutElement>();
                    layout.minHeight = layout.preferredHeight = 164f;
                    StyleSector34Button(button);
                }
                else
                    Fill(button.image.rectTransform, new Vector2(column / 4f, 1f - (row + 1) / 4f),
                        new Vector2((column + 1) / 4f, 1f - row / 4f), new Vector2(3, 3), new Vector2(-3, -3));
                CardIcon(button, IconKey(id), true);
                ApplyArtPreview(button, id);
                LockBadge(button, DLWProfessionProgress.IsDirectionUnlocked(catalog,id,progress));
                var countLabel = Label(button.transform, "SkillCount", sector34Style ? 30 : 10);
                countLabel.text = ProgressCaption(directionProgress);
                countLabel.color = sector34Style ? new Color(.73f,.67f,.55f) : new Color(.55f, .7f, .76f);
                StyleSector34Text(countLabel);
                Fill(countLabel.rectTransform, Vector2.zero, new Vector2(1, 0),
                    sector34Style ? new Vector2(126, 14) : new Vector2(62, 9),
                    sector34Style ? new Vector2(-88, 52) : new Vector2(-8, 23));
                ProgressBar(button.image.rectTransform, directionProgress);
                StyleSector34Card(button, true);
                Select(button, id == directionId);
                directionButtons.Add(button);
            }
            emptyProgress.gameObject.SetActive(visibleIndex == 0);
            emptyProgress.text = GameLocalization.Text("dlw.professions.empty_progress");
            if (!showingDirection) return;
            DLWProfessionCatalog.Direction selectedDirection = null;
            foreach (var direction in catalog.directions)
                if (direction.id == directionId) { selectedDirection = direction; break; }
            if (selectedDirection != null) title.text = GameLocalization.Text(selectedDirection.nameKey)
                + " · " + ProgressCaption(DLWProfessionProgress.Direction(catalog, directionId, progress));
            Clear(skillButtons);
            foreach (var skill in catalog.skills)
            {
                if (skill.directionId != directionId) continue;
                if (string.IsNullOrEmpty(skillId)) skillId = skill.id;
                string id = skill.id;
                Button button = Row(skills, "Skill_" + id,
                    GameLocalization.Text(skill.nameKey), () =>
                    { skillId = id; Refresh(); });
                if (sector34Style)
                {
                    var layout = button.GetComponent<LayoutElement>();
                    layout.minHeight = layout.preferredHeight = 140f;
                    StyleSector34Button(button);
                }
                CardIcon(button, IconKey(id), false);
                ApplyArtPreview(button, id, false);
                LockBadge(button, DLWProfessionProgress.IsUnlocked(progress,id));
                if(id=="prospecting"&&DLWGeologyService.ScannerUnlocked)
                {
                    DLWGeologyRuntime.RegisterShortcut();
                    DLWCharacterQuickSlotsRuntime.BindSource(button,DLWGeologyService.Shortcut);
                }
                ProgressBar(button.image.rectTransform, DLWProfessionProgress.DisplaySkill(progress, id));
                StyleSector34Card(button, false);
                Select(button, id == skillId);
                skillButtons.Add(button);
            }
            var selected = catalog.Find(skillId);
            bool hasActiveAbility=selected?.id=="prospecting";
            bool scannerAvailable=hasActiveAbility&&DLWGeologyService.ScannerAvailable;
            bool scannerUnlocked=hasActiveAbility&&DLWGeologyService.ScannerUnlocked;
            bool trainingScanner=hasActiveAbility&&!scannerAvailable&&DLWGeologyService.Current?.started==true&&DLWGeologyService.Current?.completed!=true;
            activeAbilities.gameObject.SetActive(hasActiveAbility);
            Fill((RectTransform)detailScroll.transform,new Vector2(sector34Style ? .39f : .30f,0),Vector2.one,
                Vector2.zero,new Vector2(0,hasActiveAbility ? (sector34Style ? -128 : -102) : 0));
            activeAbilitiesTitle.text=GameLocalization.Text("dlw.professions.active_abilities");
            activeAbilityInfo.text=scannerUnlocked&&!scannerAvailable ? GameLocalization.Text("dlw.professions.ui.geoscanner_item_required") + "\n" + ScannerRequirementText() : GameLocalization.Text(scannerAvailable?"dlw.professions.scanner_ready":trainingScanner?"dlw.professions.scanner_training":"dlw.professions.scanner_locked");
            geoscannerAction.interactable=scannerUnlocked;
            scannerIcon.color=scannerAvailable ? (sector34Style ? Sector34Copper : Cyan) : new Color(.46f,.55f,.58f);
            scannerLock.gameObject.SetActive(!scannerUnlocked);
            if(scannerUnlocked){DLWGeologyRuntime.RegisterShortcut();DLWCharacterQuickSlotsRuntime.BindSource(geoscannerAction,DLWGeologyService.Shortcut);}
            var dragSource=geoscannerAction.GetComponent<DLWCharacterQuickTabDragSource>();
            if(dragSource!=null)dragSource.enabled=scannerUnlocked;
            if (selected == null) { detail.text = string.Empty; return; }
            selectedMastery = DLWProfessionProgress.Skill(progress, selected.id);
            bool unlocked=DLWProfessionProgress.IsUnlocked(progress,selected.id);
            toggleSkillLock.interactable=!adjustingSkill && character!=null;
            ControlIcon(toggleSkillLock,unlocked?"unlocked":"locked");
            decreaseSkill.interactable = !adjustingSkill && character != null && selectedMastery > 0;
            increaseSkill.interactable = !adjustingSkill && character != null && selectedMastery < 100;
            var text = new StringBuilder();
            if(selected.id=="prospecting"&&!unlocked&&!trainingScanner)text.Append(GameLocalization.Text("dlw.professions.ui.prospecting_unlock"));
            if(selected.id=="prospecting"&&scannerUnlocked&&!scannerAvailable)text.Append(ScannerRequirementText()).Append("\n\n");
            if(selected.id=="prospecting"&&scannerAvailable)text.Append(GameLocalization.Text("dlw.professions.ui.geoscanner_use"));
            text.Append("<b>").Append(GameLocalization.Text(selected.nameKey)).Append("</b>\n\n");
            text.Append(GameLocalization.Text(unlocked?"dlw.professions.unlocked":"dlw.professions.locked")).Append("\n\n");
            text.Append(ProgressCaption(DLWProfessionProgress.DisplaySkill(progress, selected.id))).Append("\n\n");
            if (selected.id == "agriculture") text.Append(unlocked
                ? GameLocalization.Text("dlw.professions.ui.agriculture_unlocked")
                : GameLocalization.Text("dlw.professions.ui.agriculture_locked"));
            if (selected.id == "cryo-mining") text.Append(GameLocalization.Text("dlw.professions.ui.cryo_mining_limit"));
            if (selected.id == "piloting" || selected.id == "navigation")
                text.Append(GameLocalization.Text("dlw.professions.ui.lanter_training_access"));
            if (selected.id == "logistics" && !unlocked)
                text.Append(GameLocalization.Text("dlw.professions.logistics.unlock_hint")).Append("\n\n");
            if (selected.id == "intelligence" && !unlocked)
                text.Append(GameLocalization.Text("dlw.spy.intelligence.unlock_hint")).Append("\n\n");
            bool pilotingConnected = selected.id == "piloting" && DLWPilotingService.Current != null;
            DLWProfessionSkillProgress selectedProgress = null;
            if (progress != null) foreach (var entry in progress)
                if (entry != null && entry.skillId == selected.id && entry.connected) { selectedProgress = entry; break; }
            if (!pilotingConnected && selectedProgress == null)
                text.Append(GameLocalization.Text("dlw.professions.planned")).Append("\n");
            if (selectedProgress != null && selected.id != "piloting")
            {
                text.Append(GameLocalization.Format("dlw.professions.live_progress",
                    selectedProgress.xp.ToString("0.##"), selectedProgress.nextPointXp.ToString("0.##"),
                    selectedProgress.trainingCeiling)).Append("\n\n");
                if ((selected.id == "logistics" || selected.id == "intelligence" || selected.id == "trade") && unlocked && selectedProgress.trainingCeiling > 0 &&
                    selectedProgress.trainingCeiling < 100 && selectedProgress.mastery >= selectedProgress.trainingCeiling)
                    text.Append(GameLocalization.Text("dlw.slums.work.qualification_required")).Append("\n\n");
                string connectedKey = "dlw.professions.connected." + selected.id;
                string connectedText = GameLocalization.Text(connectedKey);
                if (connectedText != connectedKey) text.Append(connectedText).Append("\n\n");
            }
            if (selectedDirection != null && selectedDirection.id == "mining")
            {
                text.Append("<b>").Append(GameLocalization.Text(
                    "dlw.professions.mining_progression_title")).Append("</b>\n");
                text.Append(GameLocalization.Text("dlw.professions.mining_progression"))
                    .Append("\n\n");
            }
            text.Append(GameLocalization.Format("dlw.professions.phase", selected.phase)).Append("\n\n");
            text.Append(GameLocalization.Text("dlw.professions.training_difficulty")).Append("\n\n");
            if (selected.id == "piloting")
                text.Append(pilotingConnected ? DLWPilotingService.Description() :
                    GameLocalization.Text("dlw.piloting.rules_pending")).Append("\n\n")
                    .Append(GameLocalization.Text("dlw.piloting.training")).Append("\n\n");
            AppendSection(text, "purpose", selected.descriptionKey);
            AppendSection(text, "practice", selected.practiceKey);
            AppendSection(text, "specializations", selected.specializationsKey);
            AppendSection(text, "equipment", selected.equipmentKey);
            AppendSection(text, "limits", selected.limitsKey);
            if (selectedDirection != null) AppendSection(text, "professions", selectedDirection.professionsKey);
            text.Append("<b>").Append(GameLocalization.Text("dlw.professions.related")).Append("</b>\n");
            foreach (string relatedId in selected.relatedIds)
            {
                var related = catalog.Find(relatedId);
                if (related != null) text.Append("• ").Append(GameLocalization.Text(related.nameKey)).Append('\n');
            }
            text.Append("\n<b>").Append(GameLocalization.Text("dlw.professions.progression_title")).Append("</b>\n");
            text.Append(GameLocalization.Text("dlw.professions.progression"));
            detail.text = text.ToString();
            Canvas.ForceUpdateCanvases();
            detailScroll.verticalNormalizedPosition = 1f;
        }

        private static string ScannerRequirementText() => GameLocalization.Text(DLWGeologyService.Current?.scannerRewardPending==true
            ? "dlw.professions.ui.scanner_reward_pending" : DLWGeologyService.ScannerUnlocked
            ? "dlw.professions.ui.scanner_inventory" : "dlw.professions.ui.scanner_training_required");

        private static string ProgressCaption(float value)
            => (Mathf.Floor(Mathf.Clamp(value, 0f, 100f) * 100f + .0001f) / 100f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " / 100.00";

        private static void ProgressBar(RectTransform parent, float value)
        {
            RectTransform track = Rect(parent, "MasteryTrack");
            Fill(track, Vector2.zero, new Vector2(1, 0), new Vector2(8, 4), new Vector2(-8, 8));
            Image background = track.gameObject.AddComponent<Image>();
            background.color = new Color(.12f, .21f, .25f); background.raycastTarget = false;
            RectTransform fill = Rect(track, "MasteryFill");
            Fill(fill, Vector2.zero, new Vector2(Mathf.Clamp01(value / 100f), 1), Vector2.zero, Vector2.zero);
            Image foreground = fill.gameObject.AddComponent<Image>();
            foreground.color = Gold; foreground.raycastTarget = false;
        }

        private static void AppendSection(StringBuilder text, string heading, string contentKey)
        {
            if (string.IsNullOrWhiteSpace(contentKey)) return;
            string content = GameLocalization.Text(contentKey);
            if (content == contentKey) return;
            text.Append("<b>").Append(GameLocalization.Text("dlw.professions.section." + heading))
                .Append("</b>\n").Append(content).Append("\n\n");
        }

        private static void Clear(List<Button> buttons)
        {
            foreach (Button button in buttons)
                if (button != null) { button.gameObject.SetActive(false); Destroy(button.gameObject); }
            buttons.Clear();
        }
        private void Select(Button button, bool selected)
        {
            var label = button.GetComponentInChildren<TMP_Text>();
            label.color = selected ? (sector34Style ? Sector34Copper : Gold) : (sector34Style ? Sector34Ink : Ink);
            label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            var icon = button.transform.Find("ProfessionIcon")?.GetComponent<Image>();
            if (icon != null) icon.color = icon.sprite != null && artIcons.ContainsValue(icon.sprite)
                ? Color.white : selected ? (sector34Style ? Sector34Copper : Gold) : (sector34Style ? Sector34Ink : Cyan);
            button.image.color = selected
                ? (sector34Style ? new Color(1f, .88f, .67f, 1f) : new Color(1f, .88f, .63f, 1f))
                : Color.white;
        }
        private static Button Row(RectTransform parent, string name, string caption, UnityAction action)
        {
            Button button = Button(parent, name, caption, action);
            var layout = button.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = 64f;
            return button;
        }
        private static RectTransform List(RectTransform parent, string name, float min, float max, out ScrollRect scroll)
        {
            RectTransform area = Rect(parent, name);
            Fill(area, new Vector2(min, 0), new Vector2(max, 1), Vector2.zero, Vector2.zero);
            var hit = area.gameObject.AddComponent<Image>();
            DLWPhoneHudStyle.ApplyGlass(hit);
            area.gameObject.AddComponent<RectMask2D>();
            scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f; scroll.viewport = area;
            RectTransform content = Rect(area, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f, 1); content.sizeDelta = Vector2.zero;
            content.offsetMax = new Vector2(-15, content.offsetMax.y);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6; layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            RectTransform track = Rect(area, "Scrollbar");
            Fill(track, new Vector2(1, 0), Vector2.one, new Vector2(-12, 3), new Vector2(-2, -3));
            track.gameObject.AddComponent<Image>().color = new Color(.12f, .20f, .24f);
            RectTransform handle = Rect(track, "Handle");
            Fill(handle, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handleImage = handle.gameObject.AddComponent<Image>(); handleImage.color = Gold;
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle; scrollbar.targetGraphic = handleImage;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content;
        }
        private RectTransform DirectionGrid(RectTransform parent, out RectTransform viewport, out ScrollRect scroll)
        {
            RectTransform area = Rect(parent, "DirectionsCatalog");
            Fill(area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image surface = area.gameObject.AddComponent<Image>();
            StyleSector34Surface(surface, true);
            area.gameObject.AddComponent<RectMask2D>();
            scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 34f; scroll.viewport = area;
            RectTransform content = Rect(area, "Content");
            content.anchorMin = content.anchorMax = new Vector2(.5f, 1f);
            content.pivot = new Vector2(.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.padding = new RectOffset(14, 24, 14, 14);
            grid.spacing = new Vector2(12f, 12f);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.cellSize = new Vector2(520f, 164f);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var gridFit = content.gameObject.AddComponent<DLWProfessionDirectionGridFit>();
            gridFit.Configure(area, grid, 164f);
            scroll.content = content;
            RectTransform track = Rect(area, "Scrollbar");
            Fill(track, new Vector2(1, 0), Vector2.one, new Vector2(-16, 6), new Vector2(-4, -6));
            Image trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = new Color(.16f, .14f, .11f, .92f);
            RectTransform handle = Rect(track, "Handle");
            Fill(handle, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image handleImage = handle.gameObject.AddComponent<Image>(); handleImage.color = Sector34Copper;
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle; scrollbar.targetGraphic = handleImage;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            viewport = area;
            return content;
        }

        private void StyleSector34Surface(Image image, bool panel)
        {
            if (!sector34Style || image == null) return;
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            // Full-screen page surfaces are flat; ornament belongs to actionable cards.
            if(image.name=="Window"||image.name=="ProfessionsHeader"||image.name=="DirectionsCatalog"||image.name=="Skills"||image.name=="SkillDetails")
            {
                image.overrideSprite=null;image.sprite=null;image.type=Image.Type.Simple;
                image.color=image.name=="Window"?new Color(.125f,.153f,.161f,1f):new Color(.105f,.132f,.14f,1f);
                foreach(Shadow edge in image.GetComponents<Shadow>())edge.enabled=false;
                return;
            }
            image.overrideSprite = null;
            image.sprite = global::DownloadedResources.Load<Sprite>(panel ? Sector34PanelPath : Sector34ButtonPath);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = Color.white;
        }

        private void StyleSector34Button(Button button)
        {
            if (!sector34Style || button == null || button.image == null) return;
            StyleSector34Surface(button.image, false);
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, .95f, .86f, 1f);
            colors.pressedColor = new Color(.70f, .65f, .57f, 1f);
            colors.disabledColor = new Color(.42f, .42f, .40f, .82f);
            button.colors = colors;
            TMP_Text label = button.transform.Find("Label")?.GetComponent<TMP_Text>();
            if (label != null)
            {
                StyleSector34Text(label);
                label.color = Sector34Ink;
                label.enableAutoSizing = true;
                label.fontSizeMax = Mathf.Max(label.fontSizeMax, 24f);
                label.fontSizeMin = Mathf.Max(label.fontSizeMin, 18f);
            }
        }

        private void StyleSector34Card(Button button, bool direction)
        {
            if (!sector34Style || button == null) return;
            StyleSector34Button(button);
            Image icon = button.transform.Find("ProfessionIcon")?.GetComponent<Image>();
            if (icon != null)
            {
                icon.rectTransform.sizeDelta = new Vector2(direction ? 92f : 84f, direction ? 92f : 84f);
                icon.rectTransform.anchoredPosition = new Vector2(direction ? 62f : 56f, direction ? 8f : 0f);
            }
            TMP_Text label = button.transform.Find("Label")?.GetComponent<TMP_Text>();
            if (label != null)
            {
                StyleSector34Text(label);
                label.enableAutoSizing = true;
                label.fontSize = label.fontSizeMax = direction ? 40f : 36f;
                label.fontSizeMin = direction ? 32f : 30f;
                label.textWrappingMode = TextWrappingModes.Normal;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                Fill(label.rectTransform, Vector2.zero, Vector2.one,
                    new Vector2(direction ? 126f : 110f, direction ? 54f : 18f),
                    new Vector2(-94f, -14f));
            }
            Image badge = button.transform.Find("SkillLock")?.GetComponent<Image>();
            if (badge != null)
            {
                badge.rectTransform.sizeDelta = new Vector2(60f, 60f);
                badge.rectTransform.anchoredPosition = new Vector2(-44f, direction ? 18f : 0f);
                badge.color = badge.color == Gold ? Sector34Copper : Sector34Ink;
            }
            Image track = button.transform.Find("MasteryTrack")?.GetComponent<Image>();
            if (track != null) track.color = new Color(.13f, .12f, .10f, .95f);
            Image fill = button.transform.Find("MasteryTrack/MasteryFill")?.GetComponent<Image>();
            if (fill != null) fill.color = Sector34Copper;
        }

        private void StyleSector34Text(TMP_Text text)
        {
            if (!sector34Style || text == null) return;
            DLWCharacterSelectionMenuSkin.ApplyFont(text);
        }

        private void ControlIcon(Button button, string key)
        {
            button.GetComponentInChildren<TMP_Text>().text = string.Empty;
            var icon = DLWPhoneHudStyle.Icon(button.image.rectTransform, key,
                sector34Style ? Sector34Copper : Cyan, sector34Style ? 31f : 20f, 0f, "ControlIcon");
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(.5f, .5f);
        }

        private static void CardIcon(Button button, string key, bool direction)
        {
            var icon = DLWPhoneHudStyle.Icon(button.image.rectTransform, key, Cyan, 28f, 0f, "ProfessionIcon");
            var rect = icon.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(direction ? 32 : 24, 0);
            var label = button.GetComponentInChildren<TMP_Text>();
            label.fontSizeMin = 10f; label.fontSizeMax = 13f;
            Fill(label.rectTransform, Vector2.zero, Vector2.one,
                new Vector2(direction ? 62 : 44, direction ? 23 : 10), new Vector2(-8, -6));
        }

        private static void LockBadge(Button button, bool unlocked)
        {
            var icon=DLWPhoneHudStyle.Icon(button.image.rectTransform,unlocked?"unlocked":"locked",
                unlocked?Cyan:Gold,24f,0,"SkillLock");
            icon.rectTransform.anchorMin=icon.rectTransform.anchorMax=new Vector2(1,.5f);
            icon.rectTransform.pivot=new Vector2(.5f,.5f);
            icon.rectTransform.anchoredPosition=new Vector2(-20,0);
            var label=button.GetComponentInChildren<TMP_Text>();
            label.rectTransform.offsetMax=new Vector2(-38,label.rectTransform.offsetMax.y);
        }

        private static void ApplyArtPreview(Button button, string id, bool direction = true)
        {
            string resourcePath = "DynastyLegacy/" + (direction ? "ProfessionIcons/" : "SkillIcons/") + id;
            if (!artIcons.TryGetValue(resourcePath, out var sprite) || sprite == null)
            {
                sprite = global::DownloadedResources.Load<Sprite>(resourcePath);
                if (sprite == null) return;
                artIcons[resourcePath] = sprite;
            }
            var icon = button.transform.Find("ProfessionIcon").GetComponent<Image>();
            icon.sprite = sprite;
            icon.color = Color.white;
            icon.rectTransform.sizeDelta = new Vector2(50f, 50f);
            if (!direction)
            {
                icon.rectTransform.anchoredPosition = new Vector2(32f, 0f);
                var label = button.GetComponentInChildren<TMP_Text>();
                Fill(label.rectTransform, Vector2.zero, Vector2.one,
                    new Vector2(62f, 10f), new Vector2(-8f, -6f));
            }
        }

        internal static string IconKey(string id)
        {
            switch (id)
            {
                case "mining": case "ore-mining": return "pickaxe";
                case "bio": case "agriculture": case "ecology": case "life-path": return "leaf";
                case "industry": case "manufacturing": case "processing": return "factory";
                case "engineering": case "mechanics": case "station-maintenance": case "techno-engineering": return "wrench";
                case "transport": case "piloting": case "shipbuilding": return "ship";
                case "military": case "defense": case "magic-containment": return "shield";
                case "recon": case "scanning": case "prospecting": return "scan";
                case "life": case "medicine": case "rescue": return "medical";
                case "economy": case "trade": case "appraisal": return "wallet";
                case "shadow": case "stealth": case "shadow-magic": case "covert-guidance": return "moon";
                case "arcanum": case "elements-path": case "chaos-magic": case "energy": return "abilities";
                case "temple": case "rituals": return "temple";
                case "forbidden": case "necromancy": case "curses": return "skull";
                case "technomagic": case "crystal-tech": case "materials": case "anomalies": return "equip-artifact";
                case "oversight": case "investigation": case "intelligence": return "camera";
                case "construction": case "orbital-assembly": return "construction";
                case "cryo-mining": return "snowflake";
                case "biotechnology": return "lineage";
                case "electronics": case "hacking": case "sensor-warfare": return "chip";
                case "diagnostics": case "environment": return "activity";
                case "navigation": return "map";
                case "logistics": case "construction-supply": case "salvage": return "package";
                case "weapons": return "crosshair";
                case "tactics": case "work-organization": return "sliders";
                case "command": case "imperial-path": return "crown";
                case "drones": return "drone";
                case "cooking": return "food";
                case "negotiation": return "message";
                case "smuggling": case "spell-sealing": return "locked";
                case "forgery": case "construction-design": return "edit";
                case "space-path": return "orbit";
                case "transformation-path": return "refresh";
                case "purification": case "blood-magic": return "need-hygiene";
                case "oaths": case "commissioning": return "quest";
                case "funerary": return "temple";
                default: return "info";
            }
        }
        private static Button Button(Transform parent, string name, string caption, UnityAction action)
        {
            RectTransform rect = Rect(parent, name);
            var image = rect.gameObject.AddComponent<Image>();
            DLWPhoneHudStyle.ApplyGlass(image);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var label = Label(rect, "Label", 14); label.text = caption;
            label.enableAutoSizing = true; label.fontSizeMin = 12; label.fontSizeMax = 14;
            label.textWrappingMode = TextWrappingModes.Normal; label.alignment = TextAlignmentOptions.MidlineLeft;
            Fill(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(9, 3), new Vector2(-9, -3));
            button.onClick.AddListener(action);
            return button;
        }
        private static TMP_Text Label(Transform parent, string name, float size)
        {
            var label = Rect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            MainLobbyButtonStyle.ApplyFont(label);
            label.fontSize = size; label.color = Ink; label.raycastTarget = false;
            return label;
        }
        private static RectTransform Rect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); return rect;
        }
        private static void Fill(RectTransform rect, Vector2 min, Vector2 max, Vector2 lower, Vector2 upper)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = lower; rect.offsetMax = upper; }
    }

    /// <summary>Keeps the Sector 34 profession catalog at two phone-readable columns.</summary>
    internal sealed class DLWProfessionDirectionGridFit : MonoBehaviour
    {
        private RectTransform viewport;
        private GridLayoutGroup grid;
        private float rowHeight;
        private float previousWidth = -1f;

        internal void Configure(RectTransform owner, GridLayoutGroup layout, float height)
        {
            viewport = owner;
            grid = layout;
            rowHeight = height;
            Fit();
        }

        private void OnEnable() => Fit();
        private void LateUpdate() => Fit();

        private void Fit()
        {
            if (viewport == null || grid == null || transform is not RectTransform content) return;
            float width = Mathf.Max(360f, viewport.rect.width);
            if (Mathf.Abs(width - previousWidth) < .5f) return;
            previousWidth = width;
            content.sizeDelta = new Vector2(width, content.sizeDelta.y);
            float usable = width - grid.padding.left - grid.padding.right - grid.spacing.x - 18f;
            grid.cellSize = new Vector2(Mathf.Max(160f, usable * .5f), rowHeight);
        }
    }
}
