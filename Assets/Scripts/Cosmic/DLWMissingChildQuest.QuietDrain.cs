using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private const string QuietDrainRen = "thieves-water-hauler-ren-tar";
        private const string QuietDrainLina = "thieves-water-operator-lina-voss";

        private static string QuietDrainText(string key) => GameLocalization.Text("dlw.quietdrain." + key);
        private static bool QuietDrainHere(string actor) => actor switch
        {
            "ren" => DLWThievesWaterRuntime.IsStaffPresent(QuietDrainRen),
            "lina" => DLWThievesWaterRuntime.IsStaffPresent(QuietDrainLina),
            "fox" => DLWShadowFoxVisitRuntime.IsAtStation(OldSignSellerStation),
            _ => true
        };
        private static bool QuietDrainTalkable(string actor) => actor switch
        {
            "ren" => DLWThievesWaterRuntime.CanTalkTo(QuietDrainRen),
            "lina" => DLWThievesWaterRuntime.CanTalkTo(QuietDrainLina),
            _ => QuietDrainHere(actor)
        };
        private static string QuietDrainName(string actor) => GameLocalization.Text(actor switch
        {
            "ren" => "dlw.guildwater.hauler",
            "lina" => "dlw.guildwater.operator",
            "fox" => "dlw.lastlight.fox.name",
            _ => "dlw.slums.ui.mira"
        });
        private static string QuietDrainRole(string actor) => GameLocalization.Text(actor switch
        {
            "ren" => "dlw.guildwater.hauler_role",
            "lina" => "dlw.guildwater.operator_role",
            "fox" => "dlw.lastlight.fox.role",
            _ => "dlw.slums.ui.thief_role"
        });
        private static string QuietDrainPortrait(string actor) => actor switch
        {
            "ren" => "DynastyLegacy/dlw_npc_ren_tar_slums_v1",
            "lina" => "DynastyLegacy/dlw_npc_lina_voss_slums_v1",
            "fox" => "DynastyLegacy/dlw_npc_fox_of_shadows_v4",
            _ => "DynastyLegacy/dlw_npc_mira_sevin_v1"
        };

        private string QuietDrainCounts()
        {
            string staff = DLWThievesWaterRuntime.Current == null ? "—" :
                (1 + (QuietDrainHere("ren") ? 1 : 0) + (QuietDrainHere("lina") ? 1 : 0)).ToString();
            string visitors = DLWShadowFoxVisitRuntime.HasSnapshot ? (QuietDrainHere("fox") ? "1" : "0") : "—";
            return GameLocalization.Format("dlw.quietdrain.counts", staff, visitors);
        }

        private void BindQuietDrainSummary(Button card)
        {
            var label = card.transform.Find("Description")?.GetComponent<TMP_Text>();
            card.gameObject.AddComponent<DLWQuietDrainLiveUi>().Configure(() =>
            {
                if (label != null) label.text = QuietDrainCounts();
            });
        }

        private RectTransform QuietDrainContactsRoot(RectTransform station)
        {
            if (station.Find("QuietDrainContacts") is RectTransform existing)
            {
                existing.gameObject.SetActive(true);
                existing.SetAsLastSibling();
                return existing;
            }
            RectTransform menu = null;
            menu = StationSection(station, "QuietDrainContacts", GameLocalization.Text("dlw.slums.ui.contact"),
                () => CloseQuietDrainPage(menu));
            var staff = DLWObjectWindowUi.StationMenuCard(menu, "Personnel", QuietDrainText("personnel"),
                null, "tavern-staff", () => QuietDrainRoster(menu, false), .53f, .79f);
            DLWObjectActionRuntime.BindQuestTab(staff,
                () => !Sector34IntroductionAt(OldSignSellerStation,"lina-voss") && SlumsQuestMarker(OldSignSellerStation) == "!",
                () => !Sector34IntroductionAt(OldSignSellerStation,"lina-voss") && SlumsQuestMarker(OldSignSellerStation) == ActiveQuestMarker, rightAligned: true);
            var visitors = DLWObjectWindowUi.StationMenuCard(menu, "Visitors", QuietDrainText("visitors"),
                null, "tavern-visitors", () => QuietDrainRoster(menu, true), .20f, .46f);
            menu.gameObject.AddComponent<DLWQuietDrainLiveUi>().Configure(() =>
            {
                string count = DLWThievesWaterRuntime.Current == null ? "—" :
                    (1 + (QuietDrainHere("ren") ? 1 : 0) + (QuietDrainHere("lina") ? 1 : 0)).ToString();
                staff.GetComponentInChildren<TMP_Text>(true).text =
                    GameLocalization.Format("dlw.quietdrain.staff_count", count);
                visitors.GetComponentInChildren<TMP_Text>(true).text = GameLocalization.Format("dlw.quietdrain.visitor_count",
                    DLWShadowFoxVisitRuntime.HasSnapshot ? (QuietDrainHere("fox") ? "1" : "0") : "—");
            });
            return menu;
        }

        private void ShowQuietDrainContacts(RectTransform station)
        {
            // Quest shortcuts and object taps must converge on the same in-room roster.
            var names = station != null ? FindQuietDrainLobbyNames(station) : null;
            if (names != null)
            {
                foreach (string legacy in new[] { "QuietDrainContacts", "QuietDrainPersonnel", "QuietDrainVisitors" })
                    station.Find(legacy)?.gameObject.SetActive(false);
                names.parent.gameObject.SetActive(true);
                var summary = names.parent.Find("ContactAction");
                if(summary!=null)summary.gameObject.SetActive(false);
                names.gameObject.SetActive(true);
                names.SetAsLastSibling();
                return;
            }
            QuietDrainContactsRoot(station);
        }

        private static RectTransform FindQuietDrainLobbyNames(RectTransform station)
        {
            foreach(var rect in station.GetComponentsInChildren<RectTransform>(true))
                if(rect.name=="QuietDrainLobbyNames")return rect;
            return null;
        }

        private void BindQuietDrainLobbyNames(Button summary, RectTransform station)
        {
            var bubbles = summary.transform.parent as RectTransform;
            if (bubbles == null) return;
            var names = new GameObject("QuietDrainLobbyNames", typeof(RectTransform)).GetComponent<RectTransform>();
            names.SetParent(bubbles, false);
            DLWMarketUi.SetAnchors(names, Vector2.zero, Vector2.one);
            var cards = new Dictionary<string, Button>();
            foreach (string id in new[] { "mira", "lina", "ren", "fox" })
            {
                string actor = id;
                var card = DLWObjectWindowUi.Button(names, "Contact_" + actor, QuietDrainName(actor), () =>
                {
                    if (!QuietDrainTalkable(actor)) return;
                    bubbles.gameObject.SetActive(false);
                    ShowQuietDrainActor(station, actor);
                }, Vector2.zero, Vector2.one);
                var rect = card.image.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.23f,.83f);
                rect.anchoredPosition = Vector2.zero;
                DLWSlumsInteriorPresentation.Plaque(card);
                if (actor == "lina") DLWObjectActionRuntime.BindQuestTab(card, () => false,
                    () => Sector34IntroductionAt(OldSignSellerStation,"lina-voss"), rightAligned: true);
                if (actor == "mira") DLWObjectActionRuntime.BindQuestTab(card,
                    () => !Sector34IntroductionAt(OldSignSellerStation,"lina-voss") && SlumsQuestMarker(OldSignSellerStation) == "!",
                    () => !Sector34IntroductionAt(OldSignSellerStation,"lina-voss") && SlumsQuestMarker(OldSignSellerStation) == ActiveQuestMarker,
                    rightAligned: true);
                cards.Add(actor,card);
            }
            names.gameObject.AddComponent<DLWQuietDrainLiveUi>().Configure(() =>
            {
                int row = 0;
                foreach (var pair in cards)
                {
                    bool here = QuietDrainHere(pair.Key);
                    pair.Value.gameObject.SetActive(here);
                    pair.Value.interactable = QuietDrainTalkable(pair.Key);
                    if (here) pair.Value.image.rectTransform.anchoredPosition = new Vector2(0f,-132f * row++);
                }
            });
            names.gameObject.SetActive(false);
            summary.onClick.RemoveAllListeners();
            summary.onClick.AddListener(() => { summary.gameObject.SetActive(false); names.gameObject.SetActive(true); });
            bubbles.gameObject.AddComponent<DLWCopperTowerContactReset>().Configure(summary.gameObject,names.gameObject);
        }

        private RectTransform QuietDrainRoster(RectTransform contacts, bool visitors)
        {
            string name = visitors ? "QuietDrainVisitors" : "QuietDrainPersonnel";
            if (contacts.Find(name) is RectTransform existing)
            {
                existing.gameObject.SetActive(true);
                existing.SetAsLastSibling();
                return existing;
            }
            RectTransform roster = null;
            roster = StationSection(contacts, name, QuietDrainText(visitors ? "visitors" : "personnel"),
                () => CloseQuietDrainPage(roster));
            string[] actors = visitors ? new[] { "fox" } : new[] { "mira", "lina", "ren" };
            var cards = new Dictionary<string, Button>();
            foreach (string actorId in actors)
            {
                string actor = actorId;
                var card = DLWObjectWindowUi.StationMenuCard(roster, "Actor_" + actor,
                    QuietDrainName(actor), QuietDrainRole(actor), actor == "fox" ? "tavern-visitors" : "tavern-staff",
                    () => ShowQuietDrainActor(roster, actor), .1f, .3f);
                cards.Add(actor, card);
                if(actor=="lina")DLWObjectActionRuntime.BindQuestTab(card,()=>false,
                    ()=>Sector34IntroductionAt("ThievesGuildStation","lina-voss"),rightAligned:true);
                if (actor == "mira") DLWObjectActionRuntime.BindQuestTab(card,
                    () => !Sector34IntroductionAt(OldSignSellerStation,"lina-voss") && SlumsQuestMarker(OldSignSellerStation) == "!",
                    () => !Sector34IntroductionAt(OldSignSellerStation,"lina-voss") && SlumsQuestMarker(OldSignSellerStation) == ActiveQuestMarker, rightAligned: true);
            }
            var status = DLWObjectWindowUi.Label(roster, "PresenceStatus", "", 28f,
                new Vector2(.08f,.025f), new Vector2(.92f,.12f));
            status.alignment = TextAlignmentOptions.Center;
            var retry = DLWObjectWindowUi.Button(roster, "RetryPresence", QuietDrainText("retry"),
                DLWThievesWaterRuntime.RequestRefresh, new Vector2(.34f,.025f), new Vector2(.66f,.12f));
            DLWPhoneHudStyle.StationButton(retry);
            roster.gameObject.AddComponent<DLWQuietDrainLiveUi>().Configure(() =>
            {
                var visible = new List<Button>();
                foreach (string actor in actors)
                {
                    Button card = cards[actor];
                    bool here = QuietDrainHere(actor);
                    card.gameObject.SetActive(here);
                    card.interactable = here && QuietDrainTalkable(actor);
                    var description = card.transform.Find("Description")?.GetComponent<TMP_Text>();
                    if (description != null) description.text = QuietDrainRole(actor) +
                        (here && !card.interactable ? " · " + QuietDrainText("busy") : "");
                    if (here) visible.Add(card);
                }
                float height = Mathf.Min(.27f, (.68f - Mathf.Max(0,visible.Count-1)*.025f)/Mathf.Max(1,visible.Count));
                float top = .51f + (visible.Count*height + Mathf.Max(0,visible.Count-1)*.025f)*.5f;
                for (int i=0;i<visible.Count;i++)
                    DLWMarketUi.SetAnchors(visible[i].image.rectTransform,
                        new Vector2(.075f, top-height-i*(height+.025f)), new Vector2(.925f, top-i*(height+.025f)));
                bool unknown = visitors ? !DLWShadowFoxVisitRuntime.HasSnapshot : DLWThievesWaterRuntime.Current == null;
                retry.gameObject.SetActive(!visitors && unknown);
                status.gameObject.SetActive(visitors || !unknown);
                status.text = unknown ? (visitors ? QuietDrainText("loading") : DLWThievesWaterRuntime.DataStatusText) :
                    visitors && visible.Count == 0 ? QuietDrainText("empty_visitors") : "";
                // Preserve the actual error above the retry action instead of an endless loading message.
                if (!visitors && unknown)
                {
                    status.gameObject.SetActive(true);
                    DLWMarketUi.SetAnchors(status.rectTransform, new Vector2(.08f,.115f), new Vector2(.92f,.19f));
                }
                else DLWMarketUi.SetAnchors(status.rectTransform, new Vector2(.08f,.025f), new Vector2(.92f,.12f));
            });
            return roster;
        }

        private void ShowQuietDrainMiraConversation()
        {
            if (slumsStationWindow == null) return;
            if (slumsContactWindow != null) slumsContactWindow.gameObject.SetActive(false);
            ShowQuietDrainActor(slumsStationWindow, "mira");
        }

        private void ShowQuietDrainActor(RectTransform roster, string actor)
        {
            if (roster == null || !QuietDrainTalkable(actor)) return;
            if(actor=="fox" && !FoxConversationEnabled)
            {ShowLockedGuildSpeaker(roster,false,fox:true);return;}
            if(actor=="mira" && !DLWSpyContracts.ThievesUnlocked)
            {ShowLockedGuildSpeaker(roster,true);return;}
            if (roster.Find("QuietDrainActor_" + actor) is RectTransform existing)
            { existing.SetAsLastSibling(); return; }
            RectTransform page = null;
            void Close() { ReturnToFullscreenStationLobby(page); CloseQuietDrainPage(page); }
            page = StationSection(roster, "QuietDrainActor_" + actor, QuietDrainName(actor), Close);
            var area = new GameObject("PortraitArea", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(page, false);
            DLWMarketUi.SetAnchors(area, new Vector2(.045f,.27f), new Vector2(.33f,.82f));
            var avatar = new GameObject("Portrait", typeof(RectTransform), typeof(AspectRatioFitter)).GetComponent<RectTransform>();
            avatar.SetParent(area, false);
            var fit = avatar.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1f;
            var picture = new GameObject("PictureWindow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            picture.transform.SetParent(avatar, false);
            DLWMarketUi.Stretch(picture.rectTransform, Vector2.zero, Vector2.zero);
            picture.sprite = global::DownloadedResources.Load<Sprite>(QuietDrainPortrait(actor));
            picture.preserveAspect = true; picture.raycastTarget = false;
            DLWDialoguePortraitFrame.Decorate(avatar);
            var role = DLWObjectWindowUi.Label(page, "Role", QuietDrainRole(actor), 29f,
                new Vector2(.045f,.12f), new Vector2(.33f,.26f));
            role.alignment = TextAlignmentOptions.Center;
            role.textWrappingMode = TextWrappingModes.Normal;
            var reading = new GameObject("ReadingArea", typeof(RectTransform)).GetComponent<RectTransform>();
            reading.SetParent(page, false);
            DLWMarketUi.SetAnchors(reading, new Vector2(.38f,.40f), new Vector2(.94f,.84f));
            var speech = DLWObjectWindowUi.ScrollText(reading, "Dialogue", 33f);
            var buttons = new List<Button>();
            var dialogueContent = new GameObject("NpcDialogueContent", typeof(RectTransform)).GetComponent<RectTransform>();
            dialogueContent.SetParent(page,false);
            DLWMarketUi.SetAnchors(dialogueContent,new Vector2(.02f,.025f),new Vector2(.98f,.865f));
            var displayName=DLWObjectWindowUi.Label(page,"NpcName",QuietDrainName(actor),40f,Vector2.zero,Vector2.one);
            DLWStationNpcDialogueTemplate.ApplyHeader(page);
            Button Option(string caption, Action action, int index)
            {
                float left = index%2 == 0 ? .38f : .675f;
                float bottom = index<2 ? .235f : .09f;
                var button = DLWObjectWindowUi.Button(page, "Topic"+index, caption, () => action(),
                    new Vector2(left,bottom), new Vector2(left+.265f,bottom+.11f));
                DLWPhoneHudStyle.StationButton(button);
                var label = button.GetComponentInChildren<TMP_Text>(true);
                label.fontSizeMin = 23f; label.fontSizeMax = 31f;
                label.textWrappingMode = TextWrappingModes.Normal;
                buttons.Add(button);
                DLWStationNpcDialogueTemplate.Apply(dialogueContent,area,displayName,role,speech,buttons.ToArray());
                if(actor=="lina")BindSector34IntroductionTab(dialogueContent.GetComponent<DLWSlumsDialogueStandard>(), "ThievesGuildStation", "lina-voss");
                return button;
            }
            void ClearOptions()
            {
                foreach (Button button in buttons)
                    if (button != null) { button.gameObject.SetActive(false); Destroy(button.gameObject); }
                buttons.Clear();
            }
            void Say(string text)
            {
                speech.text = text;
                reading.GetComponent<ScrollRect>().verticalNormalizedPosition = 1f;
            }
            void Topic(string key)
            {
                ClearOptions();
                Say(actor == "fox" ? GameLocalization.Text("dlw.lastlight.fox."+key) : QuietDrainText(actor+"."+key));
                Option(QuietDrainText("back_topics"), Topics, 0);
            }
            void Topics()
            {
                ClearOptions();
                Say(actor == "fox" ? GameLocalization.Text("dlw.lastlight.fox.greeting") : QuietDrainText(actor+".greeting"));
                if (actor == "fox")
                {
                    Option(GameLocalization.Text("dlw.lastlight.fox.ask_route"), () => Topic("route"), 0);
                    Option(GameLocalization.Text("dlw.lastlight.fox.ask_trust"), () => Topic("trust"), 1);
                }
                else
                {
                    Option(QuietDrainText("about_self"), () => Topic("self"), 0);
                    Option(QuietDrainText("about_work"), () => Topic("work"), 1);
                    Option(QuietDrainText("about_station"), () => Topic("station"), 2);
                    if (actor == "mira")
                    {
                        var jobs = Option(GameLocalization.Text("dlw.slums.ui.jobs"), () =>
                        {
                            Close();
                            ShowSlumsJobs();
                        }, 3);
                        DLWObjectActionRuntime.BindQuestTab(jobs,
                            () => !Sector34IntroductionAt(OldSignSellerStation,"lina-voss") && SlumsQuestMarker(OldSignSellerStation) == "!",
                            () => !Sector34IntroductionAt(OldSignSellerStation,"lina-voss") && SlumsQuestMarker(OldSignSellerStation) == ActiveQuestMarker, rightAligned: true);
                    }
                }
            }
            Topics();
            page.gameObject.AddComponent<DLWQuietDrainLiveUi>().Configure(() =>
            {
                if (!QuietDrainTalkable(actor)) Close();
            });
        }

        private static void CloseQuietDrainPage(RectTransform page)
        {
            if (page == null) return;
            page.gameObject.SetActive(false);
            Destroy(page.gameObject);
        }

        private void ShowQuietDrainRooms(RectTransform station)
        {
            if (station.Find("QuietDrainRooms") is RectTransform existing)
            { existing.SetAsLastSibling(); return; }
            RectTransform menu = null;
            menu = StationSection(station, "QuietDrainRooms", QuietDrainText("rooms"), () => CloseQuietDrainPage(menu));
            DLWObjectWindowUi.StationMenuCard(menu, "WaterWorkshop", QuietDrainText("workshop"), null,
                "crafting", () => OpenQuietDrainRoom(menu, 0), .53f,.79f);
            DLWObjectWindowUi.StationMenuCard(menu, "WaterWarehouse", QuietDrainText("warehouse"), null,
                "warehouse", () => OpenQuietDrainRoom(menu, 1), .20f,.46f);
        }

        // The art doors and the ordinary Rooms menu share this existing server-fed page.
        private void OpenQuietDrainRoom(RectTransform parent, int index)
        {
            string name = index == 0 ? "WaterProduction" : "WaterWarehouses";
            if (parent.Find(name) is RectTransform opened) { opened.SetAsLastSibling(); return; }
            RectTransform page = null;
            page = StationSection(parent, name, QuietDrainText(index == 0 ? "workshop" : "warehouse"),
                () => CloseQuietDrainPage(page));
            var area = new GameObject("WaterStatusArea", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(page, false);
            DLWMarketUi.SetAnchors(area, new Vector2(.08f,.22f), new Vector2(.92f,.83f));
            var label = DLWObjectWindowUi.ScrollText(area, "WaterStatus", 34f);
            page.gameObject.AddComponent<DLWGuildWaterPresentation>().Configure(label, index);
            var retry = DLWObjectWindowUi.Button(page,"Retry", QuietDrainText("retry"),
                DLWThievesWaterRuntime.RequestRefresh, new Vector2(.34f,.075f), new Vector2(.66f,.17f));
            DLWPhoneHudStyle.StationButton(retry);
            page.gameObject.AddComponent<DLWQuietDrainLiveUi>().Configure(() =>
            {
                retry.gameObject.SetActive(DLWThievesWaterRuntime.Current == null);
            });
        }
    }

    // Scoped view refresh: lifetime follows its station page, never owns docking or production.
    internal sealed class DLWQuietDrainLiveUi : MonoBehaviour
    {
        private Action refresh;
        private float nextRefresh;
        internal void Configure(Action action) { refresh = action; refresh?.Invoke(); }
        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .2f;
            refresh?.Invoke();
        }
        private void OnDestroy() => refresh = null;
    }
}
