using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Public waste-to-energy cover for SpyGuildStation. The station lifecycle and
    // Lev's existing guild contracts remain owned by the main quest controller.
    internal sealed partial class DLWMissingChildQuest
    {
        private const string EnergyStaffVek = "vek";
        private const string EnergyStaffTessa = "tessa";
        private const string EnergyStaffOren = "oren";

        internal static string WarmCircuitStationTitle => DLWEnergyStationStaffLocalization.Text("station_title");

        private void BuildEnergyStationRoot(RectTransform station)
        {
            if (station == null || station.Find("EnergyStationContactsCard") != null ||
                station.Find("WarmCircuitHallViewport") != null) return;
            var hall = DLWWarmCircuitHallArt.Build(station);
            if (hall != null)
            {
                DLWStationEntranceTitle.Attach(station);
                var terminal = DLWWarmCircuitHallArt.Interaction(hall, "contacts",
                    DLWEnergyStationStaffLocalization.Text("contacts"), () => ShowEnergyStationContacts(station),
                    questAvailable: () => Sector34IntroductionAt("SpyGuildStation","oren-valt") ||
                        SlumsQuestMarker("SpyGuildStation") == ActiveQuestMarker);
                // The hall terminal is a physical roster, not a second station menu.
                // Keep the legacy Personnel/Visitors flow only for the no-art fallback.
                BindEnergyStationLobbyNames(terminal, station);
                DLWSlumsInteriorPresentation.Plaque(terminal);
                DLWObjectActionRuntime.BindQuestTab(terminal, () => SlumsQuestMarker("SpyGuildStation") == "!",
                    () => Sector34IntroductionAt("SpyGuildStation","oren-valt") ||
                        SlumsQuestMarker("SpyGuildStation") == ActiveQuestMarker ||
                        DLWWarmCircuitMentorService.Stage(EnergyStaffSkill(EnergyStaffVek)) is 1 or 3 ||
                        DLWWarmCircuitMentorService.Stage(EnergyStaffSkill(EnergyStaffTessa)) is 1 or 3 ||
                        DLWWarmCircuitMentorService.Stage(EnergyStaffSkill(EnergyStaffOren)) is 1 or 3,
                    rightAligned: true);
                var board = DLWWarmCircuitHallArt.Interaction(hall, "work",
                    GameLocalization.Text("dlw.slums.station.work_professions"), () => ShowWarmCircuitHallBoard(station),
                    () => HasStationWork("SpyGuildStation") || DLWSpyContracts.HasStationWork("SpyGuildStation"));
                DLWObjectActionRuntime.BindWorkTab(board,
                    () => HasStationWork("SpyGuildStation") || DLWSpyContracts.HasStationWork("SpyGuildStation"),
                    () => HasDailyStationWork("SpyGuildStation") || DLWSpyContracts.HasDailyStationWork("SpyGuildStation"),
                    DLWSpyContracts.WorkIconKey, preserveLayout: true);
                DLWObjectActionRuntime.BindActiveWorkCard(board, () => DLWSpyContracts.CourierTurnInAtLev);
                DLWWarmCircuitHallArt.Interaction(hall, "smelting",
                    DLWEnergyStationStaffLocalization.Text("smelting_room"), () => ShowEnergyStationSmeltingRoom(station));
                // Side-door destinations are deliberately unassigned. Training remains
                // available through the board and existing personnel dialogues.
                StartCoroutine(DLWWarmCircuitMentorService.Refresh());
                return;
            }

            var contacts = DLWObjectWindowUi.StationMenuCard(station, "EnergyStationContactsCard",
                DLWEnergyStationStaffLocalization.Text("contacts"), DLWEnergyStationStaffLocalization.Text("contacts_description"),
                "contacts", () => ShowEnergyStationContacts(station), .70f, .84f);
            DLWObjectActionRuntime.BindQuestTab(contacts, () => !Sector34IntroductionAt("SpyGuildStation","oren-valt") && SlumsQuestMarker("SpyGuildStation") == "!",
                () => !Sector34IntroductionAt("SpyGuildStation","oren-valt") && SlumsQuestMarker("SpyGuildStation") == ActiveQuestMarker, rightAligned: true);
            DLWObjectActionRuntime.BindActiveWorkCard(contacts, () => DLWSpyContracts.CourierTurnInAtLev);
            var professions = DLWObjectWindowUi.StationMenuCard(station, "EnergyStationProfessionsCard",
                DLWEnergyStationStaffLocalization.Text("professions"), DLWEnergyStationStaffLocalization.Text("professions_description"),
                "professions", () => ShowWarmCircuitProfessions(station), .54f, .68f);
            DLWObjectActionRuntime.BindQuestTab(professions, () => false,
                () => DLWWarmCircuitMentorService.Stage(DLWWarmCircuitMentorService.Electronics) is 1 or 3 ||
                    DLWWarmCircuitMentorService.Stage(DLWWarmCircuitMentorService.Diagnostics) is 1 or 3 ||
                    DLWWarmCircuitMentorService.Stage(DLWWarmCircuitMentorService.Materials) is 1 or 3,
                rightAligned: true);
            DLWObjectWindowUi.StationMenuCard(station, "EnergyStationRoomsCard",
                DLWEnergyStationStaffLocalization.Text("rooms"), DLWEnergyStationStaffLocalization.Text("rooms_description"),
                "workshop", () => ShowEnergyStationRooms(station), .38f, .52f);
            var guildWork = DLWObjectWindowUi.StationMenuCard(station, "EnergyStationGuildWorkCard",
                DLWEnergyStationStaffLocalization.Text("guild_work"), DLWEnergyStationStaffLocalization.Text("guild_work_description"),
                DLWSpyContracts.WorkIconKey, () => ShowSlumsWorkWindow("SpyGuildStation"), .22f, .36f);
            DLWObjectActionRuntime.BindWorkTab(guildWork,
                () => HasStationWork("SpyGuildStation") || DLWSpyContracts.HasStationWork("SpyGuildStation"),
                () => HasDailyStationWork("SpyGuildStation") || DLWSpyContracts.HasDailyStationWork("SpyGuildStation"),
                DLWSpyContracts.WorkIconKey, preserveLayout: true);
            DLWObjectWindowUi.StationMenuCard(station, "EnergyStationAboutCard",
                DLWEnergyStationStaffLocalization.Text("about_station"), DLWEnergyStationStaffLocalization.Text("about_station_description"),
                "info", () => ShowEnergyStationAbout(station), .06f, .20f);
            StartCoroutine(DLWWarmCircuitMentorService.Refresh());
        }

        private void ShowWarmCircuitHallBoard(RectTransform station)
        {
            if (station == null || station.Find("WarmCircuitHallBoard") != null) return;
            RectTransform page = null;
            page = StationSection(station, "WarmCircuitHallBoard",
                GameLocalization.Text("dlw.slums.station.work_professions"), () => CloseEnergyStationPage(page));
            DLWObjectWindowUi.StationMenuCard(page, "Work",
                DLWEnergyStationStaffLocalization.Text("guild_work"), null, DLWSpyContracts.WorkIconKey,
                () => ShowSlumsWorkWindow("SpyGuildStation"), .59f, .83f);
            DLWObjectWindowUi.StationMenuCard(page, "Training",
                DLWEnergyStationStaffLocalization.Text("professions"), null, "professions",
                () => ShowWarmCircuitProfessions(page), .32f, .56f);
            DLWObjectWindowUi.StationMenuCard(page, "About",
                DLWEnergyStationStaffLocalization.Text("about_station"), null, "info",
                () => ShowEnergyStationAbout(page), .05f, .29f);
        }

        private void ShowEnergyStationAbout(RectTransform station)
        {
            if (station == null || station.Find("EnergyStationAbout") != null) return;
            RectTransform page = null;
            page = StationSection(station, "EnergyStationAbout", DLWEnergyStationStaffLocalization.Text("station_title"),
                () => CloseEnergyStationPage(page));
            var reading = new GameObject("AboutReadingArea", typeof(RectTransform)).GetComponent<RectTransform>();
            reading.SetParent(page, false);
            DLWMarketUi.SetAnchors(reading, new Vector2(.07f, .10f), new Vector2(.93f, .84f));
            DLWObjectWindowUi.ScrollText(reading, "AboutText", 34f).text =
                DLWEnergyStationStaffLocalization.Text("about_station_detail");
        }

        private void ShowEnergyStationRooms(RectTransform station)
        {
            if (station == null) return;
            if (station.Find("EnergyStationRooms") is RectTransform existing)
            { existing.SetAsLastSibling(); return; }
            RectTransform rooms = null;
            rooms = StationSection(station, "EnergyStationRooms", DLWEnergyStationStaffLocalization.Text("rooms"),
                () => CloseEnergyStationPage(rooms));
            DLWObjectWindowUi.StationMenuCard(rooms, "SmeltingRoom",
                DLWEnergyStationStaffLocalization.Text("smelting_room"),
                DLWEnergyStationStaffLocalization.Text("smelting_room_description"), "workshop",
                () => ShowEnergyStationSmeltingRoom(rooms), .38f, .72f);
        }

        private void ShowEnergyStationSmeltingRoom(RectTransform rooms)
        {
            if (rooms == null) return;
            if (rooms.Find("EnergyStationSmeltingRoom") is RectTransform existing)
            { existing.SetAsLastSibling(); return; }
            RectTransform page = null;
            page = StationSection(rooms, "EnergyStationSmeltingRoom",
                DLWEnergyStationStaffLocalization.Text("smelting_room"), () => CloseEnergyStationPage(page));
            // Presentation only: retain the existing commissioning text and Oren dialogue.
            var details = new GameObject("SmeltingRoomDetails", typeof(RectTransform)).GetComponent<RectTransform>();
            Image shade = null;
            void ToggleDetails()
            {
                bool visible = !details.gameObject.activeSelf;
                details.gameObject.SetActive(visible);
                if (shade != null) shade.gameObject.SetActive(visible);
            }
            shade = DLWRestRoomArt.Build(page, ToggleDetails,
                resource: "DynastyLegacy/dlw_warm_circuit_smelting_interior_v65",
                captionText: DLWEnergyStationStaffLocalization.Text("smelting_room"));
            // Keep all five machines visible even in a shorter landscape window.
            if (page.Find("RestRoomArt/Interior")?.GetComponent<AspectRatioFitter>() is AspectRatioFitter fit)
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            details.SetParent(page, false);
            DLWMarketUi.SetAnchors(details, Vector2.zero, Vector2.one);
            details.gameObject.SetActive(shade == null); // Missing art keeps the original information available.
            var reading = new GameObject("SmeltingRoomReadingArea", typeof(RectTransform)).GetComponent<RectTransform>();
            reading.SetParent(details, false);
            DLWMarketUi.SetAnchors(reading, new Vector2(.07f, .31f), new Vector2(.93f, .84f));
            DLWObjectWindowUi.ScrollText(reading, "SmeltingRoomText", 33f).text =
                DLWEnergyStationStaffLocalization.Text("smelting_room_detail");
            var responsible = DLWObjectWindowUi.Label(details, "Responsible",
                DLWEnergyStationStaffLocalization.Text("smelting_room_responsible"), 27f,
                new Vector2(.08f, .23f), new Vector2(.92f, .30f));
            responsible.alignment = TextAlignmentOptions.Center;
            var talk = DLWObjectWindowUi.Button(details, "TalkToOren",
                DLWEnergyStationStaffLocalization.Text("talk_to_oren"),
                () => ShowEnergyStationStaffDialogue(page, EnergyStaffOren),
                new Vector2(.31f, .12f), new Vector2(.69f, .22f));
            DLWPhoneHudStyle.StationButton(talk);
        }

        private void ShowEnergyStationContacts(RectTransform station)
        {
            if (station == null) return;
            if (station.Find("EnergyStationContacts") is RectTransform existing)
            { existing.gameObject.SetActive(true); existing.SetAsLastSibling(); return; }
            RectTransform contacts = null;
            contacts = StationSection(station, "EnergyStationContacts", GameLocalization.Text("dlw.slums.ui.contact"),
                () => CloseEnergyStationPage(contacts));
            DLWObjectWindowUi.StationMenuCard(contacts, "Personnel", DLWEnergyStationStaffLocalization.Text("personnel"),
                null, "tavern-staff", () => ShowEnergyStationRoster(contacts, false), .53f, .79f);
            DLWObjectWindowUi.StationMenuCard(contacts, "Visitors", DLWEnergyStationStaffLocalization.Text("visitors"),
                null, "tavern-visitors", () => ShowEnergyStationRoster(contacts, true), .20f, .46f);
        }

        // Mirrors Quiet Drain's in-room roster: a tap on the table expands actual names
        // in place, and each name opens the normal fullscreen station dialogue.
        private void BindEnergyStationLobbyNames(Button summary, RectTransform station)
        {
            if (summary == null || station == null || summary.transform.parent is not RectTransform bubbles) return;
            var names = new GameObject("WarmCircuitLobbyNames", typeof(RectTransform)).GetComponent<RectTransform>();
            names.SetParent(bubbles, false);
            DLWMarketUi.SetAnchors(names, Vector2.zero, Vector2.one);
            names.SetAsLastSibling();
            var categories = new GameObject("ContactCategories", typeof(RectTransform)).GetComponent<RectTransform>();
            categories.SetParent(names, false);
            DLWMarketUi.SetAnchors(categories, Vector2.zero, Vector2.one);
            var staffNames = new GameObject("StaffNames", typeof(RectTransform)).GetComponent<RectTransform>();
            staffNames.SetParent(names, false);
            DLWMarketUi.SetAnchors(staffNames, Vector2.zero, Vector2.one);
            staffNames.gameObject.SetActive(false);
            Button Category(string key, string text, Vector2 position, UnityEngine.Events.UnityAction open)
            {
                var button=DLWObjectWindowUi.Button(categories,key,text,open,Vector2.zero,Vector2.one);
                button.image.rectTransform.anchorMin=button.image.rectTransform.anchorMax=position;
                DLWSlumsInteriorPresentation.Plaque(button);
                return button;
            }
            bool StaffQuestActive() => Sector34IntroductionAt("SpyGuildStation","oren-valt") ||
                DLWWarmCircuitMentorService.Stage(EnergyStaffSkill(EnergyStaffVek)) is 1 or 3 ||
                DLWWarmCircuitMentorService.Stage(EnergyStaffSkill(EnergyStaffTessa)) is 1 or 3 ||
                DLWWarmCircuitMentorService.Stage(EnergyStaffSkill(EnergyStaffOren)) is 1 or 3 ||
                SlumsQuestMarker("SpyGuildStation")==ActiveQuestMarker;
            var personnelCategory=Category("Personnel", DLWEnergyStationStaffLocalization.Text("personnel"),new Vector2(.57f,.66f),()=>
            {categories.gameObject.SetActive(false);staffNames.gameObject.SetActive(true);});
            DLWObjectActionRuntime.BindQuestTab(personnelCategory,
                ()=>SlumsQuestMarker("SpyGuildStation")=="!",StaffQuestActive,rightAligned:true);
            void OpenExistingContact(bool visitor)
            {
                if(visitor && !DLWShadowFoxVisitRuntime.IsAtStation("SpyGuildStation"))return;
                bubbles.gameObject.SetActive(false);
                ShowEnergyStationContacts(station);
                if(station.Find("EnergyStationContacts") is not RectTransform contacts)return;
                ShowEnergyStationRoster(contacts,visitor);
                var roster=contacts.Find(visitor?"EnergyStationVisitors":"EnergyStationPersonnel");
                var button=roster!=null?roster.Find(visitor?"ShadowFox":"GuildHost"):null;
                button?.GetComponent<Button>()?.onClick.Invoke();
            }
            var visitorNames=new GameObject("VisitorNames",typeof(RectTransform)).GetComponent<RectTransform>();
            visitorNames.SetParent(names,false);
            DLWMarketUi.SetAnchors(visitorNames,Vector2.zero,Vector2.one);
            visitorNames.gameObject.SetActive(false);
            var foxName=DLWObjectWindowUi.Button(visitorNames,"FoxName",GameLocalization.Text("dlw.lastlight.fox.name"),
                ()=>OpenExistingContact(true),Vector2.zero,Vector2.one);
            foxName.image.rectTransform.anchorMin=foxName.image.rectTransform.anchorMax=new Vector2(.68f,.66f);
            DLWSlumsInteriorPresentation.Plaque(foxName);
            var visitorCategory=Category("Visitors",DLWEnergyStationStaffLocalization.Text("visitors"),new Vector2(.79f,.66f),()=>
            {
                categories.gameObject.SetActive(false);
                visitorNames.gameObject.SetActive(true);
            });
            categories.gameObject.AddComponent<DLWQuietDrainLiveUi>().Configure(()=>
                visitorCategory.gameObject.SetActive(DLWShadowFoxVisitRuntime.IsAtStation("SpyGuildStation")));
            int row = 0;
            foreach (string staffId in new[] { EnergyStaffVek, EnergyStaffTessa, EnergyStaffOren })
            {
                string id = staffId;
                var card = DLWObjectWindowUi.Button(staffNames, "Contact_" + id, EnergyStaffName(id), () =>
                {
                    bubbles.gameObject.SetActive(false);
                    ShowEnergyStationStaffDialogue(station, id);
                }, Vector2.zero, Vector2.one);
                card.image.rectTransform.anchorMin = card.image.rectTransform.anchorMax = new Vector2(row % 2 == 0 ? .55f : .79f, .73f - .15f * (row / 2));
                card.image.rectTransform.anchoredPosition = Vector2.zero;
                row++;
                DLWSlumsInteriorPresentation.Plaque(card);
                string skillId = EnergyStaffSkill(id);
                DLWObjectActionRuntime.BindQuestTab(card, () => false,
                    () => (id == EnergyStaffOren && Sector34IntroductionAt("SpyGuildStation", "oren-valt")) ||
                        DLWWarmCircuitMentorService.Stage(skillId) is 1 or 3, rightAligned: true);
            }
            // Lev and the visiting Fox still use the established shared-contact dialogue
            // factory. Keep that route explicit so moving the resident staff inline does
            // not make either existing contact unreachable.
            var otherContacts = DLWObjectWindowUi.Button(staffNames, "OtherContacts",
                GameLocalization.Text("dlw.slums.ui.lev"), () =>
                {
                    OpenExistingContact(false);
                }, Vector2.zero, Vector2.one);
            otherContacts.image.rectTransform.anchorMin = otherContacts.image.rectTransform.anchorMax = new Vector2(.79f, .58f);
            otherContacts.image.rectTransform.anchoredPosition = Vector2.zero;
            DLWSlumsInteriorPresentation.Plaque(otherContacts);
            DLWObjectActionRuntime.BindQuestTab(otherContacts,
                ()=>!Sector34IntroductionAt("SpyGuildStation","oren-valt") && SlumsQuestMarker("SpyGuildStation")=="!",
                ()=>!Sector34IntroductionAt("SpyGuildStation","oren-valt") && SlumsQuestMarker("SpyGuildStation")==ActiveQuestMarker,
                rightAligned:true);
            names.gameObject.SetActive(false);
            summary.onClick.RemoveAllListeners();
            summary.onClick.AddListener(() =>
            {
                summary.gameObject.SetActive(false);
                staffNames.gameObject.SetActive(false);
                visitorNames.gameObject.SetActive(false);
                categories.gameObject.SetActive(true);
                names.gameObject.SetActive(true);
            });
            DLWStationClickSound.Bind(summary);
            bubbles.gameObject.AddComponent<DLWCopperTowerContactReset>().Configure(summary.gameObject, names.gameObject);
        }

        private void ShowEnergyStationRoster(RectTransform contacts, bool visitors)
        {
            if (contacts == null) return;
            string pageName = visitors ? "EnergyStationVisitors" : "EnergyStationPersonnel";
            if (contacts.Find(pageName) is RectTransform existing)
            { existing.gameObject.SetActive(true); existing.SetAsLastSibling(); return; }
            RectTransform roster = null;
            roster = StationSection(contacts, pageName, DLWEnergyStationStaffLocalization.Text(visitors ? "visitors" : "personnel"),
                () => CloseEnergyStationPage(roster));
            if (visitors)
            {
                var fox = DLWObjectWindowUi.StationMenuCard(roster, "ShadowFox", GameLocalization.Text("dlw.lastlight.fox.name"),
                    GameLocalization.Text("dlw.lastlight.fox.role"), "tavern-visitors", null, .43f, .69f);
                void ReturnToRoster()
                {
                    if (slumsContactWindow != null) slumsContactWindow.gameObject.SetActive(false);
                    if (!ReturnToFullscreenStationLobby(roster)) roster.SetAsLastSibling();
                }
                var presence = roster.gameObject.AddComponent<DLWShadowFoxGuildContactCard>();
                presence.Configure("SpyGuildStation", fox, () =>
                {
                    if (slumsContactWindow != null) slumsContactWindow.SetAsLastSibling();
                    ShowShadowFoxGuildConversation("SpyGuildStation", ReturnToRoster);
                }, ReturnToRoster);
                var visitorStatus = DLWObjectWindowUi.Label(roster, "VisitorStatus", "", 30f,
                    new Vector2(.12f, .28f), new Vector2(.88f, .42f));
                visitorStatus.alignment = TextAlignmentOptions.Center;
                roster.gameObject.AddComponent<DLWEnergyStationVisitorStatus>().Configure(visitorStatus);
                return;
            }
            float top = .80f;
            AddLev(top); top -= .19f;
            AddStaff(EnergyStaffVek, top); top -= .19f;
            AddStaff(EnergyStaffTessa, top); top -= .19f;
            AddStaff(EnergyStaffOren, top);

            void AddLev(float cardTop)
            {
                var lev = DLWObjectWindowUi.StationMenuCard(roster, "GuildHost", GameLocalization.Text("dlw.slums.ui.lev"),
                    GameLocalization.Text("dlw.slums.ui.spy_role"), "contacts", () =>
                    {
                        if (slumsContactWindow == null) return;
                        slumsContactWindow.SetAsLastSibling();
                        embeddedCompleted = () =>
                        {
                            if (slumsContactWindow != null) slumsContactWindow.gameObject.SetActive(false);
                            if (!ReturnToFullscreenStationLobby(roster)) roster.SetAsLastSibling();
                        };
                        ShowSlumsConversation();
                    }, cardTop - .18f, cardTop);
                DLWObjectActionRuntime.BindQuestTab(lev, () => !Sector34IntroductionAt("SpyGuildStation","oren-valt") && SlumsQuestMarker("SpyGuildStation") == "!",
                    () => !Sector34IntroductionAt("SpyGuildStation","oren-valt") && SlumsQuestMarker("SpyGuildStation") == ActiveQuestMarker, rightAligned: true);
                DLWObjectActionRuntime.BindActiveWorkCard(lev, () => DLWSpyContracts.CourierTurnInAtLev);
            }
            void AddStaff(string id, float cardTop)
            {
                var card = DLWObjectWindowUi.StationMenuCard(roster, "Staff_" + id, EnergyStaffName(id), EnergyStaffRole(id),
                    "tavern-staff", () => ShowEnergyStationStaffDialogue(roster, id), cardTop - .18f, cardTop);
                string skillId = EnergyStaffSkill(id);
                DLWObjectActionRuntime.BindQuestTab(card, () => false,
                    () => (id==EnergyStaffOren && Sector34IntroductionAt("SpyGuildStation","oren-valt")) || DLWWarmCircuitMentorService.Stage(skillId) is 1 or 3, rightAligned: true);
            }
        }

        private void ShowEnergyStationStaffDialogue(RectTransform roster, string staffId)
        {
            if (roster == null) return;
            if (roster.Find("EnergyStaffDialogue_" + staffId) is RectTransform opened)
            { opened.SetAsLastSibling(); return; }
            RectTransform page = null;
            page = StationSection(roster, "EnergyStaffDialogue_" + staffId, EnergyStaffName(staffId),
                () => CloseEnergyStationPage(page));
            var portraitArea = new GameObject("PortraitArea", typeof(RectTransform)).GetComponent<RectTransform>();
            portraitArea.SetParent(page, false);
            DLWMarketUi.SetAnchors(portraitArea, new Vector2(.045f, .27f), new Vector2(.33f, .82f));
            var avatar = new GameObject("Portrait", typeof(RectTransform), typeof(AspectRatioFitter)).GetComponent<RectTransform>();
            avatar.SetParent(portraitArea, false);
            avatar.GetComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            avatar.GetComponent<AspectRatioFitter>().aspectRatio = 1f;
            var image = new GameObject("PictureWindow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(avatar, false);
            DLWMarketUi.Stretch(image.rectTransform, Vector2.zero, Vector2.zero);
            image.sprite = global::DownloadedResources.Load<Sprite>(EnergyStaffPortrait(staffId));
            image.preserveAspect = true;
            image.raycastTarget = false;
            DLWDialoguePortraitFrame.Decorate(avatar, forceSlums: true);
            var role = DLWObjectWindowUi.Label(page, "Role", EnergyStaffRole(staffId), 29f,
                new Vector2(.045f, .12f), new Vector2(.33f, .26f));
            role.alignment = TextAlignmentOptions.Center;
            role.textWrappingMode = TextWrappingModes.Normal;
            var reading = new GameObject("ReadingArea", typeof(RectTransform)).GetComponent<RectTransform>();
            reading.SetParent(page, false);
            DLWMarketUi.SetAnchors(reading, new Vector2(.38f, .40f), new Vector2(.94f, .84f));
            var speech = DLWObjectWindowUi.ScrollText(reading, "Dialogue", 33f);
            var buttons = new List<Button>();
            var dialogueContent = new GameObject("NpcDialogueContent", typeof(RectTransform)).GetComponent<RectTransform>();
            dialogueContent.SetParent(page,false);
            DLWMarketUi.SetAnchors(dialogueContent,new Vector2(.02f,.025f),new Vector2(.98f,.865f));
            var displayName=DLWObjectWindowUi.Label(page,"NpcName",EnergyStaffName(staffId),40f,Vector2.zero,Vector2.one);
            DLWStationNpcDialogueTemplate.ApplyHeader(page);
            void Say(string text)
            { speech.text = text; reading.GetComponent<ScrollRect>().verticalNormalizedPosition = 1f; }
            Button Option(string caption, Action action, int index)
            {
                float left = index % 2 == 0 ? .38f : .675f;
                float bottom = index < 2 ? .235f : .09f;
                var button = DLWObjectWindowUi.Button(page, "Topic" + index, caption, () => action(),
                    new Vector2(left, bottom), new Vector2(left + .265f, bottom + .11f));
                DLWPhoneHudStyle.StationButton(button);
                var label = button.GetComponentInChildren<TMP_Text>(true);
                label.fontSizeMin = 23f; label.fontSizeMax = 31f; label.textWrappingMode = TextWrappingModes.Normal;
                buttons.Add(button);
                DLWStationNpcDialogueTemplate.Apply(dialogueContent,portraitArea,displayName,role,speech,buttons.ToArray());
                if(staffId==EnergyStaffOren)BindSector34IntroductionTab(dialogueContent.GetComponent<DLWSlumsDialogueStandard>(), "SpyGuildStation", "oren-valt");
                return button;
            }
            void ClearOptions()
            {
                foreach (Button button in buttons)
                    if (button != null) { button.gameObject.SetActive(false); Destroy(button.gameObject); }
                buttons.Clear();
            }
            void Topic(string key)
            { ClearOptions(); Say(EnergyStaffText(staffId, key)); Option(DLWEnergyStationStaffLocalization.Text("back_topics"), Topics, 0); }
            void Topics()
            {
                ClearOptions();
                Say(EnergyStaffText(staffId, "greeting"));
                Option(DLWEnergyStationStaffLocalization.Text("about_self"), () => Topic("self"), 0);
                Option(DLWEnergyStationStaffLocalization.Text("about_work"), () => Topic("work"), 1);
                Option(DLWEnergyStationStaffLocalization.Text("about_station"), () => Topic("station"), 2);
                Option(DLWEnergyStationStaffLocalization.Text("training"), OpenTraining, 3);
            }
            void OpenTraining()
            {
                ClearOptions();
                string skillId = EnergyStaffSkill(staffId);
                Say(DLWEnergyStationStaffLocalization.Text("training_offer"));
                Option(DLWEnergyStationStaffLocalization.Text("training_open"), () => ShowWarmCircuitProfessionDetail(page, skillId), 0);
                Option(DLWEnergyStationStaffLocalization.Text("back_topics"), Topics, 1);
            }
            Topics();
        }

        private void ShowWarmCircuitProfessions(RectTransform station)
        {
            if (station == null) return;
            if (station.Find("WarmCircuitProfessions") is RectTransform existing)
            { existing.SetAsLastSibling(); return; }
            RectTransform page = null;
            page = StationSection(station, "WarmCircuitProfessions", DLWEnergyStationStaffLocalization.Text("professions"),
                () => CloseEnergyStationPage(page));
            AddProfessionCard(DLWWarmCircuitMentorService.Electronics, .57f, .84f);
            AddProfessionCard(DLWWarmCircuitMentorService.Diagnostics, .31f, .55f);
            AddProfessionCard(DLWWarmCircuitMentorService.Materials, .055f, .295f);
            void AddProfessionCard(string skillId, float bottom, float top)
            {
                var card = DLWObjectWindowUi.StationMenuCard(page, "Profession_" + skillId,
                    GameLocalization.Text("dlw.professions.skill." + skillId),
                    DLWEnergyStationStaffLocalization.Text(skillId + ".card"), DLWProfessionsPanel.IconKey(skillId),
                    () => ShowWarmCircuitProfessionDetail(page, skillId), bottom, top);
                DLWObjectActionRuntime.BindQuestTab(card, () => false,
                    () => DLWWarmCircuitMentorService.Stage(skillId) is 1 or 3, rightAligned: true);
                var icon = card.transform.Find("PhoneHudIcon")?.GetComponent<Image>();
                Sprite professionSprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/" + skillId);
                if (icon == null || professionSprite == null) return;
                icon.sprite = professionSprite; icon.color = Color.white;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.025f, .025f), new Vector2(.255f, .975f));
                var title = card.GetComponentInChildren<TMP_Text>();
                DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(.28f, .48f), new Vector2(.84f, .88f));
                if (card.transform.Find("Description") is RectTransform description)
                    DLWMarketUi.SetAnchors(description, new Vector2(.28f, .10f), new Vector2(.84f, .48f));
            }
        }

        private void ShowWarmCircuitProfessionDetail(RectTransform parent, string skillId)
        {
            if (parent == null || !DLWWarmCircuitMentorService.Supports(skillId)) return;
            string pageName = "WarmCircuitProfession_" + skillId;
            if (parent.Find(pageName) is RectTransform existing)
            { existing.SetAsLastSibling(); return; }
            RectTransform page = null;
            page = StationSection(parent, pageName, GameLocalization.Text("dlw.professions.skill." + skillId),
                () => CloseEnergyStationPage(page));
            string ownerToken = ProfileService.GetCurrentSessionToken();
            string ownerCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId;
            var icon = DLWMarketUi.CreateImage(page, "ProfessionIcon", Color.white);
            icon.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/SkillIcons/" + skillId);
            icon.preserveAspect = true; icon.raycastTarget = false;
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.06f, .57f), new Vector2(.24f, .83f));
            var description = DLWObjectWindowUi.Label(page, "Description",
                DLWEnergyStationStaffLocalization.Text(skillId + ".description"), 30f,
                new Vector2(.28f, .57f), new Vector2(.94f, .84f));
            description.alignment = TextAlignmentOptions.MidlineLeft;
            description.textWrappingMode = TextWrappingModes.Normal;
            (RectTransform card, TMP_Text value, Button action) solCard = default;
            (RectTransform card, TMP_Text value, Button action) reputationCard = default;
            TMP_Text status = null;
            Button primary = null;
            DLWWarmCircuitMentorService.Response response = null;
            DLWWarmCircuitMentorService.ProfessionState state = null;
            bool busy = false;
            solCard = PaymentCard("SOL", DLWImperialCurrencyService.IconPath,
                DLWEnergyStationStaffLocalization.Text("pay_sol"), .07f, "sol");
            reputationCard = PaymentCard("Reputation", SlumsReputationIconPath,
                DLWEnergyStationStaffLocalization.Text("pay_reputation"), .515f, "reputation");
            status = DLWObjectWindowUi.Label(page, "Status", "", 28f,
                new Vector2(.08f, .18f), new Vector2(.92f, .29f));
            status.alignment = TextAlignmentOptions.Center;
            status.textWrappingMode = TextWrappingModes.Normal;
            primary = DLWObjectWindowUi.Button(page, "Primary", DLWEnergyStationStaffLocalization.Text("retry"),
                Primary, new Vector2(.31f, .07f), new Vector2(.69f, .18f));
            DLWPhoneHudStyle.StationButton(primary);
            LoadStatus();

            (RectTransform card, TMP_Text value, Button action) PaymentCard(string name, string iconPath,
                string caption, float left, string method)
            {
                var surface = DLWMarketUi.CreateImage(page, name, Color.white);
                DLWPhoneHudStyle.GlassPanel(surface, 20f);
                RectTransform card = surface.rectTransform;
                DLWMarketUi.SetAnchors(card, new Vector2(left, .31f), new Vector2(left + .415f, .55f));
                var paymentIcon = DLWMarketUi.CreateImage(card, "Icon", Color.white);
                paymentIcon.sprite = global::DownloadedResources.Load<Sprite>(iconPath);
                paymentIcon.preserveAspect = true; paymentIcon.raycastTarget = false;
                DLWMarketUi.SetAnchors(paymentIcon.rectTransform, new Vector2(.05f, .30f), new Vector2(.25f, .90f));
                var value = DLWObjectWindowUi.Label(card, "Value", "—", 34f,
                    new Vector2(.29f, .36f), new Vector2(.95f, .69f));
                value.alignment = TextAlignmentOptions.Center; value.fontStyle = FontStyles.Bold;
                var heading = DLWObjectWindowUi.Label(card, "Heading",
                    DLWEnergyStationStaffLocalization.Text(method == "sol" ? "balance" : "slums_reputation"), 22f,
                    new Vector2(.29f, .68f), new Vector2(.95f, .94f));
                heading.alignment = TextAlignmentOptions.Center;
                var action = DLWObjectWindowUi.Button(card, "Action", caption, () => Offer(method),
                    new Vector2(.06f, .07f), new Vector2(.94f, .40f));
                DLWPhoneHudStyle.StationButton(action);
                return (card, value, action);
            }
            void LoadStatus()
            {
                if (busy || page == null) return;
                busy = true; SetBusy();
                StartCoroutine(DLWWarmCircuitMentorService.Status(skillId, Apply));
            }
            void Offer(string method)
            {
                if (busy || page == null) return;
                busy = true; SetBusy();
                StartCoroutine(DLWWarmCircuitMentorService.Offer(skillId, method, result =>
                {
                    if (page == null || ownerToken != ProfileService.GetCurrentSessionToken() ||
                        ownerCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId) return;
                    bool newlyAccepted = state?.accepted != true && result?.success == true &&
                        !result.replayed && result.Get(skillId)?.accepted == true;
                    Apply(result);
                    if (newlyAccepted) PlayQuestSound();
                }));
            }
            void Primary()
            {
                if (busy) return;
                if (state?.accepted == true && !state.lessonCompleted)
                { ShowWarmCircuitLesson(page, skillId, LoadStatus); return; }
                if (state?.rewardPending == true && !state.unlocked)
                {
                    busy = true; SetBusy();
                    StartCoroutine(DLWWarmCircuitMentorService.Claim(skillId, result =>
                    {
                        if (page == null || ownerToken != ProfileService.GetCurrentSessionToken() ||
                            ownerCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId) return;
                        bool newlyUnlocked = state?.unlocked != true && result?.success == true &&
                            !result.replayed && result.Get(skillId)?.unlocked == true;
                        Apply(result);
                        if (newlyUnlocked) PlayQuestSound();
                    }));
                    return;
                }
                LoadStatus();
            }
            void Apply(DLWWarmCircuitMentorService.Response result)
            {
                if (page == null || ownerToken != ProfileService.GetCurrentSessionToken() ||
                    ownerCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId) return;
                busy = false; response = result; state = result?.Get(skillId); Render();
            }
            void SetBusy()
            {
                solCard.action.interactable = reputationCard.action.interactable = primary.interactable = false;
                status.text = DLWEnergyStationStaffLocalization.Text("loading");
            }
            void Render()
            {
                bool choosing = state != null && !state.unlocked && !state.accepted;
                solCard.card.gameObject.SetActive(choosing);
                reputationCard.card.gameObject.SetActive(choosing);
                if (choosing)
                {
                    long solars = response?.wallet?.solars ?? 0;
                    int solCost = response?.solCost ?? 1000;
                    int reputation = response?.sectorReputation ?? 0;
                    int required = response?.requiredSectorReputation ?? 50;
                    solCard.value.text = solars + " SOL";
                    reputationCard.value.text = reputation + " / " + required;
                    solCard.action.interactable = solars >= solCost;
                    reputationCard.action.interactable = reputation >= required;
                }
                DLWMarketUi.SetAnchors(status.rectTransform, new Vector2(.08f, choosing ? .18f : .37f),
                    new Vector2(.92f, choosing ? .29f : .49f));
                DLWMarketUi.SetAnchors(primary.image.rectTransform, new Vector2(.31f, choosing ? .07f : .21f),
                    new Vector2(.69f, choosing ? .18f : .34f));
                primary.gameObject.SetActive(!choosing || response?.success != true);
                primary.interactable = true;
                string statusKey = response == null || response.success != true ? ErrorKey(response?.error) :
                    state?.unlocked == true ? "profession_unlocked" : state?.rewardPending == true ? "lesson_complete" :
                    state?.accepted == true ? "quest_accepted" : "choose_method";
                status.text = DLWEnergyStationStaffLocalization.Text(statusKey);
                primary.GetComponentInChildren<TMP_Text>(true).text = DLWEnergyStationStaffLocalization.Text(
                    response?.success != true ? "retry" : state?.rewardPending == true ? "claim_profession" :
                    state?.accepted == true && !state.lessonCompleted ? "begin_lesson" : "refresh");
            }
        }

        private void ShowWarmCircuitLesson(RectTransform parent, string skillId, Action completed)
        {
            if (parent == null || parent.Find("WarmCircuitLesson") != null) return;
            RectTransform page = null;
            page = StationSection(parent, "WarmCircuitLesson", DLWEnergyStationStaffLocalization.Text(skillId + ".lesson_title"),
                () => CloseEnergyStationPage(page));
            string ownerToken = ProfileService.GetCurrentSessionToken();
            string ownerCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId;
            var reading = new GameObject("LessonReadingArea", typeof(RectTransform)).GetComponent<RectTransform>();
            reading.SetParent(page, false);
            DLWMarketUi.SetAnchors(reading, new Vector2(.08f, .25f), new Vector2(.92f, .84f));
            var lesson = DLWObjectWindowUi.ScrollText(reading, "LessonText", 34f);
            var progress = DLWObjectWindowUi.Label(page, "LessonProgress", "", 25f,
                new Vector2(.18f, .18f), new Vector2(.82f, .25f));
            progress.alignment = TextAlignmentOptions.Center;
            int index = 0;
            bool busy = false;
            Button next = null;
            next = DLWObjectWindowUi.Button(page, "LessonNext", "", Next,
                new Vector2(.31f, .07f), new Vector2(.69f, .18f));
            DLWPhoneHudStyle.StationButton(next);
            Render();
            void Render()
            {
                lesson.text = DLWEnergyStationStaffLocalization.Text(skillId + ".lesson_" + (index + 1));
                reading.GetComponent<ScrollRect>().verticalNormalizedPosition = 1f;
                progress.text = DLWEnergyStationStaffLocalization.Format("lesson_progress", index + 1, 3);
                next.GetComponentInChildren<TMP_Text>(true).text = DLWEnergyStationStaffLocalization.Text(
                    index < 2 ? "lesson_next" : "finish_lesson");
                next.interactable = !busy;
            }
            void Next()
            {
                if (busy) return;
                if (index < 2) { index++; Render(); return; }
                busy = true; next.interactable = false;
                lesson.text = DLWEnergyStationStaffLocalization.Text("loading");
                StartCoroutine(DLWWarmCircuitMentorService.Lesson(skillId, response =>
                {
                    if (page == null || ownerToken != ProfileService.GetCurrentSessionToken() ||
                        ownerCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId) return;
                    if (response?.success == true)
                    { CloseEnergyStationPage(page); completed?.Invoke(); return; }
                    busy = false;
                    lesson.text = DLWEnergyStationStaffLocalization.Text(ErrorKey(response?.error));
                    next.GetComponentInChildren<TMP_Text>(true).text = DLWEnergyStationStaffLocalization.Text("retry");
                    next.interactable = true;
                }));
            }
        }

        private static string ErrorKey(string error) => error switch
        {
            "insufficient-solars" or "not-enough-solars" => "not_enough_sol",
            "slums-reputation-required" or "sector-reputation-required" => "reputation_required",
            "station-out-of-range" or "station-too-far" => "station_required",
            "mentor-quest-required" or "profession-quest-required" => "quest_required",
            "mentor-lesson-required" => "lesson_required",
            "character-busy" => "character_busy",
            _ => "request_failed"
        };

        private static string EnergyStaffName(string staffId) => DLWEnergyStationStaffLocalization.Text(staffId + ".name");
        private static string EnergyStaffRole(string staffId) => DLWEnergyStationStaffLocalization.Text(staffId + ".role");
        private static string EnergyStaffText(string staffId, string topic) => DLWEnergyStationStaffLocalization.Text(staffId + "." + topic);
        private static string EnergyStaffSkill(string staffId) => staffId switch
        {
            EnergyStaffVek => DLWWarmCircuitMentorService.Electronics,
            EnergyStaffTessa => DLWWarmCircuitMentorService.Diagnostics,
            EnergyStaffOren => DLWWarmCircuitMentorService.Materials,
            _ => null
        };
        private static string EnergyStaffPortrait(string staffId) => staffId switch
        {
            EnergyStaffVek => "DynastyLegacy/dlw_npc_vek_rann_slums_v1",
            EnergyStaffTessa => "DynastyLegacy/dlw_npc_tessa_dorn_slums_v1",
            EnergyStaffOren => "DynastyLegacy/dlw_npc_oren_valt_slums_v1",
            _ => null
        };
        private void ShowLockedGuildSpeaker(RectTransform owner, bool mira, bool fox=false)
        {
            if(owner==null || owner.Find("GuildSpeakerRefusal")!=null)return;
            RectTransform page=null;
            void CloseRefusal(){ReturnToFullscreenStationLobby(owner);if(slumsContactWindow!=null)slumsContactWindow.gameObject.SetActive(false);if(page!=null){page.gameObject.SetActive(false);Destroy(page.gameObject);}}
            page=StationSection(owner,"GuildSpeakerRefusal",fox?GameLocalization.Text("dlw.lastlight.fox.name"):mira?QuietDrainName("mira"):GameLocalization.Text("dlw.slums.ui.lev"),CloseRefusal);
            page.gameObject.AddComponent<DLWSlumsFullscreenFrame>();
            var text=DLWObjectWindowUi.Label(page,"RefusalText",DLWEnergyStationStaffLocalization.Text(fox?"refusal_fox":mira?"refusal_mira":"refusal_spy"),48f,
                new Vector2(.08f,.32f),new Vector2(.92f,.78f));
            text.enableAutoSizing=false;text.textWrappingMode=TextWrappingModes.Normal;
            text.alignment=TextAlignmentOptions.MidlineLeft;
            var reply=DLWObjectWindowUi.Button(page,"Reply",DLWEnergyStationStaffLocalization.Text("refusal_reply_"+UnityEngine.Random.Range(0,4)),
                CloseRefusal,new Vector2(.28f,.09f),new Vector2(.72f,.23f));
            DLWRadaMobileDialogue.StyleButton(reply);DLWStationClickSound.Bind(reply);
        }

        private static bool ReturnToFullscreenStationLobby(RectTransform origin)
        {
            for(Transform parent=origin;parent!=null;parent=parent.parent)
            {
                if(parent.Find("WarmCircuitHallViewport")==null && parent.Find("QuietDrainViewport")==null &&
                    parent.Find("QuietDrainEntryViewport")==null)continue;
                foreach(var rect in parent.GetComponentsInChildren<RectTransform>(true))
                    if(rect.name is "EnergyStationContacts" or "EnergyStationPersonnel" or "EnergyStationVisitors" or
                        "QuietDrainContacts" or "QuietDrainPersonnel" or "QuietDrainVisitors")
                        rect.gameObject.SetActive(false);
                return true;
            }
            return false;
        }

        private static void CloseEnergyStationPage(RectTransform page)
        {
            if(page==null)return;
            if(page.name.StartsWith("EnergyStaffDialogue_"))ReturnToFullscreenStationLobby(page);
            page.gameObject.SetActive(false);Destroy(page.gameObject);
        }
    }

    internal sealed class DLWEnergyStationVisitorStatus : MonoBehaviour
    {
        private TMP_Text label;

        internal void Configure(TMP_Text target)
        {
            label = target;
            Refresh();
        }

        private void Update() => Refresh();

        private void Refresh()
        {
            if (label == null) return;
            bool present = DLWShadowFoxVisitRuntime.IsAtStation("SpyGuildStation");
            label.gameObject.SetActive(!present);
            if (!present) label.text = DLWEnergyStationStaffLocalization.Text(
                DLWShadowFoxVisitRuntime.HasSnapshot ? "visitors_empty" : "visitors_loading");
        }
    }
}
