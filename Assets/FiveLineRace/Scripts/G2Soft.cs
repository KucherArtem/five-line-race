using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Мягкие текстуры для теней, световых пятен и градиентных полос.
    /// Раньше вся графика была только из непрозрачных квадов; эти текстуры
    /// дают плавные края, не заводя внешних ассетов.
    /// </summary>
    public static class G2Soft
    {
        static Texture2D radial;
        static Texture2D fadeLeft;
        static Texture2D fadeRight;
        static Sprite radialSprite;

        /// <summary>Круглое пятно: альфа 1 в центре, плавно к 0 на краю.</summary>
        public static Texture2D Radial
        {
            get
            {
                if (radial == null) radial = BuildRadial(128);
                return radial;
            }
        }

        /// <summary>Градиент по ширине ленты: ярко слева, прозрачно справа.</summary>
        public static Texture2D FadeLeft
        {
            get
            {
                if (fadeLeft == null) fadeLeft = BuildFade(1f);
                return fadeLeft;
            }
        }

        /// <summary>Градиент по ширине ленты: прозрачно слева, ярко справа.</summary>
        public static Texture2D FadeRight
        {
            get
            {
                if (fadeRight == null) fadeRight = BuildFade(-1f);
                return fadeRight;
            }
        }

        /// <summary>Тот же радиальный градиент, но спрайтом для интерфейса.</summary>
        public static Sprite RadialSprite
        {
            get
            {
                if (radialSprite == null)
                {
                    radialSprite = Sprite.Create(Radial, new Rect(0f, 0f, Radial.width, Radial.height),
                        new Vector2(0.5f, 0.5f), 100f);
                    radialSprite.name = "flr_soft_radial";
                }
                return radialSprite;
            }
        }

        static Texture2D BuildRadial(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "flr_soft_radial";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size * 2f - 1f;

                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.7f);

                    // Белый цвет: оттенок задаёт материал.
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        static Texture2D BuildFade(float direction)
        {
            const int Width = 64;
            const int Height = 4;

            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.name = direction > 0f ? "flr_soft_fade_left" : "flr_soft_fade_right";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            var pixels = new Color32[Width * Height];

            for (int x = 0; x < Width; x++)
            {
                float t = (x + 0.5f) / Width;
                float k = direction > 0f ? 1f - t : t;
                float a = Mathf.SmoothStep(0f, 1f, k);

                for (int y = 0; y < Height; y++)
                {
                    pixels[y * Width + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }
    }
}
