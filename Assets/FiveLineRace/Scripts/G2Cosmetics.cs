using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Косметика за монеты: цвет кузова и цвет дисков. Покупки и выбор
    /// хранятся в PlayerPrefs, поэтому переживают перезапуск игры.
    /// </summary>
    public static class G2Cosmetics
    {
        const string PaintKey = "FiveLineRace.Paint";
        const string RimKey = "FiveLineRace.Rim";
        const string OwnPaintKey = "FiveLineRace.PaintOwn.";
        const string OwnRimKey = "FiveLineRace.RimOwn.";

        public static readonly string[] PaintNames =
        {
            "ЗАВОДСКАЯ", "ЖЕМЧУГ", "НЕОН", "ЗОЛОТО", "МАГЕНТА",
            "КИСЛОТА", "ФИОЛЕТ", "УГОЛЬ", "ОРАНЖ", "МЯТА"
        };

        public static readonly Color[] PaintColors =
        {
            new Color(1f, 0.33f, 0.12f),
            new Color(0.96f, 0.97f, 1f),
            new Color(0.10f, 0.88f, 1f),
            new Color(1f, 0.74f, 0.16f),
            new Color(1f, 0.16f, 0.56f),
            new Color(0.42f, 0.95f, 0.35f),
            new Color(0.62f, 0.32f, 1f),
            new Color(0.10f, 0.11f, 0.15f),
            new Color(1f, 0.36f, 0.08f),
            new Color(0.25f, 1f, 0.72f)
        };

        public static readonly int[] PaintPrices =
        {
            0, 0, 140, 220, 320, 420, 560, 700, 850, 1000
        };

        public static readonly string[] RimNames =
        {
            "СТАЛЬ", "ЗОЛОТО", "НЕОН", "БЕЛЫЙ", "АЛЫЙ", "УГОЛЬ"
        };

        public static readonly Color[] RimColors =
        {
            new Color(0.82f, 0.86f, 0.92f),
            new Color(1f, 0.78f, 0.2f),
            new Color(0.13f, 0.94f, 1f),
            new Color(0.96f, 0.98f, 1f),
            new Color(1f, 0.22f, 0.28f),
            new Color(0.14f, 0.14f, 0.18f)
        };

        public static readonly int[] RimPrices =
        {
            0, 160, 240, 320, 420, 520
        };

        public static int PaintCount { get { return PaintColors.Length; } }
        public static int RimCount { get { return RimColors.Length; } }

        static int Clamp(int value, int count)
        {
            return value < 0 || value >= count ? 0 : value;
        }

        public static int SelectedPaint
        {
            get { return Clamp(PlayerPrefs.GetInt(PaintKey, 0), PaintCount); }
            set
            {
                PlayerPrefs.SetInt(PaintKey, Clamp(value, PaintCount));
                PlayerPrefs.Save();
            }
        }

        public static int SelectedRim
        {
            get { return Clamp(PlayerPrefs.GetInt(RimKey, 0), RimCount); }
            set
            {
                PlayerPrefs.SetInt(RimKey, Clamp(value, RimCount));
                PlayerPrefs.Save();
            }
        }

        public static bool PaintOwned(int index)
        {
            if (index == 0) return true;
            return PlayerPrefs.GetInt(OwnPaintKey + index, 0) != 0;
        }

        public static bool RimOwned(int index)
        {
            if (index == 0) return true;
            return PlayerPrefs.GetInt(OwnRimKey + index, 0) != 0;
        }

        public static bool BuyPaint(int index)
        {
            if (index < 0 || index >= PaintCount) return false;
            if (PaintOwned(index)) return true;
            if (!G2Wallet.Spend(PaintPrices[index])) return false;

            PlayerPrefs.SetInt(OwnPaintKey + index, 1);
            PlayerPrefs.Save();
            return true;
        }

        public static bool BuyRim(int index)
        {
            if (index < 0 || index >= RimCount) return false;
            if (RimOwned(index)) return true;
            if (!G2Wallet.Spend(RimPrices[index])) return false;

            PlayerPrefs.SetInt(OwnRimKey + index, 1);
            PlayerPrefs.Save();
            return true;
        }

        public static Color BodyFor(CarSkin skin)
        {
            int index = SelectedPaint;
            return index == 0 ? skin.Body : PaintColors[index];
        }

        public static Color RimColor
        {
            get { return RimColors[SelectedRim]; }
        }
    }
}
