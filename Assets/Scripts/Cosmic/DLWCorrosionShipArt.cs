using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Sprite-backed bundle11 ship renderer. The procedural graphic remains the fallback when any active layer is absent.
    /// This component is driven by DLWArcadeShipGraphic; it never creates children from OnPopulateMesh.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DLWCorrosionShipArt : MonoBehaviour
    {
        private const string ResourceRoot = "DynastyLegacy/Arcade/ShipV11/";
        private const float CanvasWidth = 640f;
        private const float CanvasHeight = 760f;
        private const float AuthoredUnit = 560f;
        private const float ModuleWidth = 110f;
        private const float ModuleHeight = 150f;
        private const float ModuleScale = 1.25f;
        private const float AssemblyStartScale = .12f;

        private static readonly Vector2 AssemblyOrigin = new Vector2(320f, CanvasHeight - 392f);
        private static readonly Vector2 ModulePivot = new Vector2(55f / 110f, 40f / 150f);
        private static readonly Vector2[] Mounts =
        {
            new Vector2(146.4f, CanvasHeight - 352f),
            new Vector2(493.6f, CanvasHeight - 352f),
            new Vector2(191.2f, CanvasHeight - 520f),
            new Vector2(448.8f, CanvasHeight - 520f)
        };

        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>(64);

        private RectTransform canvas;
        private Image auxiliary03, hullBase, evolution01, evolution02, evolution04, cannon;
        private readonly Image[] modules = new Image[4];
        private bool hierarchyReady;

        internal static Sprite LoadHull(int layer)
        {
            string name = layer == 0 ? "hull-base-without-cannon" :
                layer >= 1 && layer <= 4 ? "hull-layer-0" + layer : string.Empty;
            return string.IsNullOrEmpty(name) ? null : Load(name);
        }

        internal static Sprite LoadCannon(int rank)
        {
            return Load("base-cannon-r" + VisualRank(rank));
        }

        internal static Sprite LoadWeapon(DLWArcadeWeaponKind kind, int rank)
        {
            int index = Mathf.Clamp((int)kind, 0, DLWCorrosionArcadeWeapons.Count - 1);
            string id = ((DLWArcadeWeaponKind)index).ToString().ToLowerInvariant();
            return Load("weapon-" + id + "-r" + VisualRank(rank));
        }

        internal static Sprite LoadWeaponPortrait(DLWArcadeWeaponKind kind,int rank)
        {
            int index=Mathf.Clamp((int)kind,0,DLWCorrosionArcadeWeapons.Count-1);
            string name="weapon-"+((DLWArcadeWeaponKind)index).ToString().ToLowerInvariant()+"-r"+VisualRank(rank);
            string key="portrait/"+name;
            if(SpriteCache.TryGetValue(key,out Sprite cached))return cached;
            var portrait=global::DownloadedResources.Load<Sprite>("DynastyLegacy/Arcade/WeaponPortraitsV11/"+name);
            if(portrait==null)portrait=LoadWeapon(kind,rank);
            SpriteCache[key]=portrait;return portrait;
        }

        internal static void ApplyRarityFrame(Button button,int rarity,bool selected=false)
        {
            if(button==null)return;
            var sprite=Load("rarity-"+Mathf.Clamp(rarity,0,3));if(sprite==null)return;
            var existing=button.transform.Find("AuthoredRarityFrame");
            Image frame;
            if(existing==null)
            {
                var host=new GameObject("AuthoredRarityFrame",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
                var rect=host.GetComponent<RectTransform>();rect.SetParent(button.transform,false);
                rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                frame=host.GetComponent<Image>();frame.raycastTarget=false;rect.SetSiblingIndex(1);
            }
            else frame=existing.GetComponent<Image>();
            frame.sprite=sprite;frame.type=Image.Type.Sliced;frame.color=Color.white;
            DLWArcadeButtonSkin.Select(button,selected);
            button.image.sprite=null;button.image.type=Image.Type.Simple;
            button.image.color=selected?new Color(.10f,.18f,.14f):new Color(.045f,.08f,.065f);
        }

        internal static Sprite LoadDrone()
        {
            return Load("active-support-drone");
        }

        /// <summary>
        /// Updates the native layers and returns true only when every currently visible sprite is available.
        /// Caller can skip procedural mesh generation on true and retain it unchanged on false.
        /// </summary>
        internal bool UpdateVisual(int[] levels, int[] stableMounts, int animatingSlot,
            int animatingStage, float smoothAssembly)
        {
            EnsureHierarchy();
            FitCanvas();

            Sprite baseSprite = LoadHull(0);
            Sprite cannonSprite = LoadCannon(Level(levels, 0, 1));
            if (baseSprite == null || cannonSprite == null) return HideAndFail();

            hullBase.sprite = baseSprite;
            cannon.sprite = cannonSprite;
            hullBase.gameObject.SetActive(true);
            cannon.gameObject.SetActive(true);

            int installed = InstalledCount(levels, stableMounts);
            float assembly = Mathf.Clamp01(smoothAssembly);
            if (!SetEvolution(auxiliary03, 3, installed, animatingSlot, animatingStage, assembly) ||
                !SetEvolution(evolution01, 1, installed, animatingSlot, animatingStage, assembly) ||
                !SetEvolution(evolution02, 2, installed, animatingSlot, animatingStage, assembly) ||
                !SetEvolution(evolution04, 4, installed, animatingSlot, animatingStage, assembly))
                return HideAndFail();

            int fallbackKind = 1;
            for (int slot = 0; slot < modules.Length; slot++)
            {
                int kind = stableMounts != null && slot < stableMounts.Length ? stableMounts[slot] : 0;
                if ((kind <= 0 || kind >= DLWCorrosionArcadeWeapons.Count) && stableMounts == null)
                {
                    while (fallbackKind < DLWCorrosionArcadeWeapons.Count && Level(levels, fallbackKind, 0) <= 0)
                        fallbackKind++;
                    kind = fallbackKind < DLWCorrosionArcadeWeapons.Count ? fallbackKind++ : 0;
                }
                int rank = Level(levels, kind, 0);
                if (kind <= 0 || rank <= 0)
                {
                    modules[slot].gameObject.SetActive(false);
                    continue;
                }

                Sprite sprite = LoadWeapon((DLWArcadeWeaponKind)kind, rank);
                if (sprite == null) return HideAndFail();
                Image image = modules[slot];
                image.sprite = sprite;
                image.gameObject.SetActive(true);
                float progress = slot == animatingSlot ? assembly : 1f;
                image.rectTransform.anchoredPosition = Vector2.Lerp(AssemblyOrigin, Mounts[slot], progress);
                float scale = ModuleScale * Mathf.Lerp(AssemblyStartScale, 1f, progress);
                image.rectTransform.sizeDelta = new Vector2(ModuleWidth * scale, ModuleHeight * scale);
                image.color = new Color(1f, 1f, 1f, Mathf.Lerp(.25f, 1f, progress));
            }

            canvas.gameObject.SetActive(true);
            return true;
        }

        private void EnsureHierarchy()
        {
            if (hierarchyReady && canvas != null) return;
            var root = new GameObject("ShipV11NativeArt", typeof(RectTransform));
            canvas = root.GetComponent<RectTransform>();
            canvas.SetParent(transform, false);
            canvas.anchorMin = canvas.anchorMax = new Vector2(.5f, .5f);
            canvas.pivot = new Vector2(.5f, .5f);
            canvas.sizeDelta = new Vector2(CanvasWidth, CanvasHeight);

            // Authored paint order: auxiliary engines below the base, then stages 01/02/04,
            // dynamic Cannon and finally the four stable weapon mounts.
            auxiliary03 = CreateFullCanvasImage("AuxiliaryEngines03", canvas);
            hullBase = CreateFullCanvasImage("HullBaseWithoutCannon", canvas);
            evolution01 = CreateFullCanvasImage("Evolution01", canvas);
            evolution02 = CreateFullCanvasImage("Evolution02", canvas);
            evolution04 = CreateFullCanvasImage("Evolution04", canvas);
            cannon = CreateFullCanvasImage("DynamicCannon", canvas);
            for (int slot = 0; slot < modules.Length; slot++)
                modules[slot] = CreateModuleImage("WeaponSlot" + slot, canvas);
            hierarchyReady = true;
        }

        private void FitCanvas()
        {
            var host = transform as RectTransform;
            if (host == null || canvas == null) return;
            // v07 is authored on a 640x760 canvas around (320,380), but its gameplay unit is 560.
            // Match the procedural renderer's unit instead of fitting the transparent canvas bounds.
            float unit = Mathf.Max(1f, Mathf.Min(Mathf.Abs(host.rect.width) / 1.05f,
                Mathf.Abs(host.rect.height)));
            float scale = unit / AuthoredUnit;
            if (float.IsNaN(scale) || float.IsInfinity(scale) || scale <= 0f) scale = .001f;
            canvas.localScale = new Vector3(scale, scale, 1f);
            canvas.anchoredPosition = Vector2.zero;
        }

        private bool SetEvolution(Image image, int stage, int installed, int animatingSlot,
            int animatingStage, float assembly)
        {
            bool visible = installed >= stage;
            image.gameObject.SetActive(visible);
            if (!visible) return true;
            Sprite sprite = LoadHull(stage);
            if (sprite == null) return false;
            image.sprite = sprite;
            bool assembling = animatingSlot >= 0 && animatingStage == stage;
            float progress = assembling ? assembly : 1f;
            float scale = Mathf.Lerp(AssemblyStartScale, 1f, progress);
            image.rectTransform.localScale = new Vector3(scale, scale, 1f);
            image.color = new Color(1f, 1f, 1f, Mathf.Lerp(.25f, 1f, progress));
            return true;
        }

        private bool HideAndFail()
        {
            if (canvas != null) canvas.gameObject.SetActive(false);
            return false;
        }

        private static int InstalledCount(int[] levels, int[] stableMounts)
        {
            int count = 0;
            if (stableMounts != null)
            {
                for (int i = 0; i < Mathf.Min(4, stableMounts.Length); i++)
                {
                    int kind = stableMounts[i];
                    if (kind > 0 && Level(levels, kind, 0) > 0) count++;
                }
                return count;
            }
            if (levels == null) return 0;
            for (int kind = 1; kind < levels.Length && count < 4; kind++) if (levels[kind] > 0) count++;
            return count;
        }

        private static int Level(int[] levels, int index, int fallback)
        {
            return levels != null && index >= 0 && index < levels.Length
                ? Mathf.Clamp(levels[index], 0, 5) : fallback;
        }

        private static int VisualRank(int rank)
        {
            rank = Mathf.Clamp(rank, 1, 5);
            return rank <= 2 ? 1 : rank <= 4 ? 3 : 5;
        }

        private static Sprite Load(string asset)
        {
            if (SpriteCache.TryGetValue(asset, out Sprite cached)) return cached;
            Sprite sprite = global::DownloadedResources.Load<Sprite>(ResourceRoot + asset);
            SpriteCache[asset] = sprite;
            return sprite;
        }

        private static Image CreateFullCanvasImage(string name, RectTransform parent)
        {
            var image = CreateImage(name, parent);
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(320f / CanvasWidth, 1f - 392f / CanvasHeight);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return image;
        }

        private static Image CreateModuleImage(string name, RectTransform parent)
        {
            var image = CreateImage(name, parent);
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = ModulePivot;
            rect.sizeDelta = new Vector2(ModuleWidth * ModuleScale, ModuleHeight * ModuleScale);
            return image;
        }

        private static Image CreateImage(string name, RectTransform parent)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            var image = root.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = false;
            image.color = Color.white;
            return image;
        }
    }
}
