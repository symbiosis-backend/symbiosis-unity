using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWElementProcessingComplexCatalog
    {
        internal sealed class Definition
        {
            internal string SceneName, ObjectId, Title, ResourcePath, ManagerName, ManagerRole;
            internal string Portrait, Background, Lore, Elements, Process, Greeting;
            internal Vector2 Position, Size;
            internal Color Accent;
            internal string[] RecipeIds;
        }

        internal static readonly Vector2 ExpandedWorldHalfSize = new Vector2(12000f, 6800f);
        internal static readonly Definition[] All =
        {
            D("DLW_CraftsmenDistrict", "AetherionGasChemicalComplex", "ГАЗОХИМИЧЕСКИЙ КОМПЛЕКС «ЭФИРИОН»",
                "dlw_gas_chemical_complex_v06", -7000, 3000, 1900, 1300, .24f,.86f,1f,
                "Лира Восс", "магистр криогазовых контуров", "female_17", "horizon",
                "«Эфирион» вырос вокруг первых криоколец, спасших столицу во время Великого разрыва поставок. Здесь летучее сырьё разделяют, очищают и связывают в безопасные промышленные формы.",
                "H · He · N · O · F · Ne · Cl · Ar · Br · Kr · I · Xe",
                "Водяной лёд → техническая вода; газовые клатраты → топливный газ; аммиачный криолёд → хладагент.",
                "Держись внутреннего коридора. Здесь даже тишина может быть под давлением.",
                "dlw.central_processor.water", "dlw.central_processor.gas", "dlw.central_processor.ammonia"),
            D("DLW_CraftsmenDistrict", "SolarisBaseMetallurgyComplex", "МЕТАЛЛУРГИЧЕСКИЙ КОМПЛЕКС «СОЛАРИС-ПРАЙМ»",
                "dlw_base_metallurgy_complex_v19", 7000, 3000, 1900, 1300, 1f,.55f,.2f,
                "Тарен Коваль", "старший мастер имперских плавок", "male_16", "industrial",
                "Первая промышленная печать Империи была отлита здесь. «Соларис-Прайм» превращает массовое рудное сырьё в камень, металлы и устойчивые концентраты для строек столицы.",
                "C · Na · Mg · Al · K · Ca · Ti · Cr · Mn · Fe · Co · Ni · Cu · Zn · Ag · Sn · Hg · Pb · Bi",
                "Каменная масса → строительный камень; металлическая руда → концентрат; углеродные, сульфидные и фосфатные породы → профильные концентраты.",
                "Хороший металл начинается не с жара, а с честного анализа руды.",
                "dlw.central_processor.stone", "dlw.central_processor.metal", "dlw.central_processor.carbon",
                "dlw.central_processor.sulfide", "dlw.central_processor.phosphate"),
            D("DLW_CityHospital", "VoltaCrownElectrometallurgy", "ЭЛЕКТРОМЕТАЛЛУРГИЧЕСКИЙ УЗЕЛ «КОРОНА ВОЛЬТА»",
                "dlw_electrometallurgy_complex_v35", -6500, -2800, 1900, 1500, .2f,.82f,1f,
                "Сайра Ней", "архитектор плазменных ванн", "female_08", "horizon",
                "«Корона Вольта» отделяет реакционно-активные и рассеянные металлы электрическими, плазменными и солевыми контурами под защитой Техфорджа.",
                "Li · Be · B · V · Ga · Ge · As · Se · Rb · Sr · Cd · In · Cs · Ba · Tl",
                "Электролиз расплавов, плазменное разделение и зонная очистка. Игровые сырьевые карты этих элементов подключаются по мере открытия месторождений.",
                "Электричество не прощает приблизительности. Назови состав — тогда откроем контур."),
            D("DLW_CityHospital", "HeliosHighTemperatureRefinery", "ВЫСОКОТЕМПЕРАТУРНЫЙ АФФИНАЖ «ГЕЛИОС»",
                "dlw_high_temperature_refinery_complex_v25", 6500, -2800, 1900, 1500, 1f,.68f,.25f,
                "Оррен Тал", "хранитель солнечных тиглей", "male_11", "industrial",
                "Тигли «Гелиоса» питаются от Солнечного Венца. В них очищают тугоплавкие и благородные металлы, для которых обычная печь становится частью примеси.",
                "Nb · Mo · Ru · Rh · Pd · Hf · Ta · W · Re · Os · Ir · Pt · Au",
                "Вакуумная плавка, электронно-лучевой переплав и аффинаж благородных металлов. Линии активируются вместе с соответствующим сырьём.",
                "Тигель уже горяч. Вопрос лишь в том, достойна ли партия его времени."),
            D("DLW_EngineeringSector", "MnemosRareEarthWorks", "МИНЕРАЛЬНО-РЕДКОЗЕМЕЛЬНЫЙ КОМПЛЕКС «МНЕМОС»",
                "dlw_mineral_rare_earth_complex_v25", -6500, -2500, 1900, 1500, .3f,1f,.72f,
                "Элин Маэр", "куратор кристаллохимии", "female_12", "horizon",
                "«Мнемос» читает минерал как архив условий, в которых он возник. Многоступенчатая сепарация сохраняет редкие фракции, которые старые линии теряли в шлаке.",
                "Si · P · S · Sc · Y · Zr · Sb · Te · La · Ce · Pr · Nd · Sm · Eu · Gd · Tb · Dy · Ho · Er · Tm · Yb · Lu",
                "Минеральный реголит → минеральный концентрат; далее — кристаллохимическое разделение редкоземельных фракций.",
                "Не называй это пылью. В каждой крупице записана история целого мира.",
                "dlw.central_processor.mineral"),
            D("DLW_Prison", "ArgusIsotopeBastion", "РАДИОХИМИЧЕСКИЙ БАСТИОН «АРГУС-НОКС»",
                "dlw_argus_nox_v04", 6500, -2500, 1900, 1500, .58f,.92f,.72f,
                "Ивар Кейн", "комендант изотопной изоляции", "male_09", "industrial",
                "«Аргус-Нокс» вынесен к внешней броне Тюремного спутника. Его камеры созданы для сырья, опасного даже после остановки производственного цикла.",
                "Po · At · Rn · Fr · Ra · Ac · Th · Pa · U",
                "Дистанционная радиохимия, разделение изотопов, остекловывание и карантин отходов. Доступ требует отдельного допуска.",
                "За этой чертой ошибка живёт дольше человека. Следуй протоколу буквально."),
            D("DLW_Academies", "PrometheusHeavyIonSynthesis", "УСКОРИТЕЛЬНЫЙ КОМПЛЕКС «ПРОМЕТЕЙ»",
                "dlw_academy_heavy_ion_synthesis_complex_v18", 7000, -3000, 2100, 1750, .62f,.52f,1f,
                "профессор Ная Рен", "руководитель синтеза тяжёлых ядер", "female_14", "horizon",
                "«Прометей» объединяет Академии и энергетику Солнечного Венца. Здесь редкие нестабильные ядра получают поштучно, а каждый успешный цикл входит в Имперский архив.",
                "Tc · Pm · Np · Pu",
                "Тяжёлоионный синтез и подтверждение нестабильных образцов. Производственная линия откроется после ввода образцов и энергетического допуска.",
                "Мы не производим массу. Мы покупаем у Вселенной несколько мгновений существования."),
        };

        internal static bool IsExpandedScene(string sceneName)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].SceneName == sceneName) return true;
            return false;
        }

        internal static Definition[] ForScene(string sceneName)
        {
            var result = new List<Definition>();
            for (int i = 0; i < All.Length; i++) if (All[i].SceneName == sceneName) result.Add(All[i]);
            return result.ToArray();
        }

        private static Definition D(string scene, string id, string title, string resource,
            float x, float y, float w, float h, float r, float g, float b,
            string manager, string role, string portrait, string background,
            string lore, string elements, string process, string greeting, params string[] recipes) => new Definition
        {
            SceneName=scene, ObjectId=id, Title=title, ResourcePath="DynastyLegacy/"+resource,
            Position=new Vector2(x,y), Size=new Vector2(w,h), Accent=new Color(r,g,b,1f),
            ManagerName=manager, ManagerRole=role, Portrait=portrait, Background=background,
            Lore=lore, Elements=elements, Process=process, Greeting=greeting, RecipeIds=recipes ?? Array.Empty<string>()
        };
    }

    internal static class DLWElementProcessingComplexRuntime
    {
        internal static void ConfigureWorld(RectTransform worldRoot, string sceneName)
        {
            if (DLWElementProcessingComplexCatalog.IsExpandedScene(sceneName))
                DLWOrbitalSceneLayout.ConfigureWorldHalfSize(worldRoot,
                    DLWElementProcessingComplexCatalog.ExpandedWorldHalfSize);
        }

        internal static void Build(RectTransform worldRoot, RectTransform safeArea, string sceneName)
        {
            if (worldRoot == null || safeArea == null) return;
            var definitions = DLWElementProcessingComplexCatalog.ForScene(sceneName);
            var capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            for (int i = 0; i < definitions.Length; i++)
            {
                var d = definitions[i];
                Sprite sprite = global::DownloadedResources.Load<Sprite>(d.ResourcePath);
                if (sprite == null && d.ObjectId == "ArgusIsotopeBastion")
                    sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_radiochemical_complex_v1");
                if (sprite == null) { Debug.LogError("[DLW Processing] Missing sprite: " + d.ResourcePath); continue; }
                RectTransform station = new GameObject(d.ObjectId, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                    .GetComponent<RectTransform>();
                station.SetParent(worldRoot, false);
                station.anchorMin=station.anchorMax=station.pivot=new Vector2(.5f,.5f);
                station.anchoredPosition=d.Position; station.sizeDelta=d.Size;
                Image image=station.GetComponent<Image>(); image.sprite=sprite; image.preserveAspect=true; image.raycastTarget=false;
                station.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero,d.Size*.31f);
                station.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(3f,.25f,i*1.31f);
                DLWNavigationTarget.Attach(station,d.Title,Mathf.Max(d.Size.x,d.Size.y)*.55f);
                CreateLabel(station,d);
                DLWElementComplexDialogueRuntime.Create(safeArea,station,capsule,d);
            }
        }

        internal static void InstallTerminals(RectTransform worldRoot, RectTransform safeArea, string sceneName)
        {
            if(worldRoot==null||safeArea==null)return;
            var capsule=worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            var zoom=worldRoot.GetComponent<DLWOrbitalZoomController>();
            var transit=worldRoot.GetComponent<DLWOrbitalTransitSystem>();
            if(capsule==null)return;
            var definitions=DLWElementProcessingComplexCatalog.ForScene(sceneName);
            for(int i=0;i<definitions.Length;i++)
            {
                var d=definitions[i];
                if(d.RecipeIds==null||d.RecipeIds.Length==0)continue;
                RectTransform station=worldRoot.Find(d.ObjectId) as RectTransform;
                if(station!=null)DLWCentralProcessorTerminal.Create(safeArea,station,capsule,zoom,transit,d.Title,d.RecipeIds);
            }
        }

        private static void CreateLabel(RectTransform station, DLWElementProcessingComplexCatalog.Definition d)
        {
            TMP_Text label=DLWMarketUi.CreateText(station,"StationLabel",d.Title,17f,FontStyles.Bold,TextAlignmentOptions.Center);
            label.color=d.Accent;
            label.rectTransform.anchorMin=label.rectTransform.anchorMax=new Vector2(.5f,0f);
            label.rectTransform.pivot=new Vector2(.5f,1f); label.rectTransform.anchoredPosition=new Vector2(0,-22f);
            label.rectTransform.sizeDelta=new Vector2(Mathf.Min(1500f,d.Size.x),70f);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWElementComplexDialogueRuntime : MonoBehaviour
    {
        private const float Range=900f;
        private RectTransform safeArea,station;
        private DLWPlayerCapsuleController capsule;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private DLWControlSuspension capsuleSuspension,zoomSuspension,transitSuspension;
        private DLWElementProcessingComplexCatalog.Definition definition;
        private GameObject window;
        private TMP_Text body;
        private bool presented;
        private readonly Button[] topics = new Button[3];
        private int page;

        private float ReachableRange => station==null?Range:
            Mathf.Max(Range,Mathf.Max(station.rect.width,station.rect.height)*.62f);

        internal static void Create(RectTransform safeArea,RectTransform station,DLWPlayerCapsuleController capsule,
            DLWElementProcessingComplexCatalog.Definition definition)
        {
            GameObject host=new GameObject("Dialogue_"+definition.ObjectId);
            host.transform.SetParent(safeArea,false);
            var runtime=host.AddComponent<DLWElementComplexDialogueRuntime>();
            runtime.safeArea=safeArea; runtime.station=station; runtime.capsule=capsule; runtime.definition=definition;
            RectTransform world=station.parent as RectTransform;
            runtime.zoom=world!=null?world.GetComponent<DLWOrbitalZoomController>():null;
            runtime.transit=world!=null?world.GetComponent<DLWOrbitalTransitSystem>():null;
            runtime.Build();
        }

        private bool NearStation()
        {
            if(capsule==null && station!=null && station.parent!=null)
                capsule=station.parent.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            RectTransform player=capsule!=null?capsule.transform as RectTransform:null;
            return player!=null && station!=null &&
                Vector2.Distance(player.anchoredPosition,station.anchoredPosition)<=ReachableRange;
        }

        private void Build()
        {
            DLWObjectActionRuntime.CreateWorldAction(safeArea,()=>station,definition.Title,Open,
                ()=>!presented && NearStation(),definition.Lore,"enter",
                new DLWObjectActionRuntime.InformationCard { Title="О КОМПЛЕКСЕ", IconKey="info", Description=definition.Lore },
                new DLWObjectActionRuntime.InformationCard { Title="ПРОИЗВОДСТВО", IconKey="abilities", Description=definition.Process },
                new DLWObjectActionRuntime.InformationCard { Title="ЭЛЕМЕНТЫ", IconKey="package", Description=definition.Elements });

            RectTransform frame=DLWObjectWindowUi.Frame(safeArea,"ComplexDialogueWindow",definition.Title,Close,Minimize);
            window=frame.gameObject;
            RectTransform content=new GameObject("ContactContent",typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(frame,false);
            DLWMarketUi.SetAnchors(content,new Vector2(.035f,.045f),new Vector2(.965f,.755f));
            RectTransform portraitArea=new GameObject("ManagerPortraitArea",typeof(RectTransform)).GetComponent<RectTransform>();
            portraitArea.SetParent(content,false);
            DLWMarketUi.SetAnchors(portraitArea,new Vector2(.025f,.34f),new Vector2(.295f,.96f));
            RectTransform portrait=new GameObject("ManagerAvatar",typeof(RectTransform)).GetComponent<RectTransform>();
            portrait.SetParent(portraitArea,false);
            AspectRatioFitter aspect=portrait.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent; aspect.aspectRatio=1f;
            RectTransform picture=new GameObject("PictureWindow",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();
            picture.SetParent(portrait,false); DLWMarketUi.SetAnchors(picture,new Vector2(.145f,.145f),new Vector2(.855f,.855f));
            AddPortraitLayer(picture,"Background",ProfileAvatarBuilderCatalog.GetBackgroundSprite(definition.Background));
            AddPortraitLayer(picture,"Portrait",ProfileAvatarBuilderCatalog.GetPortraitSprite(definition.Portrait));
            DLWDialoguePortraitFrame.Decorate(portrait);
            TMP_Text name=DLWObjectWindowUi.Label(content,"Name",definition.ManagerName,30f,new Vector2(.025f,.20f),new Vector2(.30f,.32f));
            name.color=definition.Accent; name.alignment=TextAlignmentOptions.Center;
            TMP_Text role=DLWObjectWindowUi.Label(content,"Role",definition.ManagerRole,24f,new Vector2(.025f,.025f),new Vector2(.30f,.19f));
            role.alignment=TextAlignmentOptions.Center;
            Image panel=DLWMarketUi.CreatePanel(content,"Dialogue",new Color(.02f,.055f,.07f,.98f),definition.Accent);
            DLWMarketUi.SetAnchors(panel.rectTransform,new Vector2(.34f,.025f),new Vector2(.98f,.96f));
            body=DLWObjectWindowUi.ScrollText(panel.rectTransform,"Body");
            string[] labels={"О КОМПЛЕКСЕ","ПРОИЗВОДСТВО","ЭЛЕМЕНТЫ"};
            for(int i=0;i<3;i++){int n=i;topics[i]=DLWObjectWindowUi.Button(frame,"Topic"+i,labels[i],()=>Show(n),new Vector2(.035f+i*.318f,.785f),new Vector2(.335f+i*.318f,.875f));}
            DLWObjectActionRuntime.CreateRestoreAction(safeArea,()=>station,definition.Title,Restore,
                ()=>presented && window!=null && !window.activeSelf && NearStation(),"Развернуть окно комплекса.");
            window.SetActive(false);
        }

        private static void AddPortraitLayer(RectTransform parent,string name,Sprite sprite)
        { Image i=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).GetComponent<Image>();i.transform.SetParent(parent,false);i.sprite=sprite;i.enabled=sprite!=null;i.preserveAspect=true;i.raycastTarget=false;DLWMarketUi.Stretch(i.rectTransform,Vector2.zero,Vector2.zero); }
        private void Open()
        {
            RectTransform player=capsule!=null?capsule.transform as RectTransform:null;
            if(player==null||Vector2.Distance(player.anchoredPosition,station.anchoredPosition)>ReachableRange)return;
            capsule.HoldPosition();
            capsuleSuspension=DLWControlSuspension.Acquire(capsule);
            zoomSuspension=DLWControlSuspension.Acquire(zoom);
            transitSuspension=DLWControlSuspension.Acquire(transit);
            presented=true; page=0; window.transform.SetAsLastSibling(); window.SetActive(true);
            Show(page);
        }
        private void Minimize(){window.SetActive(false);}
        private void Restore(){if(!presented)return;window.transform.SetAsLastSibling();window.SetActive(true);}
        private void Close(){presented=false;window.SetActive(false);ReleaseControls();}
        private void OnDestroy(){ReleaseControls();}
        private void ReleaseControls()
        {
            capsuleSuspension?.Dispose();capsuleSuspension=null;
            zoomSuspension?.Dispose();zoomSuspension=null;
            transitSuspension?.Dispose();transitSuspension=null;
        }
        private void Show(int value)
        {
            page=value;body.text=value==0?definition.Greeting+"\n\n"+definition.Lore:value==1?definition.Process:"ПРОФИЛЬНЫЕ ЭЛЕМЕНТЫ\n\n"+definition.Elements;
            for(int i=0;i<topics.Length;i++)topics[i].image.color=i==page?new Color(1,.9f,.7f):Color.white;
            Canvas.ForceUpdateCanvases();
            ScrollRect scroll=body.GetComponentInParent<ScrollRect>(true);
            if(scroll!=null)scroll.verticalNormalizedPosition=1;
        }
    }
}
