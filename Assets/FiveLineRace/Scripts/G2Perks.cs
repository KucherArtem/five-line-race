using UnityEngine;

namespace FiveLineRace
{
    /// <summary>Постоянные улучшения, которые покупаются монетами в гараже.</summary>
    public enum PerkKind
    {
        Repair = 0,
        Shield = 1,
        Coins = 2
    }

    /// <summary>
    /// Три улучшения по три уровня. В отличие от усилений внутри заезда,
    /// покупки постоянные: они хранятся в PlayerPrefs и действуют
    /// во всех режимах с первого метра.
    /// </summary>
    public static class G2Perks
    {
        public const int MaxLevel = 3;

        static readonly string[] Keys =
        {
            "FiveLineRace.Perk.Repair",
            "FiveLineRace.Perk.Shield",
            "FiveLineRace.Perk.Coins"
        };

        public static readonly string[] Names =
        {
            "РЕМОНТ",
            "БРОНЯ",
            "МОНЕТЫ"
        };

        public static readonly string[] Descriptions =
        {
            "ЖИЗНЬ ВОЗВРАЩАЕТСЯ ЧАЩЕ",
            "ЩИТ СРАЗУ НА СТАРТЕ",
            "БОЛЬШЕ МОНЕТ С ДОРОГИ"
        };

        // Цены за следующий уровень: первый, второй, третий.
        public static readonly int[][] Prices =
        {
            new[] { 250, 550, 1000 },
            new[] { 350, 700, 1200 },
            new[] { 300, 650, 1100 }
        };

        public static int Level(PerkKind kind)
        {
            return Mathf.Clamp(PlayerPrefs.GetInt(Keys[(int)kind], 0), 0, MaxLevel);
        }

        public static bool Maxed(PerkKind kind)
        {
            return Level(kind) >= MaxLevel;
        }

        /// <summary>Цена следующего уровня; 0, когда улучшение прокачано полностью.</summary>
        public static int Price(PerkKind kind)
        {
            int level = Level(kind);
            return level >= MaxLevel ? 0 : Prices[(int)kind][level];
        }

        public static bool Buy(PerkKind kind)
        {
            if (Maxed(kind)) return true;
            if (!G2Wallet.Spend(Price(kind))) return false;

            PlayerPrefs.SetInt(Keys[(int)kind], Level(kind) + 1);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>Через сколько метров возвращается жизнь (с учётом режима — отдельно).</summary>
        public static float LifeRegenMeters
        {
            get { return G2.LifeEveryMeters - 60f * Level(PerkKind.Repair); }
        }

        /// <summary>Сколько секунд неуязвимости даётся сразу на старте.</summary>
        public static float StartShield
        {
            get { return 2f * Level(PerkKind.Shield); }
        }

        /// <summary>Доля дополнительных монет с дороги: 0 … 0,3.</summary>
        public static float CoinBonus
        {
            get { return 0.1f * Level(PerkKind.Coins); }
        }

        /// <summary>Сколько монет даёт сундук с учётом прокачки.</summary>
        public static int ChestCoins
        {
            get
            {
                return G2Pickup.ChestCoins +
                       Mathf.FloorToInt(G2Pickup.ChestCoins * CoinBonus);
            }
        }

        /// <summary>Короткая подпись эффекта: что есть сейчас и что даст следующий уровень.</summary>
        public static string EffectText(PerkKind kind)
        {
            int level = Level(kind);
            bool maxed = level >= MaxLevel;

            switch (kind)
            {
                case PerkKind.Repair:
                    return maxed
                        ? "ЖИЗНЬ ЧЕРЕЗ " + Mathf.RoundToInt(LifeRegenMeters) + " М · МАКС"
                        : "ЖИЗНЬ ЧЕРЕЗ " + Mathf.RoundToInt(LifeRegenMeters) + " → " +
                          Mathf.RoundToInt(LifeRegenMeters - 60f) + " М";

                case PerkKind.Shield:
                    return maxed
                        ? "ЩИТ НА СТАРТЕ " + Mathf.RoundToInt(StartShield) + " С · МАКС"
                        : "ЩИТ НА СТАРТЕ " + Mathf.RoundToInt(StartShield) + " → " +
                          Mathf.RoundToInt(StartShield + 2f) + " С";

                default:
                    return maxed
                        ? "МОНЕТЫ +" + Mathf.RoundToInt(CoinBonus * 100f) + "% · МАКС"
                        : "МОНЕТЫ +" + Mathf.RoundToInt(CoinBonus * 100f) + "% → +" +
                          Mathf.RoundToInt((CoinBonus + 0.1f) * 100f) + "%";
            }
        }
    }
}
