using System.Collections.Generic;
using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Перекрашивает город при въезде в новый квартал. Цвета берутся из
    /// общей палитры, а переход разбит на короткие шаги, чтобы смена
    /// квартала не выглядела резким «переключением лампы».
    /// Цвет задаётся через MaterialPropertyBlock: материал у квадов общий,
    /// поэтому переход не плодит новые материалы на каждый кадр.
    /// </summary>
    public class CityZone2D : MonoBehaviour
    {
        public enum Kind
        {
            Backdrop,
            Building,
            FarBuilding,
            Facade,
            Roof,
            Window,
            WindowFar,
            Neon,
            NeonCore,
            Awning,
            Tree
        }

        public class Tint
        {
            public Renderer Renderer;
            public Kind Kind;
            public Color BaseColor;
            public MaterialPropertyBlock Block;

            public static Tint Of(GameObject go, Kind kind, Color baseColor)
            {
                return new Tint
                {
                    Renderer = go != null ? go.GetComponent<Renderer>() : null,
                    Kind = kind,
                    BaseColor = baseColor
                };
            }
        }

        const float TransitionTime = 1.1f;

        readonly List<Tint> items = new List<Tint>();
        int colorId = -1;
        int currentZone;
        int fromZone;
        int toZone;
        float elapsed;
        bool transitioning;

        public void Init(List<Tint> tints)
        {
            items.Clear();
            if (tints != null)
            {
                for (int i = 0; i < tints.Count; i++)
                {
                    if (tints[i].Renderer == null) continue;

                    var tint = tints[i];
                    tint.Block = new MaterialPropertyBlock();
                    items.Add(tint);
                }
            }

            colorId = ResolveColorId();
            currentZone = 0;
            fromZone = 0;
            toZone = 0;
            transitioning = false;
            Apply(1f);
        }

        int ResolveColorId()
        {
            // URP Unlit хранит цвет в _BaseColor, старый шейдер — в color.
            for (int i = 0; i < items.Count; i++)
            {
                Material mat = items[i].Renderer.sharedMaterial;
                if (mat == null) continue;
                if (mat.HasProperty("_BaseColor")) return Shader.PropertyToID("_BaseColor");
                if (mat.HasProperty("color")) return Shader.PropertyToID("color");
            }

            return Shader.PropertyToID("_BaseColor");
        }

        /// <summary>Включает квартал сразу (старт, выход в меню) или плавно.</summary>
        public void SetDistrict(int index, bool instant)
        {
            index = Mathf.Clamp(index, 0, G2City.Zones.Length - 1);

            if (instant)
            {
                currentZone = index;
                fromZone = index;
                toZone = index;
                transitioning = false;
                Apply(1f);
                return;
            }

            if (!transitioning && index == currentZone) return;

            fromZone = transitioning ? toZone : currentZone;
            toZone = index;
            elapsed = 0f;
            transitioning = true;
            Apply(0f);
        }

        void Update()
        {
            if (!transitioning) return;

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / TransitionTime);
            Apply(t);

            if (t >= 1f)
            {
                currentZone = toZone;
                transitioning = false;
            }
        }

        void Apply(float t)
        {
            CityPalette a = G2City.Zones[fromZone];
            CityPalette b = G2City.Zones[toZone];

            for (int i = 0; i < items.Count; i++)
            {
                Tint item = items[i];
                Color color = Color.Lerp(
                    Target(a, item.Kind, item.BaseColor),
                    Target(b, item.Kind, item.BaseColor),
                    t);

                item.Block.SetColor(colorId, color);
                item.Renderer.SetPropertyBlock(item.Block);
            }
        }

        static Color Target(CityPalette p, Kind kind, Color baseColor)
        {
            switch (kind)
            {
                case Kind.Backdrop: return p.Backdrop;
                case Kind.Building: return p.Building;
                case Kind.FarBuilding: return p.FarBuilding;
                case Kind.Facade: return p.Facade;
                case Kind.Roof: return p.Roof;
                case Kind.Window: return Color.Lerp(baseColor, p.Window, 0.9f);
                case Kind.WindowFar: return Color.Lerp(baseColor, p.WindowFar, 0.9f);
                case Kind.Neon: return Color.Lerp(baseColor, p.Accent, 0.65f);
                case Kind.NeonCore: return Color.Lerp(baseColor, p.Accent, 0.65f);
                case Kind.Awning: return Color.Lerp(baseColor, p.Awning, 0.6f);
                case Kind.Tree: return Color.Lerp(baseColor, p.Tree, 0.55f);
                default: return baseColor;
            }
        }
    }
}
