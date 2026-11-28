using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation of existing sector data; does not determine access or character presence.
    internal static class DLWSector34InformationContent
    {
        private const string IconRoot = "DynastyLegacy/UI/Sector34InformationV02/";
        private static string L(string ru,string en,string tr,string de) =>
            (AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Russian) switch
            { GameLanguage.English => en, GameLanguage.Turkish => tr, GameLanguage.German => de, _ => ru };

        internal static string StationTitle(string id,string fallback) => id switch
        {
            "SlumsHive01" => GameLocalization.Text("dlw.slums.ui.warm"),
            "SlumsHive02" => GameLocalization.Text("dlw.slums.ui.dock"),
            "SlumsHive03" => GameLocalization.Text("dlw.slums.ui.tower"),
            "SpyGuildStation" => GameLocalization.Text("dlw.slums.ui.spy_station_title"),
            "ThievesGuildStation" => GameLocalization.Text("dlw.slums.ui.thief_title"),
            _ => fallback
        };

        internal static void DecorateStation(Button button,RectTransform target,string fallback)
        {
            string id=target.name;
            var label=button.GetComponentInChildren<TMP_Text>(true);
            if(label!=null)
            {
                DLWCharacterSelectionMenuSkin.ApplyFont(label);
                label.richText=true;
                string legacy=GameLocalization.Text("dlw.sector.station."+id);
                int split=legacy.IndexOf('·');
                string role=split>=0 ? legacy.Substring(split+1).Trim() : "";
                string resident=id switch
                {
                    "SlumsHive01"=>L("Рада Кель","Rada Kel","Rada Kel","Rada Kel"),
                    "SlumsHive02"=>L("Сем Кель","Sem Kel","Sem Kel","Sem Kel"),
                    "SlumsHive03"=>L("Ася Кель","Asya Kel","Asya Kel","Asya Kel"),
                    _=>""
                };
                label.text=StationTitle(id,fallback)+(role.Length>0 ? "\n<size=80%><color=#C4B9A6>"+role+"</color></size>" : "")+
                    (resident.Length>0 ? "\n<size=74%><color=#D1A776>"+resident+"</color></size>" : "");
            }
            string icon=id switch
            {
                "SpyGuildStation"=>"energy", "ThievesGuildStation"=>"water", "DerelictHabitat_1"=>"tavern",
                "SlumsHive01"=>"housing", "SlumsHive02"=>"mail", "SlumsHive03"=>"workshop", _=>"enter"
            };
            var image=new GameObject("SectorRowIcon",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(button.transform,false);
            image.sprite=global::DownloadedResources.Load<Sprite>(IconRoot+icon) ?? global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsStationActionsV01/"+icon)
                ?? global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsStationActionsV01/enter");
            image.preserveAspect=true;image.raycastTarget=false;
            DLWMarketUi.SetAnchors(image.rectTransform,new Vector2(.02f,.24f),new Vector2(.10f,.76f));
        }

        internal static string ResourceText(int? count)
        {
            string quantity=count.HasValue ? L("Объектов сбора: ","Collection objects: ","Toplama nesneleri: ","Sammelobjekte: ")+count.Value
                : L("Нет данных о количестве","No count available","Sayı bilgisi yok","Keine Anzahl verfügbar");
            return "<size=44><color=#D1A776>"+GameLocalization.Text("dlw.sector.resources")+"</color></size>\n\n"+
                "<size=42>"+GameLocalization.Text("dlw.sector.scrap")+"</size>\n\n<size=40>"+quantity+"</size>\n\n"+
                (count==0 ? L("Сейчас объектов сбора нет.","There are no collection objects right now.","Şu anda toplama nesnesi yok.","Derzeit gibt es keine Sammelobjekte.")+"\n\n" : "")+
                "<color=#C4B9A6>"+GameLocalization.Text("dlw.sector.station_stock_note")+"</color>";
        }

        internal static void AddScrollbar(ScrollRect scroll)
        {
            if(scroll==null || scroll.verticalScrollbar!=null)return;
            var track=new GameObject("SectorInformationScrollbar",typeof(RectTransform),typeof(Image),typeof(Scrollbar)).GetComponent<Scrollbar>();
            track.transform.SetParent(scroll.transform,false);
            var trackImage=track.GetComponent<Image>();trackImage.color=new Color(.25f,.29f,.26f,1f);
            DLWMarketUi.SetAnchors(trackImage.rectTransform,new Vector2(.985f,.02f),new Vector2(.997f,.98f));
            var handle=new GameObject("Handle",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            handle.transform.SetParent(track.transform,false);handle.color=new Color(.82f,.66f,.46f,1f);
            DLWMarketUi.SetAnchors(handle.rectTransform,Vector2.zero,Vector2.one);
            track.handleRect=handle.rectTransform;track.targetGraphic=handle;
            track.direction=Scrollbar.Direction.BottomToTop;track.numberOfSteps=0;
            scroll.verticalScrollbar=track;
            scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            if(scroll.content!=null)
            {
                Vector2 max=scroll.content.anchorMax;max.x=.97f;scroll.content.anchorMax=max;
            }
        }

        internal static void BuildHistory(RectTransform body)
        {
            var plate=new GameObject("SafetyClassSurface",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            plate.transform.SetParent(body,false);plate.color=new Color(.22f,.25f,.20f,1f);plate.raycastTarget=false;
            DLWMarketUi.SetAnchors(plate.rectTransform,new Vector2(.01f,.85f),new Vector2(.99f,1f));
            var safety=DLWObjectWindowUi.Label(body,"SafetyClass",L("Условно безопасный · риски сохраняются","Conditionally safe · risks remain","Koşullu güvenli · riskler devam ediyor","Bedingt sicher · Risiken bleiben"),34f,new Vector2(.02f,.85f),new Vector2(.98f,.99f));
            safety.color=new Color(.93f,.88f,.80f);safety.enableAutoSizing=false;
            DLWCharacterSelectionMenuSkin.ApplyFont(safety);
            safety.textWrappingMode=TextWrappingModes.Normal;safety.raycastTarget=false;
            var area=new GameObject("HistoryScroll",typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(body,false);DLWMarketUi.SetAnchors(area,Vector2.zero,new Vector2(1f,.82f));
            var text=DLWObjectWindowUi.ScrollText(area,"SectorHistory",34f);
            AddScrollbar(area.GetComponent<ScrollRect>());
            DLWCharacterSelectionMenuSkin.ApplyFont(text);
            text.enableAutoSizing=false;text.textWrappingMode=TextWrappingModes.Normal;
            text.color=new Color(.93f,.88f,.80f);text.raycastTarget=false;
            text.text="<color=#D1A776><b>" + L("Из старых доков вырос дом","A home grew from old docks","Eski rıhtımlardan bir yuva doğdu","Aus alten Docks wurde ein Zuhause") + "</b></color>\n\n" + L("Когда-то здесь ремонтировали корабли и разбирали повреждённые корпуса Империи Соларис. Основные заказы ушли на новые станции, но люди остались. Из пригодных отсеков и соединённых модулей постепенно выросли жилые ульи.","This was once a place where ships were repaired and damaged hulls of the Solaris Empire were dismantled. The main orders moved to newer stations, but people stayed. Habitable compartments and linked modules gradually became residential hives.","Bir zamanlar burada Solaris İmparatorluğu’nun gemileri onarılır, hasarlı gövdeleri sökülürdü. Başlıca işler daha yeni istasyonlara taşındı, ama insanlar kaldı. Yaşanabilir bölmeler ve birbirine bağlanan modüller zamanla yaşam kovanlarına dönüştü.","Einst wurden hier Schiffe des Imperiums Solaris repariert und beschädigte Rümpfe zerlegt. Die wichtigsten Aufträge gingen an neuere Stationen, doch die Menschen blieben. Aus bewohnbaren Abteilen und verbundenen Modulen entstanden nach und nach die Wohnwaben.") + "\n\n\n" +
                "<color=#D1A776><b>" + L("Поток списанного имущества","The flow of discarded equipment","Kullanımdan çıkarılan eşya akışı","Der Strom ausgemusterter Güter") + "</b></color>\n\n" + L("Сюда продолжают доставлять старые корпуса, повреждённые механизмы и ненужное оборудование. Грузов больше, чем могут переработать оставшиеся предприятия. Жители сортируют лом, восстанавливают детали и ремонтируют свои станции.","Old hulls, damaged machinery and unwanted equipment still arrive here. More cargo comes in than the remaining facilities can process. Residents sort scrap, restore parts and repair their stations.","Eski gövdeler, hasarlı makineler ve istenmeyen ekipman buraya getirilmeye devam ediyor. Gelen yük, kalan tesislerin işleyebileceğinden fazla. Sakinler hurdayı ayırıyor, parçaları yeniliyor ve istasyonlarını onarıyor.","Alte Rümpfe, beschädigte Maschinen und ausrangierte Ausrüstung werden weiterhin hierhergebracht. Es kommt mehr Fracht an, als die verbliebenen Betriebe verarbeiten können. Die Bewohner sortieren Schrott, setzen Teile instand und reparieren ihre Stationen.") + "\n\n\n" +
                "<color=#D1A776><b>" + L("Жизнь среди работающих станций","Life among working stations","Çalışan istasyonların arasında yaşam","Leben zwischen arbeitenden Stationen") + "</b></color>\n\n" + L("«Тёплый контур» получает энергию из пригодных горючих отходов, а «Тихий сток» перерабатывает привозной лёд и очищает воду. Империя оплачивает нужные ей перевозки и приём грузов; жилые отсеки восстанавливают местные.","Warm Circuit produces energy from suitable combustible waste, while Quiet Drain processes imported ice and purifies water. The Empire pays for the transport and cargo handling it needs; local residents restore the living quarters.","Sıcak Devre, uygun yanıcı atıklardan enerji üretiyor; Sessiz Akış ise dışarıdan getirilen buzu işleyip suyu arıtıyor. İmparatorluk ihtiyaç duyduğu taşımacılık ve yük kabulü için ödeme yapıyor; yaşam bölmelerini yerel halk onarıyor.","Der Wärmekreis gewinnt Energie aus geeigneten brennbaren Abfällen. Der Stille Abfluss verarbeitet angeliefertes Eis und reinigt Wasser. Das Imperium bezahlt die Transporte und die Frachtannahme, die es benötigt; die Wohnabteile setzen die Bewohner selbst instand.");
        }
    }
}
