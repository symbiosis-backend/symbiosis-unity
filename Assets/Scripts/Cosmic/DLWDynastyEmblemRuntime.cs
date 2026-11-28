using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWDynastyEmblemConfig
    {
        public int shape;
        public int pattern;
        public int symbol;
        public int ornament;
        public int palette;
        public float shapeScale;
        public float symbolScale;
        public float ornamentScale;
        public float shapeOffsetX;
        public float shapeOffsetY;
        public float symbolOffsetX;
        public float symbolOffsetY;
        public float ornamentOffsetX;
        public float ornamentOffsetY;
        public bool shapeDisabled;
        public bool symbolDisabled;
        public bool ornamentDisabled;

        internal DLWDynastyEmblemConfig Clone()
        {
            return new DLWDynastyEmblemConfig
            {
                shape = shape,
                pattern = pattern,
                symbol = symbol,
                ornament = ornament,
                palette = palette,
                shapeScale = shapeScale,
                symbolScale = symbolScale,
                ornamentScale = ornamentScale,
                shapeOffsetX = shapeOffsetX,
                shapeOffsetY = shapeOffsetY,
                symbolOffsetX = symbolOffsetX,
                symbolOffsetY = symbolOffsetY,
                ornamentOffsetX = ornamentOffsetX,
                ornamentOffsetY = ornamentOffsetY,
                shapeDisabled = shapeDisabled,
                symbolDisabled = symbolDisabled,
                ornamentDisabled = ornamentDisabled
            };
        }
    }

    internal readonly struct DLWEmblemPalette
    {
        internal readonly Color Primary;
        internal readonly Color Secondary;
        internal readonly Color Accent;
        internal readonly Color Metal;

        internal DLWEmblemPalette(string primary, string secondary, string accent, string metal)
        {
            ColorUtility.TryParseHtmlString(primary, out Primary);
            ColorUtility.TryParseHtmlString(secondary, out Secondary);
            ColorUtility.TryParseHtmlString(accent, out Accent);
            ColorUtility.TryParseHtmlString(metal, out Metal);
        }
    }

    internal static class DLWDynastyEmblemCatalog
    {
        internal const int ShapeCount = 30;
        internal const int PatternCount = 20;
        internal const int SymbolCount = 27;
        internal const int OrnamentCount = 25;
        internal const int PaletteCount = 24;
        internal const int ShapeScaleStepCount = 51;
        internal const int SymbolScaleStepCount = 91;
        internal const int OrnamentScaleStepCount = 71;
        internal const long CombinationCount = (long)ShapeCount * PatternCount * SymbolCount * OrnamentCount *
                                               PaletteCount * ShapeScaleStepCount * SymbolScaleStepCount *
                                               OrnamentScaleStepCount;

        internal static readonly string[] ShapeNames =
        {
            "Европейский щит", "Круглая печать", "Гербовый ромб", "Имперский шестигранник",
            "Старофранцузский щит", "Французский щит", "Норманнский щит", "Испанский щит",
            "Швейцарский щит", "Щит Возрождения", "Барочный картуш", "Выпуклый щит",
            "Крепостной щит", "Овальный картуш", "Лунная мандорла", "Польский картуш",
            "Гессенский щит", "Конеголовый щит", "Династический щит", "Римский щит",
            "Беотийский щит", "Кристальный щит", "Звёздный бастион", "Арканный щит",
            "Крылатая печать", "Живая коррозия", "Звёздная капля", "Имперский бастион",
            "Горный герб", "Железный герб"
        };

        internal static readonly string[] PatternNames =
        {
            "Чистое поле", "Левая половина", "Верхняя половина", "Диагональ",
            "Вертикальные полосы", "Горизонтальные полосы", "Столп", "Имперский крест",
            "Косой крест", "Шахматное поле", "Солнечные лучи", "Внутренняя кайма",
            "Центральный диск", "Верхняя лента", "Нижний клин", "Четверти",
            "Центральный ромб", "Триколор", "Зубчатая волна", "Созвездие"
        };

        internal static readonly string[] SymbolNames =
        {
            "Имперское солнце", "Имперская корона", "Церемониальный меч", "Имперский орёл",
            "Дракон", "Династический звездолёт", "Лев", "Волк", "Ворон", "Олень",
            "Древо рода", "Ключ", "Башня", "Весы", "Скрещённые мечи", "Кристалл",
            "Реактор", "Кольцевая планета", "Спираль ДНК", "Боевой дрон",
            "Крылатая ракета", "Колониальный ковчег", "Варп-портал", "Шлем меха",
            "Пространственный разлом", "Затмение", "Орбитальная станция"
        };

        internal static readonly string[] OrnamentNames =
        {
            "Без украшения", "Имперские крылья", "Крылья ворона", "Механические крылья",
            "Солнечный ореол", "Лавровый венок", "Скрещённые мечи", "Знамёна командования",
            "Королевская мантия", "Олений венец", "Кристальная корона",
            "Реакторное кольцо", "Орбитальные дуги", "Плазменные крылья",
            "Эскорт дронов", "Спутниковое созвездие", "Венок ДНК",
            "Квантовая решётка", "Варп-дуги", "Энергетические копья",
            "Солнечные паруса", "Нанитовые ветви", "Орбитальная оборона",
            "Механические хранители", "Ореол сингулярности"
        };

        // Curated hand-rendered V3 catalogue. Legacy generated symbols were
        // deliberately removed so every selectable emblem has one visual bar.
        private static readonly string[] SymbolPremiumV3Resources =
        {
            "00_imperial_sun_v3", "01_imperial_crown_v3", "02_ceremonial_sword_v3",
            "03_imperial_eagle_v3", "04_dragon_head_v3", "05_dynasty_starship_v3",
            "21_lion_v3", "20_wolf_v3", "19_raven_v3", "24_stag_v3",
            "25_dynasty_tree_v3", "08_dynasty_key_v3", "07_dynasty_tower_v3", "09_scales_v3",
            "13_crossed_swords_v3", "31_crystal_v3", "33_reactor_v3", "03_ringed_planet_v3",
            "36_dna_helix_v3", "37_combat_drone_v3", "38_winged_missile_v3",
            "39_colony_ark_v3", "40_warp_portal_v3", "41_mech_helmet_v3",
            "42_spatial_rift_v3", "43_eclipse_v3", "44_orbital_station_v3"
        };

        private static readonly string[] ShapeResources =
        {
            "00_heater", "01_round", "02_lozenge", "03_hexagon",
            "04_old-french", "05_french", "06_kite", "07_spanish",
            "08_swiss", "09_renaissance", "10_baroque", "11_embowed",
            "12_wedged", "13_oval", "14_vesica", "15_polish",
            "16_hessen", "17_horsehead", "18_dynastic-cusp", "19_roman",
            "20_boeotian", "21_crystal", "22_star-bastion", "23_arcane",
            "24_winged", "25_living", "26_star-drop", "27_imperial-bastion",
            "28_mountain-crest", "29_iron-crest"
        };

        private static readonly string[] OrnamentResources =
        {
            "01_eagle_wings_v3", "02_raven_wings_v3", "03_mechanical_wings_v3",
            "04_solar_halo_v3", "05_laurel_wreath_v3", "06_crossed_swords_v3",
            "07_commander_banners_v3", "08_royal_mantle_v3", "09_antler_crown_v3",
            "10_crystal_crown_v3", "11_reactor_ring_v3", "12_orbital_arcs_v3",
            "13_plasma_wings_v3", "14_drone_escort_v3", "15_satellite_constellation_v3",
            "16_dna_wreath_v3", "17_quantum_lattice_v3", "18_warp_crescents_v3",
            "19_energy_lances_v3", "20_solar_sails_v3", "21_nanite_branches_v3",
            "22_orbital_defense_v3", "23_mech_guardians_v3", "24_singularity_halo_v3"
        };

        internal static readonly string[] PaletteNames =
        {
            "Имперское золото", "Алый престол", "Лазурный дом", "Изумрудный союз",
            "Фиолетовый двор", "Серебряная ночь", "Медный легион", "Белое солнце",
            "Чёрный орден", "Бирюзовая бездна", "Рубиновая кровь", "Янтарный путь",
            "Ледяная корона", "Нефритовая печать", "Пепельный клинок", "Розовое золото",
            "Синяя сталь", "Тёмный космос", "Песчаная империя", "Алая коррозия",
            "Полярное сияние", "Солнечная буря", "Лунная клятва", "Арканный реактор"
        };

        private static readonly DLWEmblemPalette[] Palettes =
        {
            new("#7B1520", "#F0B429", "#FFF0B0", "#FFD76A"), new("#5B0914", "#C62828", "#FFE2C7", "#D7B46A"),
            new("#092B55", "#1687D9", "#D9F4FF", "#B9D7E8"), new("#073D2E", "#19A974", "#E5FFD7", "#D7C27A"),
            new("#29104A", "#7E57C2", "#F1DBFF", "#E0B86A"), new("#101722", "#64748B", "#F8FAFC", "#CBD5E1"),
            new("#3C1F12", "#B5652B", "#FFE1B5", "#D99152"), new("#E7E2D3", "#F3B61F", "#5A180F", "#FFF3BD"),
            new("#05070B", "#252A34", "#E63946", "#8D99AE"), new("#06383E", "#00A6A6", "#D7FFFF", "#A7E8E8"),
            new("#370711", "#9B111E", "#FFD7D7", "#C8A45D"), new("#4A2608", "#D88712", "#FFF0B5", "#E1B760"),
            new("#DDEAF2", "#74B9D8", "#123A5A", "#F5FFFF"), new("#143B2A", "#4D8C57", "#E2F0C2", "#D6C57A"),
            new("#34373D", "#717780", "#FF7043", "#BFC3C9"), new("#5E2338", "#B76E79", "#FFF0ED", "#E8B4A2"),
            new("#0B2447", "#315C8C", "#C7E7FF", "#8FAFC7"), new("#070B18", "#172554", "#7C3AED", "#A5B4FC"),
            new("#5C3B1E", "#C89B5A", "#FFF0CE", "#E5C077"), new("#32120F", "#8E2A18", "#9ACD32", "#C99A5A"),
            new("#133A48", "#22B8CF", "#B7F7D8", "#D6F6FF"), new("#5A1607", "#E4570D", "#FFE15A", "#FFB347"),
            new("#161B33", "#596080", "#F4F1DE", "#D6D7E1"), new("#24103D", "#9C36B5", "#33D6C5", "#F0C96B")
        };

        private static readonly Dictionary<string, Sprite> SpriteCache = new();

        internal static DLWDynastyEmblemConfig Default()
        {
            return new DLWDynastyEmblemConfig
            {
                shape = 0,
                pattern = 0,
                symbol = 0,
                ornament = 1,
                palette = 0,
                shapeScale = 1f,
                symbolScale = 1f,
                ornamentScale = 1f,
                shapeOffsetX = 0f,
                shapeOffsetY = 0f,
                symbolOffsetX = 0f,
                symbolOffsetY = 0f,
                ornamentOffsetX = 0f,
                ornamentOffsetY = 0f,
                shapeDisabled = false,
                symbolDisabled = false,
                ornamentDisabled = false
            };
        }

        internal static DLWDynastyEmblemConfig Normalize(DLWDynastyEmblemConfig value)
        {
            DLWDynastyEmblemConfig result = value != null ? value.Clone() : Default();
            result.shape = Mathf.Clamp(result.shape, 0, ShapeCount - 1);
            result.pattern = Mathf.Clamp(result.pattern, 0, PatternCount - 1);
            result.symbol = Mathf.Clamp(result.symbol, 0, SymbolCount - 1);
            result.ornament = Mathf.Clamp(result.ornament, 0, OrnamentCount - 1);
            result.palette = Mathf.Clamp(result.palette, 0, PaletteCount - 1);
            result.shapeScale = NormalizeScale(result.shapeScale, 0.75f, 1.25f);
            result.symbolScale = NormalizeScale(result.symbolScale, 0.55f, 1.45f);
            result.ornamentScale = NormalizeScale(result.ornamentScale, 0.70f, 1.40f);
            result.shapeOffsetX = NormalizeOffset(result.shapeOffsetX, -0.18f, 0.18f);
            result.shapeOffsetY = NormalizeOffset(result.shapeOffsetY, -0.18f, 0.18f);
            result.symbolOffsetX = NormalizeOffset(result.symbolOffsetX, -0.30f, 0.30f);
            result.symbolOffsetY = NormalizeOffset(result.symbolOffsetY, -0.30f, 0.30f);
            result.ornamentOffsetX = NormalizeOffset(result.ornamentOffsetX, -0.25f, 0.25f);
            result.ornamentOffsetY = NormalizeOffset(result.ornamentOffsetY, -0.25f, 0.25f);
            return result;
        }

        private static float NormalizeScale(float value, float minimum, float maximum)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
                return 1f;
            return Mathf.Round(Mathf.Clamp(value, minimum, maximum) * 100f) / 100f;
        }

        private static float NormalizeOffset(float value, float minimum, float maximum)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return 0f;
            return Mathf.Round(Mathf.Clamp(value, minimum, maximum) * 100f) / 100f;
        }

        internal static DLWDynastyEmblemConfig RandomConfig()
        {
            return new DLWDynastyEmblemConfig
            {
                shape = UnityEngine.Random.Range(0, ShapeCount),
                pattern = UnityEngine.Random.Range(0, PatternCount),
                symbol = UnityEngine.Random.Range(0, SymbolCount),
                ornament = UnityEngine.Random.Range(0, OrnamentCount),
                palette = UnityEngine.Random.Range(0, PaletteCount),
                shapeScale = UnityEngine.Random.Range(0.86f, 1.16f),
                symbolScale = UnityEngine.Random.Range(0.78f, 1.23f),
                ornamentScale = UnityEngine.Random.Range(0.82f, 1.21f),
                shapeOffsetX = UnityEngine.Random.Range(-0.06f, 0.06f),
                shapeOffsetY = UnityEngine.Random.Range(-0.06f, 0.06f),
                symbolOffsetX = UnityEngine.Random.Range(-0.12f, 0.12f),
                symbolOffsetY = UnityEngine.Random.Range(-0.12f, 0.12f),
                ornamentOffsetX = UnityEngine.Random.Range(-0.08f, 0.08f),
                ornamentOffsetY = UnityEngine.Random.Range(-0.08f, 0.08f),
                shapeDisabled = false,
                symbolDisabled = false,
                ornamentDisabled = false
            };
        }

        internal static DLWEmblemPalette GetPalette(int index) => Palettes[Mathf.Clamp(index, 0, Palettes.Length - 1)];

        internal static Sprite GetShapeMask(int index)
        {
            index = Mathf.Clamp(index, 0, ShapeCount - 1);
            return GetSingleSprite("DynastyLegacy/EmblemsPremium/Shapes/" + ShapeResources[index]);
        }

        internal static Sprite GetShapeFrame(int index)
        {
            index = Mathf.Clamp(index, 0, ShapeCount - 1);
            return GetSingleSprite("DynastyLegacy/EmblemsPremium/Frames/" + ShapeResources[index]);
        }

        internal static Sprite GetSymbol(int index)
        {
            index = Mathf.Clamp(index, 0, SymbolCount - 1);
            string premiumV3Resource = SymbolPremiumV3Resources[index];
            return GetSingleSprite(
                "DynastyLegacy/EmblemsPremium/SymbolsExperimentalV3/" + premiumV3Resource);
        }

        internal static Sprite GetOrnament(int index)
        {
            if (index <= 0) return null;
            index = Mathf.Clamp(index - 1, 0, OrnamentCount - 2);
            return GetSingleSprite(
                "DynastyLegacy/EmblemsPremium/OrnamentsPremiumV3/" + OrnamentResources[index]);
        }

        private static Sprite GetSingleSprite(string resourcePath)
        {
            if (SpriteCache.TryGetValue(resourcePath, out Sprite cached) && cached != null)
                return cached;
            Texture2D texture = global::DownloadedResources.Load<Texture2D>(resourcePath);
            if (texture == null) return null;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = resourcePath;
            SpriteCache[resourcePath] = sprite;
            return sprite;
        }

        private static Sprite GetAtlasSprite(string resourcePath, int columns, int rows, int index)
        {
            string key = resourcePath + ":" + index;
            if (SpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;
            Texture2D texture = global::DownloadedResources.Load<Texture2D>(resourcePath);
            if (texture == null) return null;
            float width = texture.width / (float)columns;
            float height = texture.height / (float)rows;
            int column = index % columns;
            int rowFromTop = index / columns;
            Rect rect = new Rect(column * width, texture.height - (rowFromTop + 1) * height, width, height);
            Sprite sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect);
            sprite.name = key;
            SpriteCache[key] = sprite;
            return sprite;
        }
    }

    internal sealed class DLWDynastyEmblemView : MonoBehaviour
    {
        private Image ornament;
        private Image frameShadow;
        private Image frame;
        private Image shield;
        private RawImage fieldTexture;
        private DLWHeraldicPatternGraphic pattern;
        private Image symbol;
        private Mask shieldMask;

        internal static DLWDynastyEmblemView Create(RectTransform parent, string name)
        {
            RectTransform root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            DLWDynastyEmblemView view = root.gameObject.AddComponent<DLWDynastyEmblemView>();
            view.Build(root);
            return view;
        }

        private void Build(RectTransform root)
        {
            ornament = new GameObject("Ornament", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            ornament.transform.SetParent(root, false);
            Anchor(ornament.rectTransform, new Vector2(-0.035f, -0.035f), new Vector2(1.035f, 1.035f));
            ornament.preserveAspect = true;
            ornament.raycastTarget = false;

            frameShadow = new GameObject("ShieldShadow", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            frameShadow.transform.SetParent(root, false);
            Anchor(frameShadow.rectTransform, new Vector2(0.105f, 0.055f), new Vector2(0.905f, 0.855f));
            frameShadow.preserveAspect = true;
            frameShadow.raycastTarget = false;

            RectTransform shieldRoot = new GameObject("Shield", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(Mask)).GetComponent<RectTransform>();
            shieldRoot.SetParent(root, false);
            Anchor(shieldRoot, new Vector2(0.10f, 0.04f), new Vector2(0.90f, 0.84f));
            shield = shieldRoot.GetComponent<Image>();
            shield.preserveAspect = true;
            shieldMask = shieldRoot.GetComponent<Mask>();
            shieldMask.showMaskGraphic = true;

            fieldTexture = new GameObject("EnamelTexture", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(RawImage)).GetComponent<RawImage>();
            fieldTexture.transform.SetParent(shieldRoot, false);
            Stretch(fieldTexture.rectTransform);
            fieldTexture.texture = global::DownloadedResources.Load<Texture2D>(
                "DynastyLegacy/EmblemsPremium/dlw_heraldry_enamel_texture_v1");
            fieldTexture.uvRect = new Rect(0f, 0f, 1.15f, 1.15f);
            fieldTexture.raycastTarget = false;

            pattern = new GameObject("Pattern", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(DLWHeraldicPatternGraphic)).GetComponent<DLWHeraldicPatternGraphic>();
            pattern.transform.SetParent(shieldRoot, false);
            Stretch(pattern.rectTransform);
            pattern.raycastTarget = false;

            symbol = new GameObject("Symbol", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            symbol.transform.SetParent(shieldRoot, false);
            Anchor(symbol.rectTransform, new Vector2(0.105f, 0.10f), new Vector2(0.895f, 0.89f));
            symbol.preserveAspect = true;
            symbol.raycastTarget = false;

            frame = new GameObject("ShieldFrame", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            frame.transform.SetParent(root, false);
            Anchor(frame.rectTransform, new Vector2(0.10f, 0.04f), new Vector2(0.90f, 0.84f));
            frame.preserveAspect = true;
            frame.raycastTarget = false;
        }

        internal void Apply(DLWDynastyEmblemConfig source)
        {
            DLWDynastyEmblemConfig config = DLWDynastyEmblemCatalog.Normalize(source);
            DLWEmblemPalette colors = DLWDynastyEmblemCatalog.GetPalette(config.palette);
            bool shapeVisible = !config.shapeDisabled;
            Sprite shapeMask = DLWDynastyEmblemCatalog.GetShapeMask(config.shape);
            Sprite shapeFrame = DLWDynastyEmblemCatalog.GetShapeFrame(config.shape);
            frameShadow.sprite = shapeMask;
            frameShadow.color = new Color(0.015f, 0.02f, 0.03f, 0.78f);
            frameShadow.rectTransform.localScale = Vector3.one * config.shapeScale;
            frameShadow.enabled = shapeVisible;
            Vector2 shapeOffset = new Vector2(config.shapeOffsetX * ((RectTransform)transform).rect.width,
                config.shapeOffsetY * ((RectTransform)transform).rect.height);
            frameShadow.rectTransform.anchoredPosition = shapeOffset;
            frame.sprite = shapeFrame;
            frame.color = colors.Metal;
            frame.rectTransform.localScale = Vector3.one * config.shapeScale;
            frame.rectTransform.anchoredPosition = shapeOffset;
            frame.enabled = shapeVisible;
            shield.sprite = shapeMask;
            shield.color = colors.Primary;
            shield.rectTransform.localScale = shapeVisible ? Vector3.one * config.shapeScale : Vector3.one;
            shield.rectTransform.anchoredPosition = shapeVisible ? shapeOffset : Vector2.zero;
            shield.enabled = shapeVisible;
            shieldMask.enabled = shapeVisible;
            fieldTexture.color = fieldTexture.texture != null
                ? new Color(1f, 1f, 1f, 0.145f)
                : Color.clear;
            fieldTexture.enabled = shapeVisible;
            pattern.PatternIndex = config.pattern;
            pattern.Secondary = colors.Secondary;
            pattern.Accent = colors.Accent;
            pattern.enabled = shapeVisible;
            symbol.sprite = DLWDynastyEmblemCatalog.GetSymbol(config.symbol);
            symbol.color = colors.Accent;
            symbol.rectTransform.localScale = Vector3.one * config.symbolScale;
            symbol.rectTransform.anchoredPosition = new Vector2(
                config.symbolOffsetX * shield.rectTransform.rect.width,
                config.symbolOffsetY * shield.rectTransform.rect.height);
            symbol.enabled = !config.symbolDisabled;
            ornament.sprite = DLWDynastyEmblemCatalog.GetOrnament(config.ornament);
            ornament.color = colors.Metal;
            ornament.rectTransform.localScale = Vector3.one * config.ornamentScale;
            ornament.rectTransform.anchoredPosition = new Vector2(
                config.ornamentOffsetX * ((RectTransform)transform).rect.width,
                config.ornamentOffsetY * ((RectTransform)transform).rect.height);
            ornament.enabled = !config.ornamentDisabled && config.ornament > 0;
        }

        internal void ConfigureCatalogPreview(int category)
        {
            bool isShape = category == 0;
            bool isPattern = category == 1;
            bool isSymbol = category == 2;
            bool isOrnament = category == 3;
            ornament.gameObject.SetActive(isOrnament || category == 4);
            frame.gameObject.SetActive(true);
            shield.gameObject.SetActive(true);
            frameShadow.gameObject.SetActive(true);
            pattern.gameObject.SetActive(isPattern || isSymbol || category == 4);
            symbol.gameObject.SetActive(isSymbol || category == 4);
            ornament.enabled = true;
            frame.enabled = true;
            shield.enabled = true;
            shieldMask.enabled = true;
            frameShadow.enabled = true;
            fieldTexture.enabled = true;
            pattern.enabled = true;
            symbol.enabled = true;
            if (isShape)
            {
                Anchor(shield.rectTransform, new Vector2(0.015f, 0.015f), new Vector2(0.985f, 0.985f));
                Anchor(frame.rectTransform, new Vector2(0.015f, 0.015f), new Vector2(0.985f, 0.985f));
                Anchor(frameShadow.rectTransform, new Vector2(0.028f, 0.035f), new Vector2(0.998f, 1.005f));
                pattern.gameObject.SetActive(false);
                symbol.gameObject.SetActive(false);
            }
        }

        internal static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        internal static void Stretch(RectTransform rect, Vector2? min = null, Vector2? max = null)
        {
            Anchor(rect, Vector2.zero, Vector2.one);
            rect.offsetMin = min ?? Vector2.zero;
            rect.offsetMax = max ?? Vector2.zero;
        }
    }

    internal sealed class DLWHeraldicShieldGraphic : MaskableGraphic
    {
        [SerializeField] private int shapeIndex;
        internal int ShapeIndex
        {
            get => shapeIndex;
            set { shapeIndex = Mathf.Clamp(value, 0, DLWDynastyEmblemCatalog.ShapeCount - 1); SetVerticesDirty(); }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            List<Vector2> points = BuildShape(shapeIndex);
            Rect r = GetPixelAdjustedRect();
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = r.center;
            vh.AddVert(vertex);
            for (int i = 0; i < points.Count; i++)
            {
                vertex.position = new Vector2(r.center.x + points[i].x * r.width,
                    r.center.y + points[i].y * r.height);
                vh.AddVert(vertex);
            }
            for (int i = 0; i < points.Count; i++)
                vh.AddTriangle(0, i + 1, (i + 1) % points.Count + 1);
        }

        private static List<Vector2> BuildShape(int index)
        {
            switch (index)
            {
                case 1: return Radial(42, i => 0.47f);
                case 2: return Points((0,.5f),(.46f,0),(0,-.5f),(-.46f,0));
                case 3: return Points((-.28f,.5f),(.28f,.5f),(.5f,.16f),(.5f,-.22f),(0,-.5f),(-.5f,-.22f),(-.5f,.16f));
                case 4: return Points((-.43f,.46f),(-.12f,.5f),(0,.42f),(.12f,.5f),(.43f,.46f),(.38f,-.1f),(.18f,-.4f),(0,-.5f),(-.18f,-.4f),(-.38f,-.1f));
                case 5: return Points((-.5f,.43f),(-.22f,.48f),(0,.39f),(.22f,.48f),(.5f,.43f),(.43f,-.2f),(0,-.5f),(-.43f,-.2f));
                case 6: return Points((-.36f,.5f),(.36f,.5f),(.42f,.08f),(.18f,-.31f),(0,-.5f),(-.18f,-.31f),(-.42f,.08f));
                case 7: return Radial(32, i => i % 2 == 0 ? .49f : .41f);
                case 8: return Radial(40, i => i % 4 == 0 ? .5f : .4f);
                case 9: return Points((0,.5f),(.42f,.2f),(.28f,-.34f),(0,-.5f),(-.28f,-.34f),(-.42f,.2f));
                case 10: return Radial(24, i => i % 2 == 0 ? .48f : .43f);
                case 11: return Points((-.48f,.38f),(-.32f,.5f),(.32f,.5f),(.48f,.38f),(.4f,-.28f),(0,-.5f),(-.4f,-.28f));
                case 12: return Points((-.48f,.5f),(-.31f,.5f),(-.31f,.4f),(-.12f,.4f),(-.12f,.5f),(.12f,.5f),(.12f,.4f),(.31f,.4f),(.31f,.5f),(.48f,.5f),(.45f,-.3f),(0,-.5f),(-.45f,-.3f));
                case 13: return Points((0,.5f),(.38f,.4f),(.49f,.08f),(.36f,-.32f),(0,-.5f),(-.36f,-.32f),(-.49f,.08f),(-.38f,.4f));
                case 14: return Radial(30, i => .43f + Mathf.Sin(i * 2.71f) * .045f);
                case 15: return Radial(36, i => i % 3 == 0 ? .49f : .43f);
                default: return Points((-.44f,.46f),(0,.5f),(.44f,.46f),(.4f,.05f),(.3f,-.28f),(0,-.5f),(-.3f,-.28f),(-.4f,.05f));
            }
        }

        private static List<Vector2> Radial(int count, Func<int, float> radius)
        {
            List<Vector2> points = new(count);
            for (int i = 0; i < count; i++)
            {
                float angle = Mathf.PI * 0.5f - i * Mathf.PI * 2f / count;
                float value = radius(i);
                points.Add(new Vector2(Mathf.Cos(angle) * value, Mathf.Sin(angle) * value));
            }
            return points;
        }

        private static List<Vector2> Points(params (float x, float y)[] values)
        {
            List<Vector2> points = new(values.Length);
            foreach ((float x, float y) in values) points.Add(new Vector2(x, y));
            return points;
        }
    }

    internal sealed class DLWHeraldicPatternGraphic : MaskableGraphic
    {
        [SerializeField] private int patternIndex;
        internal Color Secondary { get; set; } = Color.white;
        internal Color Accent { get; set; } = Color.white;
        internal int PatternIndex
        {
            get => patternIndex;
            set { patternIndex = Mathf.Clamp(value, 0, DLWDynastyEmblemCatalog.PatternCount - 1); SetVerticesDirty(); }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            switch (patternIndex)
            {
                case 1: AddQuad(vh, new Rect(r.xMin, r.yMin, r.width * .5f, r.height), Secondary); break;
                case 2: AddQuad(vh, new Rect(r.xMin, r.center.y, r.width, r.height * .5f), Secondary); break;
                case 3: AddTriangle(vh, new(r.xMin,r.yMax), new(r.xMax,r.yMax), new(r.xMin,r.yMin), Secondary); break;
                case 4: Stripes(vh, r, true, 6); break;
                case 5: Stripes(vh, r, false, 6); break;
                case 6: AddQuad(vh, new Rect(r.center.x-r.width*.13f,r.yMin,r.width*.26f,r.height), Secondary); break;
                case 7:
                    AddQuad(vh, new Rect(r.center.x-r.width*.11f,r.yMin,r.width*.22f,r.height), Secondary);
                    AddQuad(vh, new Rect(r.xMin,r.center.y-r.height*.11f,r.width,r.height*.22f), Secondary); break;
                case 8:
                    AddRotatedQuad(vh, r.center, new Vector2(r.width * 1.35f, r.height * .16f), 45f, Secondary);
                    AddRotatedQuad(vh, r.center, new Vector2(r.width * 1.35f, r.height * .16f), -45f, Secondary); break;
                case 9:
                    for(int y=0;y<8;y++) for(int x=0;x<6;x++) if((x+y)%2==0)
                        AddQuad(vh,new Rect(r.xMin+x*r.width/6f,r.yMin+y*r.height/8f,r.width/6f,r.height/8f),Secondary); break;
                case 10:
                    for(int i=0;i<16;i+=2){ float a0=i*Mathf.PI*2f/16f; float a1=(i+1)*Mathf.PI*2f/16f;
                        AddTriangle(vh,r.center,r.center+new Vector2(Mathf.Cos(a0)*r.width,Mathf.Sin(a0)*r.height),
                            r.center+new Vector2(Mathf.Cos(a1)*r.width,Mathf.Sin(a1)*r.height),Secondary); } break;
                case 11:
                    AddQuad(vh,new Rect(r.xMin,r.yMin,r.width,r.height*.09f),Secondary); AddQuad(vh,new Rect(r.xMin,r.yMax-r.height*.09f,r.width,r.height*.09f),Secondary);
                    AddQuad(vh,new Rect(r.xMin,r.yMin,r.width*.09f,r.height),Secondary); AddQuad(vh,new Rect(r.xMax-r.width*.09f,r.yMin,r.width*.09f,r.height),Secondary); break;
                case 12: AddCircle(vh,r.center,Mathf.Min(r.width,r.height)*.28f,32,Secondary); break;
                case 13: AddQuad(vh,new Rect(r.xMin,r.yMax-r.height*.28f,r.width,r.height*.18f),Secondary); break;
                case 14: AddTriangle(vh,new(r.xMin,r.yMin),new(r.xMax,r.yMin),new(r.center.x,r.yMax),Secondary); break;
                case 15:
                    AddQuad(vh,new Rect(r.xMin,r.center.y,r.width*.5f,r.height*.5f),Secondary);
                    AddQuad(vh,new Rect(r.center.x,r.yMin,r.width*.5f,r.height*.5f),Secondary); break;
                case 16:
                    AddTriangle(vh,new(r.center.x,r.yMax),new(r.xMax,r.center.y),r.center,Secondary);
                    AddTriangle(vh,new(r.xMax,r.center.y),new(r.center.x,r.yMin),r.center,Secondary);
                    AddTriangle(vh,new(r.center.x,r.yMin),new(r.xMin,r.center.y),r.center,Secondary);
                    AddTriangle(vh,new(r.xMin,r.center.y),new(r.center.x,r.yMax),r.center,Secondary); break;
                case 17:
                    AddQuad(vh,new Rect(r.xMin,r.yMin,r.width/3f,r.height),Secondary);
                    AddQuad(vh,new Rect(r.xMin+r.width*2f/3f,r.yMin,r.width/3f,r.height),Accent); break;
                case 18:
                    for(int row=0;row<3;row++) for(int i=0;i<6;i++)
                    {
                        float y=r.yMin+r.height*(.25f+row*.25f);
                        AddTriangle(vh,new(r.xMin+i*r.width/6f,y),new(r.xMin+(i+.5f)*r.width/6f,y+r.height*.085f),new(r.xMin+(i+1)*r.width/6f,y),row%2==0?Secondary:Accent);
                    }
                    break;
                case 19:
                    for(int i=0;i<9;i++){ float a=i*2.39996f; float radius=Mathf.Sqrt(i/9f)*Mathf.Min(r.width,r.height)*.36f;
                        AddCircle(vh,r.center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,r.width*.025f,10,i%3==0?Accent:Secondary); } break;
            }
        }

        private void Stripes(VertexHelper vh, Rect r, bool vertical, int count)
        {
            for(int i=0;i<count;i+=2) AddQuad(vh, vertical
                ? new Rect(r.xMin+i*r.width/count,r.yMin,r.width/count,r.height)
                : new Rect(r.xMin,r.yMin+i*r.height/count,r.width,r.height/count), Secondary);
        }

        private static void AddQuad(VertexHelper vh, Rect r, Color color)
        {
            int start=vh.currentVertCount; AddVert(vh,new(r.xMin,r.yMin),color); AddVert(vh,new(r.xMin,r.yMax),color);
            AddVert(vh,new(r.xMax,r.yMax),color); AddVert(vh,new(r.xMax,r.yMin),color);
            vh.AddTriangle(start,start+1,start+2); vh.AddTriangle(start,start+2,start+3);
        }

        private static void AddTriangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int start=vh.currentVertCount; AddVert(vh,a,color); AddVert(vh,b,color); AddVert(vh,c,color); vh.AddTriangle(start,start+1,start+2);
        }

        private static void AddRotatedQuad(VertexHelper vh, Vector2 center, Vector2 size, float degrees, Color color)
        {
            Quaternion rotation=Quaternion.Euler(0,0,degrees); Vector2 half=size*.5f;
            Vector2 a=center+(Vector2)(rotation*new Vector3(-half.x,-half.y)); Vector2 b=center+(Vector2)(rotation*new Vector3(-half.x,half.y));
            Vector2 c=center+(Vector2)(rotation*new Vector3(half.x,half.y)); Vector2 d=center+(Vector2)(rotation*new Vector3(half.x,-half.y));
            int start=vh.currentVertCount; AddVert(vh,a,color); AddVert(vh,b,color); AddVert(vh,c,color); AddVert(vh,d,color);
            vh.AddTriangle(start,start+1,start+2); vh.AddTriangle(start,start+2,start+3);
        }

        private static void AddCircle(VertexHelper vh, Vector2 center, float radius, int segments, Color color)
        {
            int start=vh.currentVertCount; AddVert(vh,center,color);
            for(int i=0;i<segments;i++){ float a=i*Mathf.PI*2f/segments; AddVert(vh,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,color); }
            for(int i=0;i<segments;i++) vh.AddTriangle(start,start+i+1,start+(i+1)%segments+1);
        }

        private static void AddVert(VertexHelper vh, Vector2 position, Color color)
        {
            UIVertex vertex=UIVertex.simpleVert; vertex.position=position; vertex.color=color; vh.AddVert(vertex);
        }
    }

    internal abstract class DLWHeraldicVectorGraphic : MaskableGraphic
    {
        protected static Vector2 P(Rect r, float x, float y) =>
            new(r.center.x + x * r.width, r.center.y + y * r.height);

        protected static void Vert(VertexHelper vh, Vector2 point, Color tint)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.position = point;
            vertex.color = tint;
            vh.AddVert(vertex);
        }

        protected static void Polygon(VertexHelper vh, Color tint, params Vector2[] points)
        {
            if (points == null || points.Length < 3) return;
            Vector2 center = Vector2.zero;
            foreach (Vector2 point in points) center += point;
            center /= points.Length;
            int start = vh.currentVertCount;
            Vert(vh, center, tint);
            foreach (Vector2 point in points) Vert(vh, point, tint);
            for (int i = 0; i < points.Length; i++)
                vh.AddTriangle(start, start + i + 1, start + (i + 1) % points.Length + 1);
        }

        protected static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 direction = b - a;
            if (direction.sqrMagnitude < 0.0001f) return;
            Vector2 normal = new Vector2(-direction.y, direction.x).normalized * width * 0.5f;
            int start = vh.currentVertCount;
            Vert(vh, a - normal, tint); Vert(vh, a + normal, tint);
            Vert(vh, b + normal, tint); Vert(vh, b - normal, tint);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

        protected static void Polyline(VertexHelper vh, float width, Color tint, params Vector2[] points)
        {
            for (int i = 0; i + 1 < points.Length; i++) Line(vh, points[i], points[i + 1], width, tint);
        }

        protected static void Circle(VertexHelper vh, Vector2 center, float radius, int segments, Color tint)
        {
            int start = vh.currentVertCount;
            Vert(vh, center, tint);
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vert(vh, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, tint);
            }
            for (int i = 0; i < segments; i++)
                vh.AddTriangle(start, start + i + 1, start + (i + 1) % segments + 1);
        }

        protected static void Ring(VertexHelper vh, Vector2 center, float radius, float width, int segments, Color tint)
        {
            float inner = Mathf.Max(0f, radius - width);
            int start = vh.currentVertCount;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Vert(vh, center + direction * inner, tint);
                Vert(vh, center + direction * radius, tint);
            }
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int a = start + i * 2;
                int b = start + next * 2;
                vh.AddTriangle(a, a + 1, b + 1);
                vh.AddTriangle(a, b + 1, b);
            }
        }

        protected static void Arc(VertexHelper vh, Vector2 center, float radius, float width,
            float startDegrees, float endDegrees, int segments, Color tint)
        {
            Vector2 previous = center + Direction(startDegrees) * radius;
            for (int i = 1; i <= segments; i++)
            {
                float angle = Mathf.Lerp(startDegrees, endDegrees, i / (float)segments);
                Vector2 next = center + Direction(angle) * radius;
                Line(vh, previous, next, width, tint);
                previous = next;
            }
        }

        protected static Vector2 Direction(float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        protected static Vector2 Rotate(Vector2 point, float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            float sin = Mathf.Sin(angle);
            float cos = Mathf.Cos(angle);
            return new Vector2(point.x * cos - point.y * sin, point.x * sin + point.y * cos);
        }

        protected static void Star(VertexHelper vh, Vector2 center, float outer, float inner,
            int points, float rotation, Color tint)
        {
            Vector2[] vertices = new Vector2[points * 2];
            for (int i = 0; i < vertices.Length; i++)
            {
                float angle = rotation + i * 180f / points;
                vertices[i] = center + Direction(angle) * (i % 2 == 0 ? outer : inner);
            }
            Polygon(vh, tint, vertices);
        }

        protected static void Diamond(VertexHelper vh, Vector2 center, float width, float height, Color tint)
        {
            Polygon(vh, tint, center + Vector2.up * height, center + Vector2.right * width,
                center + Vector2.down * height, center + Vector2.left * width);
        }
    }

    internal sealed class DLWHeraldicSymbolGraphic : DLWHeraldicVectorGraphic
    {
        [SerializeField] private int symbolIndex;
        private Color mainColor = Color.white;
        private Color detailColor = Color.white;

        internal int SymbolIndex { get => symbolIndex; set { symbolIndex = Mathf.Clamp(value, 0, 35); SetVerticesDirty(); } }
        internal Color MainColor { get => mainColor; set { mainColor = value; SetVerticesDirty(); } }
        internal Color DetailColor { get => detailColor; set { detailColor = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float s = Mathf.Min(r.width, r.height);
            float line = Mathf.Max(1.5f, s * 0.055f);
            Vector2 c = r.center;
            switch (symbolIndex)
            {
                case 0: DrawSun(vh, c, s, line); break;
                case 1: Arc(vh,c,s*.29f,line*1.65f,55f,305f,28,mainColor); Arc(vh,c+new Vector2(s*.09f,0),s*.22f,line*.75f,65f,295f,22,detailColor); break;
                case 2: Star(vh,c,s*.34f,s*.14f,8,90f,mainColor); Circle(vh,c,s*.07f,18,detailColor); break;
                case 3: Ring(vh,c,s*.22f,line,28,mainColor); DrawOrbit(vh,c,s,line,22f); break;
                case 4: Star(vh,c+new Vector2(s*.13f,s*.11f),s*.18f,s*.075f,6,90f,mainColor); Polyline(vh,line,detailColor,P(r,-.36f,-.3f),P(r,-.12f,-.06f),P(r,.02f,.02f)); Polyline(vh,line*.55f,mainColor,P(r,-.4f,-.12f),P(r,-.1f,.04f)); break;
                case 5: Ring(vh,c,s*.28f,line,32,mainColor); Ring(vh,c,s*.17f,line*.72f,28,detailColor); Circle(vh,c,s*.065f,18,mainColor); break;
                case 6: DrawCrown(vh,r,s,line); break;
                case 7: DrawTower(vh,r,s,line); break;
                case 8: DrawKey(vh,r,s,line); break;
                case 9: DrawScales(vh,r,s,line); break;
                case 10: DrawBook(vh,r,s,line); break;
                case 11: DrawHourglass(vh,r,s,line); break;
                case 12: DrawSword(vh,c,s,0f,line,mainColor); break;
                case 13: DrawSword(vh,c,s,43f,line,mainColor); DrawSword(vh,c,s,-43f,line,detailColor); break;
                case 14: DrawSpear(vh,c,s,-18f,line); break;
                case 15: DrawHammer(vh,r,s,line); break;
                case 16: DrawShield(vh,r,s,line); Star(vh,c+new Vector2(0,s*.02f),s*.16f,s*.07f,5,90f,detailColor); break;
                case 17: DrawHelmet(vh,r,s,line); break;
                case 18: DrawBird(vh,r,s,line,true); break;
                case 19: DrawBird(vh,r,s,line,false); break;
                case 20: DrawWolf(vh,r,s,line); break;
                case 21: DrawLion(vh,r,s,line); break;
                case 22: DrawSerpent(vh,r,s,line); break;
                case 23: DrawDragon(vh,r,s,line); break;
                case 24: DrawDeer(vh,r,s,line); break;
                case 25: DrawTree(vh,r,s,line); break;
                case 26: DrawRose(vh,c,s,line); break;
                case 27: DrawWheat(vh,r,s,line); break;
                case 28: DrawMountain(vh,r,s,line); break;
                case 29: DrawWaves(vh,r,s,line); break;
                case 30: DrawFlame(vh,r,s,line); break;
                case 31: DrawCrystal(vh,r,s,line); break;
                case 32: DrawGear(vh,c,s,line); break;
                case 33: DrawReactor(vh,c,s,line); break;
                case 34: DrawShip(vh,r,s,line); break;
                default: DrawEye(vh,r,s,line); break;
            }
        }

        private void DrawSun(VertexHelper vh, Vector2 c, float s, float line)
        {
            Circle(vh,c,s*.15f,28,detailColor); Ring(vh,c,s*.2f,line*.55f,28,mainColor);
            for(int i=0;i<12;i++){Vector2 d=Direction(i*30f);Line(vh,c+d*s*.23f,c+d*s*.36f,line*.72f,mainColor);}
        }

        private void DrawOrbit(VertexHelper vh, Vector2 c, float s, float line, float rotation)
        {
            for(int i=0;i<30;i++)
            {
                float a0=i*12f; float a1=(i+1)*12f;
                Vector2 p0=Rotate(new Vector2(Mathf.Cos(a0*Mathf.Deg2Rad)*s*.37f,Mathf.Sin(a0*Mathf.Deg2Rad)*s*.105f),rotation);
                Vector2 p1=Rotate(new Vector2(Mathf.Cos(a1*Mathf.Deg2Rad)*s*.37f,Mathf.Sin(a1*Mathf.Deg2Rad)*s*.105f),rotation);
                Line(vh,c+p0,c+p1,line*.45f,detailColor);
            }
            Circle(vh,c+Rotate(new Vector2(s*.36f,0),rotation),line*.85f,14,mainColor);
        }

        private void DrawCrown(VertexHelper vh,Rect r,float s,float line)
        {
            Polygon(vh,mainColor,P(r,-.34f,-.2f),P(r,-.3f,.24f),P(r,-.1f,.04f),P(r,0,.32f),P(r,.1f,.04f),P(r,.3f,.24f),P(r,.34f,-.2f));
            Line(vh,P(r,-.34f,-.22f),P(r,.34f,-.22f),line,detailColor); Circle(vh,P(r,0,.32f),line*.7f,12,detailColor);
        }

        private void DrawTower(VertexHelper vh,Rect r,float s,float line)
        {
            Polygon(vh,mainColor,P(r,-.27f,-.35f),P(r,-.27f,.2f),P(r,-.36f,.2f),P(r,-.36f,.36f),P(r,-.18f,.36f),P(r,-.18f,.26f),P(r,-.06f,.26f),P(r,-.06f,.36f),P(r,.08f,.36f),P(r,.08f,.26f),P(r,.2f,.26f),P(r,.2f,.36f),P(r,.36f,.36f),P(r,.36f,.2f),P(r,.27f,.2f),P(r,.27f,-.35f));
            Arc(vh,P(r,0,-.35f),s*.12f,line,-2f,182f,14,detailColor); Line(vh,P(r,-.32f,-.35f),P(r,.32f,-.35f),line,detailColor);
        }

        private void DrawKey(VertexHelper vh,Rect r,float s,float line)
        {
            Ring(vh,P(r,0,.23f),s*.13f,line,24,mainColor); Line(vh,P(r,0,.1f),P(r,0,-.34f),line*1.15f,mainColor);
            Line(vh,P(r,0,-.18f),P(r,.17f,-.18f),line,detailColor); Line(vh,P(r,0,-.31f),P(r,.12f,-.31f),line,detailColor);
        }

        private void DrawScales(VertexHelper vh,Rect r,float s,float line)
        {
            Line(vh,P(r,0,.32f),P(r,0,-.3f),line,mainColor); Line(vh,P(r,-.34f,.15f),P(r,.34f,.15f),line,mainColor);
            for(int side=-1;side<=1;side+=2){float x=.25f*side;Line(vh,P(r,x,.15f),P(r,x-side*.1f,-.08f),line*.55f,detailColor);Line(vh,P(r,x,.15f),P(r,x+side*.1f,-.08f),line*.55f,detailColor);Arc(vh,P(r,x,-.08f),s*.11f,line*.75f,180f,360f,12,mainColor);} Diamond(vh,P(r,0,-.31f),s*.12f,s*.045f,detailColor);
        }

        private void DrawBook(VertexHelper vh,Rect r,float s,float line)
        {
            Polygon(vh,mainColor,P(r,-.36f,.25f),P(r,-.04f,.18f),P(r,-.04f,-.3f),P(r,-.36f,-.2f));Polygon(vh,detailColor,P(r,.36f,.25f),P(r,.04f,.18f),P(r,.04f,-.3f),P(r,.36f,-.2f));Line(vh,P(r,0,.2f),P(r,0,-.31f),line*.65f,mainColor);
        }

        private void DrawHourglass(VertexHelper vh,Rect r,float s,float line)
        {
            Line(vh,P(r,-.27f,.34f),P(r,.27f,.34f),line,mainColor);Line(vh,P(r,-.27f,-.34f),P(r,.27f,-.34f),line,mainColor);Polyline(vh,line,detailColor,P(r,-.2f,.29f),P(r,-.05f,0),P(r,-.2f,-.29f));Polyline(vh,line,detailColor,P(r,.2f,.29f),P(r,.05f,0),P(r,.2f,-.29f));Diamond(vh,P(r,0,-.16f),s*.09f,s*.11f,mainColor);
        }

        private void DrawSword(VertexHelper vh,Vector2 c,float s,float rotation,float line,Color tint)
        {
            Vector2 a=c+Rotate(new Vector2(0,-s*.34f),rotation);Vector2 b=c+Rotate(new Vector2(0,s*.3f),rotation);Line(vh,a,b,line*.72f,tint);Vector2 guard=c+Rotate(new Vector2(0,-s*.18f),rotation);Line(vh,guard+Rotate(new Vector2(-s*.13f,0),rotation),guard+Rotate(new Vector2(s*.13f,0),rotation),line*.7f,detailColor);Polygon(vh,tint,b+Rotate(new Vector2(0,s*.1f),rotation),b+Rotate(new Vector2(-s*.045f,0),rotation),b+Rotate(new Vector2(s*.045f,0),rotation));Circle(vh,a,line*.75f,12,detailColor);
        }

        private void DrawSpear(VertexHelper vh,Vector2 c,float s,float rotation,float line)
        {
            Vector2 a=c+Rotate(new Vector2(0,-s*.38f),rotation),b=c+Rotate(new Vector2(0,s*.22f),rotation);Line(vh,a,b,line*.55f,detailColor);Vector2 tip=b+Rotate(new Vector2(0,s*.17f),rotation);Polygon(vh,mainColor,tip,b+Rotate(new Vector2(-s*.065f,0),rotation),b+Rotate(new Vector2(s*.065f,0),rotation));
        }

        private void DrawHammer(VertexHelper vh,Rect r,float s,float line)
        {
            Line(vh,P(r,-.12f,-.34f),P(r,.09f,.18f),line*1.05f,detailColor);Polygon(vh,mainColor,P(r,-.18f,.28f),P(r,.29f,.1f),P(r,.35f,.27f),P(r,-.11f,.42f));
        }

        private void DrawShield(VertexHelper vh,Rect r,float s,float line)
        {
            Polygon(vh,mainColor,P(r,-.31f,.34f),P(r,0,.4f),P(r,.31f,.34f),P(r,.26f,-.13f),P(r,0,-.4f),P(r,-.26f,-.13f));
        }

        private void DrawHelmet(VertexHelper vh,Rect r,float s,float line)
        {
            Arc(vh,P(r,0,-.02f),s*.3f,line*1.15f,0,180,22,mainColor);Line(vh,P(r,-.3f,-.03f),P(r,.3f,-.03f),line,mainColor);Polygon(vh,detailColor,P(r,-.03f,.28f),P(r,.18f,.06f),P(r,.05f,-.33f),P(r,-.08f,-.33f));Polyline(vh,line*.8f,mainColor,P(r,-.3f,-.05f),P(r,-.22f,-.31f),P(r,-.05f,-.31f));
        }

        private void DrawBird(VertexHelper vh,Rect r,float s,float line,bool eagle)
        {
            Polygon(vh,mainColor,P(r,0,-.1f),P(r,-.12f,.07f),P(r,-.39f,.31f),P(r,-.3f,-.05f),P(r,-.08f,-.24f),P(r,0,-.37f),P(r,.08f,-.24f),P(r,.3f,-.05f),P(r,.39f,.31f),P(r,.12f,.07f));
            Circle(vh,P(r,eagle?.07f:-.06f,.16f),s*.08f,16,detailColor);Polygon(vh,detailColor,P(r,eagle?.13f:-.12f,.17f),P(r,eagle?.28f:-.27f,.12f),P(r,eagle?.13f:-.12f,.08f));
            for(int side=-1;side<=1;side+=2) for(int i=0;i<3;i++) Line(vh,P(r,.1f*side,.02f),P(r,(.25f+i*.055f)*side,.23f-i*.07f),line*.45f,detailColor);
        }

        private void DrawWolf(VertexHelper vh,Rect r,float s,float line)
        {
            Polygon(vh,mainColor,P(r,-.31f,.36f),P(r,-.09f,.23f),P(r,0,.33f),P(r,.09f,.23f),P(r,.31f,.36f),P(r,.23f,-.16f),P(r,0,-.39f),P(r,-.23f,-.16f));Diamond(vh,P(r,-.1f,.02f),s*.035f,s*.025f,detailColor);Diamond(vh,P(r,.1f,.02f),s*.035f,s*.025f,detailColor);Polygon(vh,detailColor,P(r,-.07f,-.17f),P(r,.07f,-.17f),P(r,0,-.25f));
        }

        private void DrawLion(VertexHelper vh,Rect r,float s,float line)
        {
            for(int i=0;i<12;i++){Vector2 d=Direction(i*30f);Diamond(vh,r.center+d*s*.27f,s*.055f,s*.12f,mainColor);}Circle(vh,r.center,s*.235f,24,mainColor);Circle(vh,P(r,-.09f,.04f),line*.52f,12,detailColor);Circle(vh,P(r,.09f,.04f),line*.52f,12,detailColor);Polygon(vh,detailColor,P(r,-.07f,-.08f),P(r,.07f,-.08f),P(r,0,-.17f));Arc(vh,P(r,0,-.1f),s*.13f,line*.45f,210f,330f,10,detailColor);
        }

        private void DrawSerpent(VertexHelper vh,Rect r,float s,float line)
        {
            Arc(vh,P(r,-.02f,.17f),s*.25f,line*1.25f,40f,275f,28,mainColor);Arc(vh,P(r,.02f,-.2f),s*.16f,line*1.05f,190f,515f,22,mainColor);Polygon(vh,detailColor,P(r,.12f,.36f),P(r,.28f,.28f),P(r,.13f,.18f),P(r,.03f,.27f));Circle(vh,P(r,.16f,.29f),line*.25f,8,mainColor);
        }

        private void DrawDragon(VertexHelper vh,Rect r,float s,float line)
        {
            Polygon(vh,mainColor,P(r,-.34f,.25f),P(r,-.1f,.15f),P(r,-.02f,.37f),P(r,.08f,.14f),P(r,.34f,.29f),P(r,.22f,-.05f),P(r,.08f,-.15f),P(r,.28f,-.32f),P(r,-.04f,-.24f),P(r,-.28f,-.36f),P(r,-.19f,-.08f));Circle(vh,P(r,.08f,.19f),line*.28f,8,detailColor);
        }

        private void DrawDeer(VertexHelper vh,Rect r,float s,float line)
        {
            Polygon(vh,mainColor,P(r,-.17f,.08f),P(r,0,-.34f),P(r,.17f,.08f),P(r,.1f,.28f),P(r,-.1f,.28f));for(int side=-1;side<=1;side+=2){Polyline(vh,line*.65f,detailColor,P(r,.1f*side,.2f),P(r,.22f*side,.36f),P(r,.31f*side,.26f));Line(vh,P(r,.22f*side,.36f),P(r,.2f*side,.46f),line*.55f,detailColor);Line(vh,P(r,.27f*side,.31f),P(r,.38f*side,.38f),line*.55f,detailColor);}Circle(vh,P(r,-.055f,.09f),line*.3f,8,detailColor);Circle(vh,P(r,.055f,.09f),line*.3f,8,detailColor);
        }

        private void DrawTree(VertexHelper vh,Rect r,float s,float line)
        {
            Line(vh,P(r,0,-.36f),P(r,0,.2f),line*1.25f,detailColor);for(int i=0;i<7;i++){float a=25f+i*22f;Vector2 d=Direction(a);Circle(vh,P(r,0,.11f)+d*s*.17f,s*.105f,14,mainColor);}Polygon(vh,detailColor,P(r,0,-.12f),P(r,-.2f,-.36f),P(r,-.04f,-.31f),P(r,0,-.42f),P(r,.05f,-.31f),P(r,.2f,-.36f));
        }

        private void DrawRose(VertexHelper vh,Vector2 c,float s,float line)
        {
            for(int i=0;i<8;i++){Vector2 d=Direction(i*45f);Circle(vh,c+d*s*.16f,s*.105f,14,mainColor);}Circle(vh,c,s*.11f,18,detailColor);Ring(vh,c,s*.29f,line*.45f,28,detailColor);
        }

        private void DrawWheat(VertexHelper vh,Rect r,float s,float line)
        {
            Line(vh,P(r,0,-.38f),P(r,0,.37f),line*.65f,detailColor);for(int i=0;i<6;i++){float y=-.18f+i*.1f;Polygon(vh,mainColor,P(r,0,y),P(r,-.2f,y+.11f),P(r,-.08f,y-.04f));Polygon(vh,mainColor,P(r,0,y+.04f),P(r,.2f,y+.15f),P(r,.08f,y));}
        }

        private void DrawMountain(VertexHelper vh,Rect r,float s,float line)
        {
            Polygon(vh,mainColor,P(r,-.42f,-.3f),P(r,-.14f,.26f),P(r,.02f,-.04f),P(r,.18f,.35f),P(r,.43f,-.3f));Polyline(vh,line*.55f,detailColor,P(r,-.25f,.05f),P(r,-.14f,.26f),P(r,-.04f,.07f));Polyline(vh,line*.55f,detailColor,P(r,.09f,.12f),P(r,.18f,.35f),P(r,.28f,.1f));
        }

        private void DrawWaves(VertexHelper vh,Rect r,float s,float line)
        {
            for(int row=0;row<3;row++){float y=-.22f+row*.2f;for(int i=0;i<3;i++)Arc(vh,P(r,-.28f+i*.28f,y),s*.14f,line*.7f,15f,165f,9,(row+i)%2==0?mainColor:detailColor);}
        }

        private void DrawFlame(VertexHelper vh,Rect r,float s,float line)
        {
            Polygon(vh,mainColor,P(r,0,.43f),P(r,.11f,.1f),P(r,.27f,.22f),P(r,.23f,-.16f),P(r,0,-.42f),P(r,-.25f,-.15f),P(r,-.2f,.14f),P(r,-.08f,.02f));Polygon(vh,detailColor,P(r,.02f,.13f),P(r,.13f,-.13f),P(r,0,-.31f),P(r,-.1f,-.12f));
        }

        private void DrawCrystal(VertexHelper vh,Rect r,float s,float line)
        {
            Polygon(vh,mainColor,P(r,0,.42f),P(r,.28f,.1f),P(r,.19f,-.34f),P(r,-.19f,-.34f),P(r,-.28f,.1f));Polyline(vh,line*.55f,detailColor,P(r,0,.42f),P(r,0,-.34f));Polyline(vh,line*.55f,detailColor,P(r,-.28f,.1f),P(r,0,-.03f),P(r,.28f,.1f));
        }

        private void DrawGear(VertexHelper vh,Vector2 c,float s,float line)
        {
            Star(vh,c,s*.34f,s*.265f,12,0f,mainColor);Circle(vh,c,s*.22f,24,detailColor);Ring(vh,c,s*.13f,line*.75f,22,mainColor);
        }

        private void DrawReactor(VertexHelper vh,Vector2 c,float s,float line)
        {
            Ring(vh,c,s*.29f,line,30,mainColor);Ring(vh,c,s*.14f,line*.7f,24,detailColor);for(int i=0;i<3;i++){float a=90f+i*120f;Polygon(vh,mainColor,c+Direction(a)*s*.12f,c+Direction(a+42f)*s*.28f,c+Direction(a-42f)*s*.28f);}Circle(vh,c,s*.055f,14,detailColor);
        }

        private void DrawShip(VertexHelper vh,Rect r,float s,float line)
        {
            Polygon(vh,mainColor,P(r,0,.43f),P(r,.18f,.08f),P(r,.34f,-.07f),P(r,.16f,-.1f),P(r,.12f,-.35f),P(r,0,-.22f),P(r,-.12f,-.35f),P(r,-.16f,-.1f),P(r,-.34f,-.07f),P(r,-.18f,.08f));Circle(vh,P(r,0,.08f),s*.07f,14,detailColor);Line(vh,P(r,-.09f,-.31f),P(r,-.15f,-.44f),line*.7f,detailColor);Line(vh,P(r,.09f,-.31f),P(r,.15f,-.44f),line*.7f,detailColor);
        }

        private void DrawEye(VertexHelper vh,Rect r,float s,float line)
        {
            Arc(vh,r.center,s*.34f,line,20f,160f,16,mainColor);Arc(vh,r.center,s*.34f,line,200f,340f,16,mainColor);Ring(vh,r.center,s*.14f,line*.7f,22,detailColor);Circle(vh,r.center,s*.055f,14,mainColor);
        }
    }

    internal sealed class DLWHeraldicOrnamentGraphic : DLWHeraldicVectorGraphic
    {
        [SerializeField] private int ornamentIndex;
        private Color mainColor = Color.white;
        private Color detailColor = Color.white;
        internal int OrnamentIndex { get => ornamentIndex; set { ornamentIndex = Mathf.Clamp(value, 0, 20); SetVerticesDirty(); } }
        internal Color MainColor { get => mainColor; set { mainColor = value; SetVerticesDirty(); } }
        internal Color DetailColor { get => detailColor; set { detailColor = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (ornamentIndex <= 0) return;
            Rect r=GetPixelAdjustedRect(); float s=Mathf.Min(r.width,r.height); float line=Mathf.Max(1.3f,s*.018f); Vector2 c=r.center;
            switch(ornamentIndex)
            {
                case 1: Wings(vh,r,s,line,false,false); break;
                case 2: Wings(vh,r,s,line,true,false); break;
                case 3: Wings(vh,r,s,line,false,true); break;
                case 4: Rays(vh,c,s,line); break;
                case 5: Wreath(vh,r,s,line,false); break;
                case 6: Wreath(vh,r,s,line,true); break;
                case 7: Weapons(vh,r,s,line,false); break;
                case 8: Weapons(vh,r,s,line,true); break;
                case 9: Chain(vh,c,s,line); break;
                case 10: GearHalo(vh,c,s,line); break;
                case 11: Banners(vh,r,s,line); break;
                case 12: Mantle(vh,r,s,line); break;
                case 13: Antlers(vh,r,s,line); break;
                case 14: Horns(vh,r,s,line); break;
                case 15: CrystalCrown(vh,r,s,line); break;
                case 16: Crown(vh,r,s,line); break;
                case 17: Arcane(vh,c,s,line); break;
                case 18: Reactor(vh,c,s,line); break;
                case 19: Corrosion(vh,r,s,line); break;
                default: Orbits(vh,c,s,line); break;
            }
        }

        private void Wings(VertexHelper vh,Rect r,float s,float line,bool dark,bool mechanical)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Color wing=dark?detailColor:mainColor;
                Polygon(vh,wing,P(r,.17f*side,.23f),P(r,.31f*side,.4f),P(r,.47f*side,.43f),P(r,.39f*side,.22f),P(r,.5f*side,.16f),P(r,.37f*side,.02f),P(r,.47f*side,-.1f),P(r,.28f*side,-.14f),P(r,.19f*side,-.28f));
                for(int i=0;i<4;i++) Line(vh,P(r,.22f*side,.2f-i*.09f),P(r,(.44f-i*.02f)*side,.31f-i*.12f),mechanical?line*1.5f:line,mechanical?detailColor:mainColor);
                if(mechanical){Circle(vh,P(r,.29f*side,.14f),line*1.8f,12,mainColor);Line(vh,P(r,.2f*side,-.04f),P(r,.42f*side,-.04f),line*1.3f,detailColor);}
            }
        }

        private void Rays(VertexHelper vh,Vector2 c,float s,float line)
        { for(int i=0;i<24;i++){Vector2 d=Direction(i*15f);Line(vh,c+d*s*.35f,c+d*s*(i%2==0?.5f:.45f),line*(i%2==0?1.25f:.7f),i%2==0?mainColor:detailColor);} }

        private void Wreath(VertexHelper vh,Rect r,float s,float line,bool wheat)
        {
            for(int side=-1;side<=1;side+=2){Arc(vh,P(r,.03f*side,-.02f),s*.42f,line,side>0?110f:70f,side>0?250f:-110f,22,mainColor);for(int i=0;i<7;i++){float y=-.29f+i*.1f;float x=(.34f-Mathf.Abs(y)*.25f)*side;Vector2 basePoint=P(r,x,y);Vector2 tip=P(r,x+.1f*side,y+.07f);if(wheat)Polygon(vh,detailColor,basePoint,tip,P(r,x+.025f*side,y+.12f));else Circle(vh,tip,s*.035f,10,detailColor);}}
        }

        private void Weapons(VertexHelper vh,Rect r,float s,float line,bool spear)
        {
            for(int side=-1;side<=1;side+=2){Vector2 a=P(r,-.4f*side,-.4f),b=P(r,.31f*side,.36f);Line(vh,a,b,line*1.25f,mainColor);Vector2 d=(b-a).normalized,n=new(-d.y,d.x);if(spear)Polygon(vh,detailColor,b+d*s*.09f,b+n*s*.035f,b-n*s*.035f);else{Polygon(vh,detailColor,b+d*s*.08f,b+n*s*.05f,b-n*s*.05f);Line(vh,a+d*s*.14f+n*s*.07f,a+d*s*.14f-n*s*.07f,line,detailColor);}}
        }

        private void Chain(VertexHelper vh,Vector2 c,float s,float line)
        { for(int i=0;i<18;i++){float a=i*20f;Vector2 p=c+Direction(a)*s*.43f;Ring(vh,p,s*.035f,line*.6f,10,i%2==0?mainColor:detailColor);} }

        private void GearHalo(VertexHelper vh,Vector2 c,float s,float line)
        { Ring(vh,c,s*.43f,line*1.3f,40,mainColor);for(int i=0;i<16;i++){Vector2 d=Direction(i*22.5f);Line(vh,c+d*s*.4f,c+d*s*.48f,line*2f,i%2==0?mainColor:detailColor);} }

        private void Banners(VertexHelper vh,Rect r,float s,float line)
        { for(int side=-1;side<=1;side+=2){Line(vh,P(r,.28f*side,-.4f),P(r,.28f*side,.42f),line,mainColor);Polygon(vh,detailColor,P(r,.28f*side,.39f),P(r,.49f*side,.3f),P(r,.28f*side,.12f));Diamond(vh,P(r,.28f*side,-.42f),s*.035f,s*.055f,mainColor);} }

        private void Mantle(VertexHelper vh,Rect r,float s,float line)
        { Polygon(vh,mainColor,P(r,-.13f,.42f),P(r,-.46f,.25f),P(r,-.39f,-.39f),P(r,-.22f,-.24f),P(r,0,-.48f),P(r,.22f,-.24f),P(r,.39f,-.39f),P(r,.46f,.25f),P(r,.13f,.42f));for(int side=-1;side<=1;side+=2)Polyline(vh,line,detailColor,P(r,.12f*side,.37f),P(r,.34f*side,.18f),P(r,.28f*side,-.3f)); }

        private void Antlers(VertexHelper vh,Rect r,float s,float line)
        { for(int side=-1;side<=1;side+=2){Polyline(vh,line*1.2f,mainColor,P(r,.13f*side,.2f),P(r,.29f*side,.37f),P(r,.39f*side,.44f));Line(vh,P(r,.24f*side,.32f),P(r,.2f*side,.48f),line,detailColor);Line(vh,P(r,.31f*side,.39f),P(r,.38f*side,.5f),line,detailColor);Line(vh,P(r,.2f*side,.26f),P(r,.38f*side,.27f),line,detailColor);} }

        private void Horns(VertexHelper vh,Rect r,float s,float line)
        { for(int side=-1;side<=1;side+=2){Arc(vh,P(r,.19f*side,.23f),s*.23f,line*2.4f,side>0?70f:110f,side>0?190f:-10f,18,mainColor);Arc(vh,P(r,.19f*side,.23f),s*.15f,line*.75f,side>0?70f:110f,side>0?190f:-10f,14,detailColor);} }

        private void CrystalCrown(VertexHelper vh,Rect r,float s,float line)
        { for(int i=-2;i<=2;i++){float x=i*.11f;float h=.15f+(.2f-Mathf.Abs(i)*.04f);Polygon(vh,i%2==0?mainColor:detailColor,P(r,x-.055f,.32f),P(r,x,.32f+h),P(r,x+.055f,.32f),P(r,x,.22f));}Line(vh,P(r,-.3f,.22f),P(r,.3f,.22f),line*1.4f,mainColor); }

        private void Crown(VertexHelper vh,Rect r,float s,float line)
        { Polygon(vh,mainColor,P(r,-.31f,.24f),P(r,-.27f,.46f),P(r,-.1f,.31f),P(r,0,.5f),P(r,.1f,.31f),P(r,.27f,.46f),P(r,.31f,.24f));Line(vh,P(r,-.31f,.23f),P(r,.31f,.23f),line*1.5f,detailColor); }

        private void Arcane(VertexHelper vh,Vector2 c,float s,float line)
        { Ring(vh,c,s*.45f,line,48,mainColor);for(int i=0;i<8;i++){Vector2 p=c+Direction(i*45f+22.5f)*s*.45f;Diamond(vh,p,s*.025f,s*.05f,detailColor);} }

        private void Reactor(VertexHelper vh,Vector2 c,float s,float line)
        { Ring(vh,c,s*.46f,line*1.4f,40,detailColor);for(int i=0;i<6;i++){float a=i*60f;Arc(vh,c,s*.4f,line*1.2f,a+8f,a+43f,6,mainColor);Circle(vh,c+Direction(a)*s*.46f,line*1.4f,10,detailColor);} }

        private void Corrosion(VertexHelper vh,Rect r,float s,float line)
        { for(int side=-1;side<=1;side+=2){Polyline(vh,line*1.4f,mainColor,P(r,.15f*side,-.32f),P(r,.32f*side,-.13f),P(r,.27f*side,.08f),P(r,.45f*side,.27f));for(int i=0;i<3;i++){float y=-.08f+i*.16f;Line(vh,P(r,.29f*side,y),P(r,.46f*side,y+.08f),line,detailColor);Diamond(vh,P(r,.47f*side,y+.09f),s*.025f,s*.045f,detailColor);}} }

        private void Orbits(VertexHelper vh,Vector2 c,float s,float line)
        { for(int ring=0;ring<3;ring++){float rot=-30f+ring*30f;for(int i=0;i<28;i++){float a0=i*360f/28f,a1=(i+1)*360f/28f;Vector2 p0=Rotate(new Vector2(Mathf.Cos(a0*Mathf.Deg2Rad)*s*.47f,Mathf.Sin(a0*Mathf.Deg2Rad)*s*(.13f+ring*.035f)),rot);Vector2 p1=Rotate(new Vector2(Mathf.Cos(a1*Mathf.Deg2Rad)*s*.47f,Mathf.Sin(a1*Mathf.Deg2Rad)*s*(.13f+ring*.035f)),rot);Line(vh,c+p0,c+p1,line*.65f,ring==1?detailColor:mainColor);}} }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWDynastyEmblemEditorRuntime : MonoBehaviour
    {
        private enum Category { Shape, Pattern, Symbol, Ornament, Palette }
        private readonly List<(Button button, int index)> optionButtons = new();
        private readonly List<Button> tabButtons = new();
        private RectTransform content;
        private RectTransform optionsViewport;
        private DLWDynastyEmblemView preview;
        private TMP_Text selectionText;
        private GameObject scalePanel;
        private TMP_Text scaleLabel;
        private TMP_Text offsetXLabel;
        private TMP_Text offsetYLabel;
        private Slider scaleSlider;
        private Slider offsetXSlider;
        private Slider offsetYSlider;
        private Button shapeVisibilityButton;
        private Button symbolVisibilityButton;
        private Button ornamentVisibilityButton;
        private bool suppressScaleCallback;
        private DLWDynastyEmblemConfig draft;
        private Category category;
        private Action<DLWDynastyEmblemConfig> onApply;

        internal static DLWDynastyEmblemEditorRuntime Create(RectTransform parent,
            Action<DLWDynastyEmblemConfig> apply)
        {
            Image rootImage = CreatePanel(parent, "DynastyEmblemEditor", new Color(.006f,.014f,.024f,.998f),
                new Color(1f,.69f,.18f,1f));
            DLWDynastyEmblemView.Stretch(rootImage.rectTransform, new Vector2(18f,14f), new Vector2(-18f,-14f));
            DLWDynastyEmblemEditorRuntime editor = rootImage.gameObject.AddComponent<DLWDynastyEmblemEditorRuntime>();
            editor.onApply = apply;
            editor.Build(rootImage.rectTransform);
            rootImage.gameObject.SetActive(false);
            return editor;
        }

        internal void Open(DLWDynastyEmblemConfig source)
        {
            draft = DLWDynastyEmblemCatalog.Normalize(source);
            category = Category.Shape;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            preview.Apply(draft);
            RebuildOptions();
            RefreshSelection();
            RefreshScaleControl();
            RefreshVisibilityButtons();
        }

        internal void SetInteractable(bool value)
        {
            foreach (Button button in GetComponentsInChildren<Button>(true)) button.interactable = value;
            if (scaleSlider != null) scaleSlider.interactable = value;
            if (offsetXSlider != null) offsetXSlider.interactable = value;
            if (offsetYSlider != null) offsetYSlider.interactable = value;
        }

        private void Build(RectTransform root)
        {
            TMP_Text title = CreateText(root,"Title","КОНСТРУКТОР ГЕРБА ДИНАСТИИ",30f,FontStyles.Bold,TextAlignmentOptions.Left,new Color(.95f,.96f,.92f,1f));
            DLWDynastyEmblemView.Anchor(title.rectTransform,new Vector2(.035f,.9f),new Vector2(.7f,.97f));
            TMP_Text subtitle = CreateText(root,"Subtitle","ТРИЛЛИОНЫ СОЧЕТАНИЙ · ГЕРБ БУДЕТ ЗАПИСАН В ИМПЕРСКИЙ РЕЕСТР",14f,FontStyles.Bold,TextAlignmentOptions.Left,new Color(1f,.69f,.18f,1f));
            DLWDynastyEmblemView.Anchor(subtitle.rectTransform,new Vector2(.035f,.85f),new Vector2(.8f,.91f));
            Button cancelTop=CreateButton(root,"Close","ОТМЕНА  ×",Close,new Color(1f,.34f,.27f,1f));
            DLWDynastyEmblemView.Anchor(cancelTop.image.rectTransform,new Vector2(.82f,.91f),new Vector2(.965f,.97f));

            Image previewPanel=CreatePanel(root,"PreviewPanel",new Color(.025f,.055f,.075f,.98f),new Color(1f,.69f,.18f,1f));
            DLWDynastyEmblemView.Anchor(previewPanel.rectTransform,new Vector2(.035f,.18f),new Vector2(.385f,.82f));
            TMP_Text previewTitle=CreateText(previewPanel.rectTransform,"Title","ПРЕДПРОСМОТР",17f,FontStyles.Bold,TextAlignmentOptions.Center,new Color(.24f,.84f,1f,1f));
            DLWDynastyEmblemView.Anchor(previewTitle.rectTransform,new Vector2(.06f,.91f),new Vector2(.94f,.98f));
            preview=DLWDynastyEmblemView.Create(previewPanel.rectTransform,"LargeEmblem");
            DLWDynastyEmblemView.Anchor((RectTransform)preview.transform,new Vector2(.08f,.2f),new Vector2(.92f,.81f));
            shapeVisibilityButton=CreateButton(previewPanel.rectTransform,"ShapeVisibility","ФОРМА: ВКЛ",ToggleShapeVisibility,new Color(.3f,.88f,.55f,1f));
            shapeVisibilityButton.GetComponentInChildren<TMP_Text>().fontSize=11f;
            DLWDynastyEmblemView.Anchor(shapeVisibilityButton.image.rectTransform,new Vector2(.04f,.82f),new Vector2(.335f,.895f));
            symbolVisibilityButton=CreateButton(previewPanel.rectTransform,"SymbolVisibility","СИМВОЛ: ВКЛ",ToggleSymbolVisibility,new Color(.3f,.88f,.55f,1f));
            symbolVisibilityButton.GetComponentInChildren<TMP_Text>().fontSize=11f;
            DLWDynastyEmblemView.Anchor(symbolVisibilityButton.image.rectTransform,new Vector2(.352f,.82f),new Vector2(.648f,.895f));
            ornamentVisibilityButton=CreateButton(previewPanel.rectTransform,"OrnamentVisibility","ДЕКОР: ВКЛ",ToggleOrnamentVisibility,new Color(.3f,.88f,.55f,1f));
            ornamentVisibilityButton.GetComponentInChildren<TMP_Text>().fontSize=11f;
            DLWDynastyEmblemView.Anchor(ornamentVisibilityButton.image.rectTransform,new Vector2(.665f,.82f),new Vector2(.96f,.895f));
            selectionText=CreateText(previewPanel.rectTransform,"Selection","",14f,FontStyles.Bold,TextAlignmentOptions.Center,new Color(.94f,.95f,.91f,1f));
            DLWDynastyEmblemView.Anchor(selectionText.rectTransform,new Vector2(.05f,.03f),new Vector2(.95f,.2f));

            string[] tabs={"ФОРМА","ПОЛЕ","СИМВОЛ","УКРАШЕНИЕ","ПАЛИТРА"};
            for(int i=0;i<tabs.Length;i++)
            {
                int captured=i; Button tab=CreateButton(root,"Tab"+i,tabs[i],()=>SelectCategory((Category)captured),new Color(.22f,.82f,.96f,1f));
                DLWDynastyEmblemView.Anchor(tab.image.rectTransform,new Vector2(.415f+i*.11f,.755f),new Vector2(.52f+i*.11f,.82f));
                tabButtons.Add(tab);
            }

            Image viewportImage=CreatePanel(root,"OptionsViewport",new Color(.012f,.035f,.05f,.98f),new Color(.22f,.82f,.96f,1f));
            DLWDynastyEmblemView.Anchor(viewportImage.rectTransform,new Vector2(.415f,.18f),new Vector2(.965f,.74f));
            optionsViewport=viewportImage.rectTransform;
            Mask mask=viewportImage.gameObject.AddComponent<Mask>(); mask.showMaskGraphic=true;
            ScrollRect scroll=viewportImage.gameObject.AddComponent<ScrollRect>(); scroll.horizontal=false; scroll.vertical=true;
            content=new GameObject("Content",typeof(RectTransform),typeof(GridLayoutGroup)).GetComponent<RectTransform>();
            content.SetParent(viewportImage.rectTransform,false); content.anchorMin=new Vector2(0,1); content.anchorMax=new Vector2(1,1); content.pivot=new Vector2(.5f,1);
            content.anchoredPosition=Vector2.zero;
            GridLayoutGroup grid=content.GetComponent<GridLayoutGroup>(); grid.padding=new RectOffset(12,12,12,12); grid.cellSize=new Vector2(145,105); grid.spacing=new Vector2(9,9); grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount=5;
            scroll.viewport=viewportImage.rectTransform; scroll.content=content; scroll.scrollSensitivity=34f;

            Button random=CreateButton(root,"Random","СЛУЧАЙНЫЙ ГЕРБ",Randomize,new Color(.22f,.82f,.96f,1f));
            DLWDynastyEmblemView.Anchor(random.image.rectTransform,new Vector2(.035f,.07f),new Vector2(.25f,.145f));
            Button reset=CreateButton(root,"Reset","СБРОСИТЬ",ResetDraft,new Color(.22f,.82f,.96f,1f));
            DLWDynastyEmblemView.Anchor(reset.image.rectTransform,new Vector2(.265f,.07f),new Vector2(.385f,.145f));
            BuildScaleControl(root);
            Button apply=CreateButton(root,"Apply","ПРИНЯТЬ ГЕРБ",ApplyDraft,new Color(.3f,.88f,.55f,1f));
            DLWDynastyEmblemView.Anchor(apply.image.rectTransform,new Vector2(.72f,.07f),new Vector2(.965f,.145f));
        }

        private void BuildScaleControl(RectTransform root)
        {
            Image panel = CreatePanel(root, "ScaleControl", new Color(.018f,.065f,.085f,1f),
                new Color(.22f,.82f,.96f,.72f));
            scalePanel = panel.gameObject;
            DLWDynastyEmblemView.Anchor(panel.rectTransform, new Vector2(.415f,.045f), new Vector2(.715f,.285f));

            scaleLabel = CreateText(panel.rectTransform, "ScaleLabel", "РАЗМЕР СИМВОЛА · 100%", 12f,
                FontStyles.Bold, TextAlignmentOptions.Center, new Color(.94f,.95f,.91f,1f));
            DLWDynastyEmblemView.Anchor(scaleLabel.rectTransform, new Vector2(.04f,.79f), new Vector2(.96f,.96f));
            scaleSlider = CreateSlider(panel.rectTransform, "ScaleTrack", new Vector2(.07f,.66f),
                new Vector2(.93f,.76f), OnScaleChanged);
            scaleSlider.minValue = .55f;
            scaleSlider.maxValue = 1.45f;
            scaleSlider.value = 1f;

            offsetXLabel = CreateText(panel.rectTransform, "OffsetXLabel", "СДВИГ X · 0%", 12f,
                FontStyles.Bold, TextAlignmentOptions.Center, new Color(.94f,.95f,.91f,1f));
            DLWDynastyEmblemView.Anchor(offsetXLabel.rectTransform, new Vector2(.04f,.47f), new Vector2(.96f,.64f));
            offsetXSlider = CreateSlider(panel.rectTransform, "OffsetXTrack", new Vector2(.07f,.34f),
                new Vector2(.93f,.44f), OnOffsetXChanged);

            offsetYLabel = CreateText(panel.rectTransform, "OffsetYLabel", "СДВИГ Y · 0%", 12f,
                FontStyles.Bold, TextAlignmentOptions.Center, new Color(.94f,.95f,.91f,1f));
            DLWDynastyEmblemView.Anchor(offsetYLabel.rectTransform, new Vector2(.04f,.15f), new Vector2(.96f,.32f));
            offsetYSlider = CreateSlider(panel.rectTransform, "OffsetYTrack", new Vector2(.07f,.02f),
                new Vector2(.93f,.12f), OnOffsetYChanged);
            scalePanel.SetActive(false);
        }

        private static Slider CreateSlider(Transform parent, string name, Vector2 min, Vector2 max,
            UnityAction<float> onChanged)
        {
            Image track = CreateImage(parent, name, new Color(.012f,.025f,.035f,1f));
            DLWDynastyEmblemView.Anchor(track.rectTransform, min, max);
            Image fill = CreateImage(track.rectTransform, "Fill", new Color(1f,.69f,.18f,1f));
            DLWDynastyEmblemView.Stretch(fill.rectTransform);
            Image handle = CreateImage(track.rectTransform, "Handle", new Color(.88f,.96f,1f,1f));
            RectTransform handleRect = handle.rectTransform;
            handleRect.anchorMin = handleRect.anchorMax = new Vector2(.5f,.5f);
            handleRect.sizeDelta = new Vector2(18f, 26f);
            handleRect.anchoredPosition = Vector2.zero;
            Outline handleOutline = handle.gameObject.AddComponent<Outline>();
            handleOutline.effectColor = new Color(.22f,.82f,.96f,1f);
            handleOutline.effectDistance = new Vector2(2f,-2f);
            Slider slider = track.gameObject.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle;
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        private void SelectCategory(Category value){ category=value; RebuildOptions(); RefreshScaleControl(); }
        private void Randomize(){ draft=DLWDynastyEmblemCatalog.RandomConfig(); preview.Apply(draft); RebuildOptions(); RefreshSelection(); RefreshScaleControl(); RefreshVisibilityButtons(); }
        private void ResetDraft(){ draft=DLWDynastyEmblemCatalog.Default(); preview.Apply(draft); RebuildOptions(); RefreshSelection(); RefreshScaleControl(); RefreshVisibilityButtons(); }
        private void Close(){ gameObject.SetActive(false); }
        private void ApplyDraft(){ onApply?.Invoke(draft.Clone()); gameObject.SetActive(false); }

        private void RebuildOptions()
        {
            optionButtons.Clear();
            for(int i=content.childCount-1;i>=0;i--){ GameObject child=content.GetChild(i).gameObject; child.SetActive(false); Destroy(child); }
            int count=GetCount(category);
            for(int i=0;i<count;i++)
            {
                int captured=i; Button button=CreateButton(content,"Option"+i,"",()=>SelectOption(captured),new Color(.22f,.82f,.96f,1f));
                DLWDynastyEmblemConfig candidate=draft.Clone(); SetValue(candidate,category,i);
                DLWDynastyEmblemView small=DLWDynastyEmblemView.Create(button.image.rectTransform,"Preview");
                DLWDynastyEmblemView.Anchor((RectTransform)small.transform,
                    category==Category.Shape?new Vector2(.06f,.27f):new Vector2(.2f,.3f),
                    category==Category.Shape?new Vector2(.94f,.98f):new Vector2(.8f,.95f));
                small.Apply(candidate); small.ConfigureCatalogPreview((int)category);
                TMP_Text label=CreateText(button.image.rectTransform,"Name",GetName(category,i),11f,FontStyles.Bold,TextAlignmentOptions.Center,new Color(.94f,.95f,.91f,1f));
                DLWDynastyEmblemView.Anchor(label.rectTransform,new Vector2(.04f,.02f),new Vector2(.96f,.3f));
                optionButtons.Add((button,i));
            }
            int rows=Mathf.CeilToInt(count/5f); content.sizeDelta=new Vector2(0,rows*114+24);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            RefreshOptionColors(); RefreshTabs();
        }

        private void RefreshScaleControl()
        {
            if (scalePanel == null || scaleSlider == null || draft == null) return;
            bool shapeMode = category == Category.Shape;
            bool symbolMode = category == Category.Symbol;
            bool ornamentMode = category == Category.Ornament;
            scalePanel.SetActive(shapeMode || symbolMode || ornamentMode);
            if (optionsViewport != null)
            {
                Vector2 minimum = optionsViewport.anchorMin;
                minimum.y = shapeMode || symbolMode || ornamentMode ? .30f : .18f;
                optionsViewport.anchorMin = minimum;
            }
            if (!shapeMode && !symbolMode && !ornamentMode) return;

            suppressScaleCallback = true;
            scaleSlider.minValue = shapeMode ? .75f : symbolMode ? .55f : .70f;
            scaleSlider.maxValue = shapeMode ? 1.25f : symbolMode ? 1.45f : 1.40f;
            scaleSlider.SetValueWithoutNotify(shapeMode ? draft.shapeScale :
                symbolMode ? draft.symbolScale : draft.ornamentScale);

            bool offsetMode = shapeMode || symbolMode || ornamentMode;
            offsetXLabel.gameObject.SetActive(offsetMode);
            offsetYLabel.gameObject.SetActive(offsetMode);
            offsetXSlider.gameObject.SetActive(offsetMode);
            offsetYSlider.gameObject.SetActive(offsetMode);
            if (offsetMode)
            {
                float minimum = shapeMode ? -.18f : symbolMode ? -.30f : -.25f;
                float maximum = shapeMode ? .18f : symbolMode ? .30f : .25f;
                offsetXSlider.minValue = minimum;
                offsetXSlider.maxValue = maximum;
                offsetYSlider.minValue = minimum;
                offsetYSlider.maxValue = maximum;
                offsetXSlider.SetValueWithoutNotify(shapeMode ? draft.shapeOffsetX :
                    symbolMode ? draft.symbolOffsetX : draft.ornamentOffsetX);
                offsetYSlider.SetValueWithoutNotify(shapeMode ? draft.shapeOffsetY :
                    symbolMode ? draft.symbolOffsetY : draft.ornamentOffsetY);
            }
            suppressScaleCallback = false;
            RefreshScaleLabel();
        }

        private void OnScaleChanged(float value)
        {
            if (suppressScaleCallback || draft == null) return;
            float rounded = Mathf.Round(value * 100f) / 100f;
            if (category == Category.Shape) draft.shapeScale = rounded;
            else if (category == Category.Symbol) draft.symbolScale = rounded;
            else if (category == Category.Ornament) draft.ornamentScale = rounded;
            else return;
            preview.Apply(draft);
            RefreshScaleLabel();
            RefreshSelection();
        }

        private void OnOffsetXChanged(float value)
        {
            if (suppressScaleCallback || draft == null) return;
            float rounded = Mathf.Round(value * 100f) / 100f;
            if (category == Category.Shape) draft.shapeOffsetX = rounded;
            else if (category == Category.Symbol) draft.symbolOffsetX = rounded;
            else if (category == Category.Ornament) draft.ornamentOffsetX = rounded;
            else return;
            preview.Apply(draft);
            RefreshScaleLabel();
            RefreshSelection();
        }

        private void OnOffsetYChanged(float value)
        {
            if (suppressScaleCallback || draft == null) return;
            float rounded = Mathf.Round(value * 100f) / 100f;
            if (category == Category.Shape) draft.shapeOffsetY = rounded;
            else if (category == Category.Symbol) draft.symbolOffsetY = rounded;
            else if (category == Category.Ornament) draft.ornamentOffsetY = rounded;
            else return;
            preview.Apply(draft);
            RefreshScaleLabel();
            RefreshSelection();
        }

        private void RefreshScaleLabel()
        {
            if (scaleLabel == null || draft == null) return;
            bool shapeMode = category == Category.Shape;
            bool symbolMode = category == Category.Symbol;
            float value = shapeMode ? draft.shapeScale : symbolMode ? draft.symbolScale : draft.ornamentScale;
            string label = shapeMode ? "РАЗМЕР ФОРМЫ" : symbolMode ? "РАЗМЕР СИМВОЛА" : "РАЗМЕР УКРАШЕНИЯ";
            scaleLabel.text = label +
                              " · " + Mathf.RoundToInt(value * 100f) + "%";
            float x = shapeMode ? draft.shapeOffsetX : symbolMode ? draft.symbolOffsetX : draft.ornamentOffsetX;
            float y = shapeMode ? draft.shapeOffsetY : symbolMode ? draft.symbolOffsetY : draft.ornamentOffsetY;
            string subject = shapeMode ? "ФОРМЫ" : symbolMode ? "СИМВОЛА" : "УКРАШЕНИЯ";
            offsetXLabel.text = "СДВИГ X " + subject + " · " + SignedPercent(x);
            offsetYLabel.text = "СДВИГ Y " + subject + " · " + SignedPercent(y);
        }

        private static string SignedPercent(float value)
        {
            int percent = Mathf.RoundToInt(value * 100f);
            return (percent > 0 ? "+" : string.Empty) + percent + "%";
        }

        private void ToggleShapeVisibility()
        {
            if (draft == null) return;
            draft.shapeDisabled = !draft.shapeDisabled;
            RefreshVisibilityState();
        }

        private void ToggleSymbolVisibility()
        {
            if (draft == null) return;
            draft.symbolDisabled = !draft.symbolDisabled;
            RefreshVisibilityState();
        }

        private void ToggleOrnamentVisibility()
        {
            if (draft == null) return;
            draft.ornamentDisabled = !draft.ornamentDisabled;
            RefreshVisibilityState();
        }

        private void RefreshVisibilityState()
        {
            preview.Apply(draft);
            RefreshVisibilityButtons();
            RefreshSelection();
        }

        private void RefreshVisibilityButtons()
        {
            if (draft == null) return;
            SetVisibilityButton(shapeVisibilityButton, "ФОРМА", !draft.shapeDisabled);
            SetVisibilityButton(symbolVisibilityButton, "СИМВОЛ", !draft.symbolDisabled);
            SetVisibilityButton(ornamentVisibilityButton, "ДЕКОР", !draft.ornamentDisabled);
        }

        private static void SetVisibilityButton(Button button, string label, bool enabled)
        {
            if (button == null) return;
            button.image.color = enabled
                ? new Color(.78f,1f,.9f,1f)
                : new Color(1f,.75f,.72f,1f);
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = label + (enabled ? ": ВКЛ" : ": ВЫКЛ");
            Outline outline = button.GetComponent<Outline>();
            if (outline != null)
                outline.effectColor = enabled ? new Color(.3f,.88f,.55f,1f) : new Color(1f,.34f,.27f,1f);
        }

        private void SelectOption(int index){ SetValue(draft,category,index); preview.Apply(draft); RefreshOptionColors(); RefreshSelection(); }
        private void RefreshOptionColors(){ int selected=GetValue(draft,category); foreach((Button button,int index) in optionButtons){bool active=index==selected;button.image.color=active?new Color(.09f,.31f,.23f,1f):new Color(.018f,.065f,.085f,1f);Outline border=button.GetComponent<Outline>();if(border!=null){border.effectColor=active?new Color(1f,.69f,.18f,1f):new Color(.22f,.82f,.96f,.72f);border.effectDistance=active?new Vector2(3,-3):new Vector2(1,-1);}} }
        private void RefreshTabs(){ for(int i=0;i<tabButtons.Count;i++) tabButtons[i].image.color=i==(int)category?new Color(.12f,.48f,.34f,1f):new Color(.025f,.09f,.12f,1f); }
        private void RefreshSelection(){ selectionText.text="<b>"+DLWDynastyEmblemCatalog.ShapeNames[draft.shape]+(draft.shapeDisabled?" · ВЫКЛ":"")+" · "+Mathf.RoundToInt(draft.shapeScale*100f)+"% · X"+SignedPercent(draft.shapeOffsetX)+" Y"+SignedPercent(draft.shapeOffsetY)+"</b> · "+DLWDynastyEmblemCatalog.PatternNames[draft.pattern]+"\n"+DLWDynastyEmblemCatalog.SymbolNames[draft.symbol]+(draft.symbolDisabled?" · ВЫКЛ":"")+" · "+Mathf.RoundToInt(draft.symbolScale*100f)+"% · X"+SignedPercent(draft.symbolOffsetX)+" Y"+SignedPercent(draft.symbolOffsetY)+"\n"+DLWDynastyEmblemCatalog.OrnamentNames[draft.ornament]+(draft.ornamentDisabled?" · ВЫКЛ":"")+" · "+Mathf.RoundToInt(draft.ornamentScale*100f)+"% · X"+SignedPercent(draft.ornamentOffsetX)+" Y"+SignedPercent(draft.ornamentOffsetY)+" · "+DLWDynastyEmblemCatalog.PaletteNames[draft.palette]; }
        private static int GetCount(Category c)=>c switch{Category.Shape=>DLWDynastyEmblemCatalog.ShapeCount,Category.Pattern=>DLWDynastyEmblemCatalog.PatternCount,Category.Symbol=>DLWDynastyEmblemCatalog.SymbolCount,Category.Ornament=>DLWDynastyEmblemCatalog.OrnamentCount,_=>DLWDynastyEmblemCatalog.PaletteCount};
        private static int GetValue(DLWDynastyEmblemConfig c,Category category)=>category switch{Category.Shape=>c.shape,Category.Pattern=>c.pattern,Category.Symbol=>c.symbol,Category.Ornament=>c.ornament,_=>c.palette};
        private static void SetValue(DLWDynastyEmblemConfig c,Category category,int value){switch(category){case Category.Shape:c.shape=value;break;case Category.Pattern:c.pattern=value;break;case Category.Symbol:c.symbol=value;break;case Category.Ornament:c.ornament=value;break;default:c.palette=value;break;}}
        private static string GetName(Category c,int i)=>c switch{Category.Shape=>DLWDynastyEmblemCatalog.ShapeNames[i],Category.Pattern=>DLWDynastyEmblemCatalog.PatternNames[i],Category.Symbol=>DLWDynastyEmblemCatalog.SymbolNames[i],Category.Ornament=>DLWDynastyEmblemCatalog.OrnamentNames[i],_=>DLWDynastyEmblemCatalog.PaletteNames[i]};

        private static Image CreatePanel(Transform parent,string name,Color fill,Color border){Image image=CreateImage(parent,name,fill);Outline outline=image.gameObject.AddComponent<Outline>();outline.effectColor=border;outline.effectDistance=new Vector2(2,-2);DLWPhoneHudStyle.LegacyPanel(image); return image;}
        private static Image CreateImage(Transform parent,string name,Color color){Image image=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).GetComponent<Image>();image.transform.SetParent(parent,false);image.color=color;return image;}
        private static TMP_Text CreateText(Transform parent,string name,string value,float size,FontStyles style,TextAlignmentOptions align,Color color){TextMeshProUGUI text=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();text.transform.SetParent(parent,false);text.text=value;text.fontSize=size;text.fontStyle=style;text.alignment=align;text.color=color;text.overflowMode=TextOverflowModes.Ellipsis;text.raycastTarget=false;MainLobbyButtonStyle.ApplyFont(text);DLWPhoneHudStyle.LegacyText(text); return text;}
        private static Button CreateButton(Transform parent,string name,string label,UnityAction action,Color accent){Image image=CreatePanel(parent,name,new Color(.025f,.09f,.12f,1f),accent);Button button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(action);TMP_Text text=CreateText(image.rectTransform,"Label",label,14f,FontStyles.Bold,TextAlignmentOptions.Center,new Color(.94f,.95f,.91f,1f));DLWDynastyEmblemView.Stretch(text.rectTransform,new Vector2(6,4),new Vector2(-6,-4));DLWPhoneHudStyle.LegacyButton(button); return button;}
    }
}
