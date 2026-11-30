using System.Text;
using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Ник игрока: хранится в PlayerPrefs и подставляется в новые заезды
    /// таблицы рекордов.
    /// </summary>
    public static class G2Nick
    {
        const string Key = "FiveLineRace.Nickname";

        public const int MaxLength = 12;
        public const string Default = "ИГРОК";

        /// <summary>Текущий ник; если ничего не сохранено — «ИГРОК».</summary>
        public static string Value
        {
            get
            {
                string value = Normalize(PlayerPrefs.GetString(Key, Default));
                return value.Length > 0 ? value : Default;
            }
        }

        public static void Save(string raw)
        {
            string value = Normalize(raw);
            if (value.Length == 0) value = Default;

            PlayerPrefs.SetString(Key, value);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Оставляет буквы, цифры, пробел, дефис, точку и подчёркивание,
        /// приводит к верхнему регистру и обрезает до 12 символов.
        /// </summary>
        public static string Filter(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;

            var builder = new StringBuilder(MaxLength);
            for (int i = 0; i < raw.Length && builder.Length < MaxLength; i++)
            {
                char c = raw[i];

                if (c == '\n' || c == '\r' || c == '\t') c = ' ';
                if (!IsAllowed(c)) continue;

                // Не начинаем с пробела и не ставим два подряд.
                if (c == ' ' && (builder.Length == 0 || builder[builder.Length - 1] == ' ')) continue;

                builder.Append(char.ToUpperInvariant(c));
            }

            return builder.ToString();
        }

        static string Normalize(string raw)
        {
            string filtered = Filter(raw).Trim();
            if (filtered.Length > MaxLength) filtered = filtered.Substring(0, MaxLength);
            return filtered;
        }

        static bool IsAllowed(char c)
        {
            if (char.IsLetterOrDigit(c)) return true;
            return c == ' ' || c == '-' || c == '_' || c == '.';
        }
    }
}
