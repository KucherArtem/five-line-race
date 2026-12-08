using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Накопленные монеты: они не сгорают после заезда и тратятся
    /// на косметику в гараже.
    /// </summary>
    public static class G2Wallet
    {
        const string Key = "FiveLineRace.Wallet";

        public static int Coins
        {
            get { return Mathf.Max(0, PlayerPrefs.GetInt(Key, 0)); }
        }

        public static void Add(int amount)
        {
            if (amount <= 0) return;

            // Без Save на каждую монету: запись на диск делает Flush() в конце заезда.
            PlayerPrefs.SetInt(Key, Coins + amount);
        }

        /// <summary>Сохраняет накопленные монеты на диск.</summary>
        public static void Flush()
        {
            PlayerPrefs.Save();
        }

        public static bool Spend(int price)
        {
            if (price <= 0) return true;

            int coins = Coins;
            if (coins < price) return false;

            PlayerPrefs.SetInt(Key, coins - price);
            PlayerPrefs.Save();
            return true;
        }
    }
}
