using UnityEngine;

namespace FiveLineRace
{
    /// <summary>Режим заезда, выбранный в главном меню.</summary>
    public enum RunMode
    {
        Classic = 0,
        Sprint = 1,
        Rush = 2
    }

    /// <summary>
    /// Настройки режимов: длина спринта, плотность трафика, стартовая скорость
    /// и личные рекорды режимов. Классика остаётся основным режимом:
    /// только она обновляет общий рекорд, таблицу рекордов и открывает машины.
    /// </summary>
    public static class G2Modes
    {
        const string Key = "FiveLineRace.Mode";
        const string SprintBestKey = "FiveLineRace.SprintBest";   // сотые секунды
        const string RushBestKey = "FiveLineRace.RushBest";       // очки

        public const int SprintGoal = 1000;
        public const float RushSpawnScale = 0.7f;
        public const float RushStartSpeed = 1.15f;
        public const float RushLifeScale = 1.6f;
        public const float SprintStartSpeed = 1.3f;

        static RunMode? selected;

        public static RunMode Selected
        {
            get
            {
                if (!selected.HasValue)
                {
                    int value = Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, 2);
                    selected = (RunMode)value;
                }

                return selected.Value;
            }
        }

        public static void Select(RunMode mode)
        {
            selected = mode;
            PlayerPrefs.SetInt(Key, (int)mode);
            PlayerPrefs.Save();
        }

        public static string Name(RunMode mode)
        {
            switch (mode)
            {
                case RunMode.Sprint: return "СПРИНТ";
                case RunMode.Rush: return "НАТИСК";
                default: return "КЛАССИКА";
            }
        }

        /// <summary>Строка-подсказка под переключателем режимов в меню.</summary>
        public static string Hint(RunMode mode)
        {
            switch (mode)
            {
                case RunMode.Sprint:
                    return SprintBestHundredths > 0
                        ? "1000 М НА ВРЕМЯ · ЛУЧШЕЕ " + FormatTime(SprintBestSeconds)
                        : "1000 М НА ВРЕМЯ · ФИНИШ ПО ДИСТАНЦИИ";
                case RunMode.Rush:
                    return RushBest > 0
                        ? "ПЛОТНЫЙ ТРАФИК · РЕКОРД " + RushBest + " ОЧК."
                        : "ПЛОТНЫЙ ТРАФИК · МЕНЬШЕ ЖИЗНЕЙ";
                default:
                    return "ТРАССА БЕЗ КОНЦА · РЕКОРД В ОЧКАХ";
            }
        }

        public static string StartHint(RunMode mode)
        {
            switch (mode)
            {
                case RunMode.Sprint: return "1000 М НА ВРЕМЯ · НАЖМИТЕ";
                case RunMode.Rush: return "ПЛОТНЫЙ ТРАФИК · НАЖМИТЕ";
                default: return "НАЖМИТЕ, ЧТОБЫ НАЧАТЬ";
            }
        }

        /// <summary>Во сколько раз чаще выезжают ряды препятствий.</summary>
        public static float SpawnScale(RunMode mode)
        {
            return mode == RunMode.Rush ? RushSpawnScale : 1f;
        }

        /// <summary>Множитель стартовой скорости: спринт и натиск бодрее с места.</summary>
        public static float StartSpeedMul(RunMode mode)
        {
            switch (mode)
            {
                case RunMode.Sprint: return SprintStartSpeed;
                case RunMode.Rush: return RushStartSpeed;
                default: return 1f;
            }
        }

        /// <summary>Множитель дистанции до следующей жизни.</summary>
        public static float LifeScale(RunMode mode)
        {
            return mode == RunMode.Rush ? RushLifeScale : 1f;
        }

        public static int SprintBestHundredths
        {
            get { return PlayerPrefs.GetInt(SprintBestKey, 0); }
        }

        public static float SprintBestSeconds
        {
            get { return SprintBestHundredths / 100f; }
        }

        public static int RushBest
        {
            get { return PlayerPrefs.GetInt(RushBestKey, 0); }
        }

        /// <summary>Записывает время спринта. true — если это новый личный рекорд.</summary>
        public static bool SubmitSprint(float seconds)
        {
            int hundredths = Mathf.Max(1, Mathf.RoundToInt(seconds * 100f));
            int best = SprintBestHundredths;

            if (best > 0 && hundredths >= best) return false;

            PlayerPrefs.SetInt(SprintBestKey, hundredths);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>Записывает лучший счёт «НАТИСКА».</summary>
        public static bool SubmitRush(int score)
        {
            if (score <= RushBest) return false;

            PlayerPrefs.SetInt(RushBestKey, score);
            PlayerPrefs.Save();
            return true;
        }

        public static string FormatTime(float seconds)
        {
            if (seconds <= 0f) return "—";

            string text = seconds.ToString("0.0");
            return text.Replace('.', ',') + " С";
        }
    }
}
