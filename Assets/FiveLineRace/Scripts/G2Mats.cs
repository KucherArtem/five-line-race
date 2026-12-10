using System.Collections.Generic;
using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Плоские (unlit) материалы: сцена двумерная, свет не нужен.
    /// </summary>
    public static class G2Mats
    {
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Material> SoftCache = new Dictionary<string, Material>();
        static Shader unlitShader;
        static Material softTemplate;

        static Shader UnlitShader
        {
            get
            {
                // Материал из Resources гарантирует, что URP Unlit и его варианты
                // реально попали в билд (его создаёт редакторский билдер).
                if (unlitShader == null)
                {
                    var template = Resources.Load<Material>("TurboUnlit");
                    if (template != null) unlitShader = template.shader;
                }
                if (unlitShader == null) unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
                if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");
                if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");
                return unlitShader;
            }
        }

        public static Material Make(Color color)
        {
            string key = ColorUtility.ToHtmlStringRGB(color);
            Material cached;
            if (Cache.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }

            var m = new Material(UnlitShader);
            m.name = "M2_" + key;

            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            else m.color = color;

            // Квады должны быть видны с любой стороны — не зависим от ориентации.
            if (m.HasProperty("_Cull")) m.SetInt("_Cull", 0);

            m.enableInstancing = true;
            Cache[key] = m;
            return m;
        }

        /// <summary>
        /// Unlit-материал с текстурой. Цвет оставляем белым, чтобы текстура
        /// показывалась как нарисована.
        /// </summary>
        public static Material MakeTextured(Texture2D texture)
        {
            var m = new Material(UnlitShader);
            m.name = "M2_T_" + texture.name;

            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texture);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", texture);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            else m.color = Color.white;

            if (m.HasProperty("_Cull")) m.SetInt("_Cull", 0);

            m.enableInstancing = true;
            return m;
        }

        /// <summary>
        /// Полупрозрачный unlit-материал: мягкие тени, световые пятна и градиенты.
        /// Шаблон лежит в Resources, чтобы прозрачный вариант шейдера попал в билд.
        /// </summary>
        public static Material MakeSoft(Color color, Texture2D texture)
        {
            string key = ColorUtility.ToHtmlStringRGBA(color) + "_" +
                         (texture != null ? texture.name : "none");

            Material cached;
            if (SoftCache.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }

            Material template = SoftTemplate;
            var m = template != null ? new Material(template) : new Material(UnlitShader);
            m.name = "M2_S_" + key;

            ConfigureSoft(m);

            if (m.HasProperty("_BaseMap") && texture != null) m.SetTexture("_BaseMap", texture);
            if (m.HasProperty("_MainTex") && texture != null) m.SetTexture("_MainTex", texture);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            else m.color = color;

            if (m.HasProperty("_Cull")) m.SetInt("_Cull", 0);

            m.enableInstancing = true;
            SoftCache[key] = m;
            return m;
        }

        static Material SoftTemplate
        {
            get
            {
                if (softTemplate == null) softTemplate = Resources.Load<Material>("TurboUnlitSoft");
                return softTemplate;
            }
        }

        /// <summary>Переводит материал URP Unlit в режим альфа-смешивания.</summary>
        public static void ConfigureSoft(Material m)
        {
            m.SetOverrideTag("RenderType", "Transparent");
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend"))
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);

            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        public static void Clear()
        {
            Cache.Clear();
            SoftCache.Clear();
        }
    }
}
