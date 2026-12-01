using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Тип управления машиной: свайпы, наклон телефона или экранные кнопки.
    /// Выбор хранится в PlayerPrefs.
    /// </summary>
    public static class G2Controls
    {
        public enum ControlMode
        {
            Swipe = 0,
            Tilt = 1,
            Buttons = 2
        }

        const string Key = "FiveLineRace.Control";

        static int cached = -1;

        public static ControlMode Mode
        {
            get
            {
                if (cached < 0)
                {
                    cached = Mathf.Clamp(PlayerPrefs.GetInt(Key, (int)ControlMode.Swipe), 0, 2);
                }

                return (ControlMode)cached;
            }
            set
            {
                cached = Mathf.Clamp((int)value, 0, 2);
                PlayerPrefs.SetInt(Key, cached);
                PlayerPrefs.Save();
                Input2D.ResetTilt();
            }
        }

        public static string Name(ControlMode mode)
        {
            switch (mode)
            {
                case ControlMode.Tilt: return "НАКЛОН";
                case ControlMode.Buttons: return "КНОПКИ";
                default: return "СВАЙП";
            }
        }

        public static string MenuHint(ControlMode mode)
        {
            switch (mode)
            {
                case ControlMode.Tilt: return "ПЯТЬ ПОЛОС · НАКЛОН ТЕЛЕФОНА";
                case ControlMode.Buttons: return "ПЯТЬ ПОЛОС · КНОПКИ ВНИЗУ";
                default: return "ПЯТЬ ПОЛОС · СВАЙП ВЛЕВО / ВПРАВО";
            }
        }
    }
}
