using UnityEngine;

namespace FiveLineRace
{
    /// <summary>Специальная способность машины. У одной машины — ровно одна.</summary>
    public enum AbilityKind
    {
        None,
        Siren,
        Nitro,
        Jump,
        Split,
        SlowMo,
        Shield,
        Ram
    }

    /// <summary>
    /// Согласованные параметры способностей: длительность, кулдаун, название
    /// и цвет для кнопки «СПЕЦ». Кулдаун отсчитывается только во время заезда.
    /// </summary>
    public static class G2Ability
    {
        /// <summary>Множитель времени для «ЗАМЕДЛЕНИЯ» формулы.</summary>
        public const float SlowScale = 0.45f;

        /// <summary>Прибавка скорости спорткара: 1.35 = +35%.</summary>
        public const float NitroBoost = 1.35f;

        public static AbilityKind Of(VehicleKind kind)
        {
            switch (kind)
            {
                case VehicleKind.Police: return AbilityKind.Siren;
                case VehicleKind.Ferrari: return AbilityKind.Nitro;
                case VehicleKind.Quad: return AbilityKind.Jump;
                case VehicleKind.Motorcycle: return AbilityKind.Split;
                case VehicleKind.Formula: return AbilityKind.SlowMo;
                case VehicleKind.TruckMedium: return AbilityKind.Shield;
                case VehicleKind.TruckLong: return AbilityKind.Ram;
                default: return AbilityKind.None;
            }
        }

        public static string Name(AbilityKind kind)
        {
            switch (kind)
            {
                case AbilityKind.Siren: return "МИГАЛКА";
                case AbilityKind.Nitro: return "НИТРО";
                case AbilityKind.Jump: return "ПРЫЖОК";
                case AbilityKind.Split: return "МЕЖДУРЯДЬЕ";
                case AbilityKind.SlowMo: return "ЗАМЕДЛЕНИЕ";
                case AbilityKind.Shield: return "БРОНЯ";
                case AbilityKind.Ram: return "ТАРАН";
                default: return "—";
            }
        }

        /// <summary>Короткая подсказка для меню и гаража.</summary>
        public static string Hint(AbilityKind kind)
        {
            switch (kind)
            {
                case AbilityKind.Siren: return "РАСЧИЩАЕТ ПОЛОСУ НА 2,5 С";
                case AbilityKind.Nitro: return "УСКОРЕНИЕ +35% НА 2 С";
                case AbilityKind.Jump: return "ПРЫЖОК ЧЕРЕЗ БАРЬЕРЫ И ЛЕГКОВУШКИ";
                case AbilityKind.Split: return "ЕДЕТ ПО РАЗДЕЛИТЕЛЮ 2 С";
                case AbilityKind.SlowMo: return "ЗАМЕДЛЯЕТ МИР ДО 45% НА 2 С";
                case AbilityKind.Shield: return "ДЕРЖИТ ОДИН УДАР";
                case AbilityKind.Ram: return "СНОСИТ ЛЕГКОВУШКИ И БАРЬЕРЫ";
                default: return "У ЭТОЙ МАШИНЫ НЕТ СПЕЦПРИЁМА";
            }
        }

        public static float Duration(AbilityKind kind)
        {
            switch (kind)
            {
                case AbilityKind.Siren: return 2.5f;
                case AbilityKind.Nitro: return 2f;
                case AbilityKind.Jump: return 0.9f;
                case AbilityKind.Split: return 2f;
                case AbilityKind.SlowMo: return 2f;
                case AbilityKind.Shield: return 8f;
                case AbilityKind.Ram: return 2.5f;
                default: return 0f;
            }
        }

        public static float Cooldown(AbilityKind kind)
        {
            switch (kind)
            {
                case AbilityKind.Siren: return 18f;
                case AbilityKind.Nitro: return 18f;
                case AbilityKind.Jump: return 10f;
                case AbilityKind.Split: return 10f;
                case AbilityKind.SlowMo: return 22f;
                case AbilityKind.Shield: return 25f;
                case AbilityKind.Ram: return 30f;
                default: return 0f;
            }
        }

        public static Color Color(AbilityKind kind)
        {
            switch (kind)
            {
                case AbilityKind.Siren: return new Color(1f, 0.35f, 0.45f);
                case AbilityKind.Nitro: return new Color(1f, 0.58f, 0.15f);
                case AbilityKind.Jump: return new Color(0.42f, 0.96f, 0.52f);
                case AbilityKind.Split: return new Color(1f, 0.82f, 0.25f);
                case AbilityKind.SlowMo: return new Color(0.2f, 0.9f, 1f);
                case AbilityKind.Shield: return new Color(0.38f, 0.72f, 1f);
                case AbilityKind.Ram: return new Color(1f, 0.28f, 0.34f);
                default: return new Color(0.55f, 0.62f, 0.75f);
            }
        }
    }
}
