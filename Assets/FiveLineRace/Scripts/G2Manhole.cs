using System.Collections.Generic;
using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Люк на асфальте: красный прибавляет 5% скорости, зелёный отнимает 5%.
    /// Сам по себе люк — плоская картинка, столкновения с ним нет.
    /// </summary>
    public class Manhole2D : MonoBehaviour
    {
        public bool faster;
    }

    /// <summary>
    /// Крышка люка рисуется в текстуру: стальной рант, цветное кольцо,
    /// болты, радиальные канавки и стрелка «быстрее/медленнее».
    /// Текстура ложится на круглый меш, поэтому у люка нет углов.
    /// </summary>
    public static class G2ManholeArt
    {
        const int Size = 256;
        const float Texel = 2f / Size;
        const float Aa = Texel * 1.2f;

        static readonly Dictionary<bool, Texture2D> Textures = new Dictionary<bool, Texture2D>();
        static readonly Dictionary<bool, Material> Materials = new Dictionary<bool, Material>();

        static readonly Color Steel = new Color(0.34f, 0.37f, 0.44f);
        static readonly Color SteelLight = new Color(0.66f, 0.71f, 0.79f);
        static readonly Color Ink = new Color(0.055f, 0.065f, 0.085f);

        public static Texture2D GetTexture(bool faster)
        {
            Texture2D texture;
            if (Textures.TryGetValue(faster, out texture) && texture != null) return texture;

            texture = Build(faster ? G2.ManholeFast : G2.ManholeSlow, faster);
            Textures[faster] = texture;
            return texture;
        }

        public static Material GetMaterial(bool faster)
        {
            Material material;
            if (Materials.TryGetValue(faster, out material) && material != null) return material;

            material = G2Mats.MakeTextured(GetTexture(faster));
            Materials[faster] = material;
            return material;
        }

        static Texture2D Build(Color accent, bool faster)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true);
            texture.name = faster ? "flr_manhole_fast" : "flr_manhole_slow";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;

            Color halo = Color.Lerp(Ink, accent, 0.42f);
            Color bandDeep = Color.Lerp(accent, Ink, 0.42f);
            Color arrow = Color.Lerp(accent, Color.white, 0.55f);

            // Шесть болтов на цветном кольце.
            var boltX = new float[6];
            var boltY = new float[6];
            for (int i = 0; i < 6; i++)
            {
                float angle = (90f + i * 60f) * Mathf.Deg2Rad;
                boltX[i] = Mathf.Cos(angle) * 0.748f;
                boltY[i] = Mathf.Sin(angle) * 0.748f;
            }

            var pixels = new Color32[Size * Size];

            for (int py = 0; py < Size; py++)
            {
                float y = (py + 0.5f) / Size * 2f - 1f;

                for (int px = 0; px < Size; px++)
                {
                    float x = (px + 0.5f) / Size * 2f - 1f;
                    float r = Mathf.Sqrt(x * x + y * y);

                    // Свет падает сверху-слева: металл переливается, а не выглядит пятном.
                    float light = 0.88f + 0.18f * Mathf.Clamp(-x * 0.55f + y * 0.82f, -1f, 1f);

                    // Тёмная внешняя кромка и цветной ободок.
                    Color c = Shade(Color.Lerp(halo, Ink, 0.5f), light);
                    c = Over(c, Shade(halo, light), Disc(r, 0.975f));

                    // Стальной рант с фаской.
                    c = Over(c, Shade(SteelLight, light), Disc(r, 0.925f));
                    c = Over(c, Shade(Steel, light), Disc(r, 0.888f));

                    // Канавка и цветное кольцо.
                    c = Over(c, Ink, Disc(r, 0.862f));
                    c = Over(c, Shade(accent, light), Disc(r, 0.850f));
                    c = Over(c, Shade(bandDeep, light), Disc(r, 0.806f));

                    // Тёмный уступ, светлая фаска и стальная плита.
                    c = Over(c, Ink, Disc(r, 0.664f));
                    c = Over(c, Shade(SteelLight, light), Disc(r, 0.650f));

                    Color plate = Shade(Steel, light * (1f + 0.035f * Mathf.Sin(r * 210f)));
                    c = Over(c, plate, Disc(r, 0.626f));

                    if (r < 0.60f)
                    {
                        // Радиальные канавки.
                        float angle = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
                        float offset = Mathf.Repeat(angle - 15f, 30f);
                        if (offset > 15f) offset -= 30f;

                        float dist = Mathf.Abs(offset) * Mathf.Deg2Rad * r;
                        float span = Smooth(0.33f, 0.37f, r) * (1f - Smooth(0.54f, 0.57f, r));
                        float groove = span * (1f - Smooth(0.005f, 0.011f, dist));

                        c = Color.Lerp(c, Ink, groove * 0.85f);
                    }

                    // Болты со шлицем.
                    for (int i = 0; i < 6; i++)
                    {
                        float dx = x - boltX[i];
                        float dy = y - boltY[i];
                        float bd = Mathf.Sqrt(dx * dx + dy * dy);

                        c = Color.Lerp(c, Ink, (1f - Smooth(0.032f, 0.046f, bd)) * 0.9f);

                        float head = 1f - Smooth(0.024f, 0.034f, bd);
                        if (head > 0.001f)
                        {
                            c = Color.Lerp(c, Shade(SteelLight, light), head);

                            float u = (dx + dy) * 0.7071f;
                            float v = (-dx + dy) * 0.7071f;
                            float slot = (1f - Smooth(0.003f, 0.006f, Mathf.Abs(v)))
                                       * (1f - Smooth(0.014f, 0.018f, Mathf.Abs(u)));
                            c = Color.Lerp(c, Ink, slot * 0.75f);
                        }
                    }

                    // Стрелка: вверх — ускорение, вниз — замедление. С тенью.
                    float shadow = ArrowMask(x - 0.014f, y + 0.016f, faster);
                    c = Color.Lerp(c, Ink, shadow * 0.45f);

                    float arrowMask = ArrowMask(x, y, faster);
                    c = Color.Lerp(c, arrow, arrowMask);

                    pixels[py * Size + px] = c;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            return texture;
        }

        static float ArrowMask(float x, float y, bool faster)
        {
            // У «вниз» просто переворачиваем стрелку вокруг центра.
            float ay = faster ? y : -y;

            float shaft = BoxMask(x, ay, 0.052f, -0.205f, 0.012f);
            float head = TriangleMask(x, ay, 0.165f, -0.005f, 0.265f);
            return Mathf.Max(shaft, head);
        }

        static float BoxMask(float x, float y, float halfX, float yMin, float yMax)
        {
            float dx = 1f - Smooth(halfX - Aa, halfX + Aa, Mathf.Abs(x));
            float dy = Smooth(yMin - Aa, yMin + Aa, y) * (1f - Smooth(yMax - Aa, yMax + Aa, y));
            return dx * dy;
        }

        static float TriangleMask(float x, float y, float halfWidth, float baseY, float tipY)
        {
            float height = tipY - baseY;
            float t = (y - baseY) / height;
            if (t <= 0f || t >= 1f) return 0f;

            float half = halfWidth * (1f - t);
            return 1f - Smooth(half - Aa, half + Aa, Mathf.Abs(x));
        }

        static float Disc(float r, float radius)
        {
            return 1f - Smooth(radius - Aa, radius + Aa, r);
        }

        static float Smooth(float edge0, float edge1, float value)
        {
            float t = Mathf.Clamp01((value - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        static Color Over(Color lower, Color upper, float alpha)
        {
            if (alpha <= 0.001f) return lower;
            return Color.Lerp(lower, upper, Mathf.Clamp01(alpha));
        }

        static Color Shade(Color color, float k)
        {
            return new Color(
                Mathf.Clamp01(color.r * k),
                Mathf.Clamp01(color.g * k),
                Mathf.Clamp01(color.b * k),
                color.a);
        }
    }
}
