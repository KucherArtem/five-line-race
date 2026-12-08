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
            "КИСЛОТА", "ФИОЛЕТ", "УГОЛЬ", "ЛАЗУРЬ", "МЯТА"
        };

        // Кузов + контрастный акцент (полоса, крыша, крылья). Акцент не даёт
        // светлым краскам растворяться на светлых машинах и наоборот.
        public static readonly Color[] PaintColors =
        {
            new Color(1f, 0.33f, 0.12f),
            new Color(0.97f, 0.96f, 0.93f),
            new Color(0.05f, 0.90f, 1f),
            new Color(1f, 0.78f, 0.10f),
            new Color(1f, 0.10f, 0.52f),
            new Color(0.72f, 1f, 0.12f),
            new Color(0.56f, 0.20f, 1f),
            new Color(0.13f, 0.14f, 0.19f),
            new Color(0.10f, 0.42f, 1f),
            new Color(0.10f, 1f, 0.68f)
        };

        public static readonly Color[] PaintAccents =
        {
            new Color(0.16f, 0.17f, 0.22f),
            new Color(0.16f, 0.17f, 0.22f),
            new Color(0.02f, 0.14f, 0.26f),
            new Color(0.22f, 0.12f, 0.01f),
            new Color(0.20f, 0.01f, 0.08f),
            new Color(0.09f, 0.18f, 0.01f),
            new Color(0.95f, 0.92f, 1f),
            new Color(0.85f, 0.89f, 0.97f),
            new Color(0.90f, 0.95f, 1f),
            new Color(0.01f, 0.18f, 0.11f)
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

        /// <summary>Контрастный акцент для выбранной краски.</summary>
        public static Color AccentFor(CarSkin skin)
        {
            int index = SelectedPaint;
            return index == 0 ? FactoryAccent(skin) : PaintAccents[index];
        }

        /// <summary>Акцент конкретной краски — для образцов в палитре.</summary>
        public static Color AccentForPaint(int index, CarSkin skin)
        {
            return index == 0 ? FactoryAccent(skin) : PaintAccents[index];
        }

        /// <summary>Заводской второй тон, чтобы машина без покраски не менялась.</summary>
        public static Color FactoryAccent(CarSkin skin)
        {
            switch (skin.Kind)
            {
                case VehicleKind.Ferrari:
                case VehicleKind.Formula:
                    return new Color(0.95f, 0.97f, 1f);
                case VehicleKind.Quad:
                    return G2.Darken(skin.Body, 0.82f);
                case VehicleKind.Motorcycle:
                    return G2.Darken(skin.Body, 0.85f);
                default:
                    return G2.Darken(skin.Body, 0.62f);
            }
        }

        public static Color RimColor
        {
            get { return RimColors[SelectedRim]; }
        }
    }
}
