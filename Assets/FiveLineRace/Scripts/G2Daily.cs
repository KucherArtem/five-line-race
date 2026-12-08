using System;
using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Ежедневный заезд: один и тот же сид трассы у всех игроков,
    /// одна попытка в сутки и отдельный рекорд дня.
    /// </summary>
    public static class G2Daily
    {
        const string Key = "FiveLineRace.Daily";

        [Serializable]
        class Snapshot
        {
            public string date;
            public int seed;
            public bool played;
            public int score;
            public int distance;
            public int coins;
        }

        static Snapshot cache;

        public static string Today
        {
            get { return DateTime.Now.ToString("yyyyMMdd"); }
        }

        static Snapshot Data
        {
            get
            {
                if (cache == null) cache = Load();
                if (cache.date != Today) cache = NewForToday();
                return cache;
            }
        }

        static Snapshot Load()
        {
            string json = PlayerPrefs.GetString(Key, string.Empty);

            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    Snapshot snapshot = JsonUtility.FromJson<Snapshot>(json);
                    if (snapshot != null && !string.IsNullOrEmpty(snapshot.date))
                    {
                        return snapshot;
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[FiveLineRace] Не читается заезд дня: " + e.Message);
                }
            }

            return NewForToday();
        }

        static Snapshot NewForToday()
        {
            var snapshot = new Snapshot
            {
                date = Today,
                seed = SeedFor(Today),
                played = false
            };

            Save(snapshot);
            return snapshot;
        }

        static void Save(Snapshot snapshot)
        {
            cache = snapshot;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(snapshot));
            PlayerPrefs.Save();
        }

        /// <summary>Одинаковый сид для одной и той же даты на всех устройствах.</summary>
        static int SeedFor(string date)
        {
            unchecked
            {
                uint hash = 2166136261u;
                for (int i = 0; i < date.Length; i++)
                {
                    hash ^= date[i];
                    hash *= 16777619u;
                }
                return (int)(hash & 0x7FFFFFFFu);
            }
        }

        public static int Seed { get { return Data.seed; } }
        public static bool PlayedToday { get { return Data.played; } }
        public static int Score { get { return Data.score; } }
        public static int Distance { get { return Data.distance; } }
        public static int Coins { get { return Data.coins; } }

        /// <summary>Записывает единственную попытку дня. Повторные вызовы игнорируются.</summary>
        public static void Submit(int score, int distance, int coins)
        {
            Snapshot snapshot = Data;
            if (snapshot.played) return;

            snapshot.played = true;
            snapshot.score = Mathf.Max(0, score);
            snapshot.distance = Mathf.Max(0, distance);
            snapshot.coins = Mathf.Max(0, coins);
            Save(snapshot);
        }

        public static string ButtonLabel()
        {
            Snapshot snapshot = Data;
            if (!snapshot.played) return "ЕЖЕДНЕВНЫЙ ЗАЕЗД";
            return "ЗАЕЗД ДНЯ: " + snapshot.distance + " М";
        }

        public static string MenuHint()
        {
            Snapshot snapshot = Data;
            if (!snapshot.played) return "ОДНА ПОПЫТКА · ОБЩАЯ ТРАССА ДЛЯ ВСЕХ";
            return "ПОПЫТКА ИСПОЛЬЗОВАНА · СЛЕДУЮЩАЯ ЗАВТРА";
        }
    }
}
