using UnityEngine;

namespace FiveLineRace
{
    /// <summary>Бонус, который лежит прямо на дороге и подбирается машиной.</summary>
    public enum PickupKind
    {
        Repair,
        Boost,
        Shield,
        Chest
    }

    /// <summary>Каталог дорожных бонусов: цвета, длительность и выбор по весам.</summary>
    public static class G2Pickup
    {
        public const float BoostTime = 1.8f;
        public const float BoostMul = 1.25f;
        public const float ShieldTime = 3f;
        public const int ChestCoins = 5;

        public static string Name(PickupKind kind)
        {
            switch (kind)
            {
                case PickupKind.Repair: return "РЕМОНТ";
                case PickupKind.Boost: return "БУСТЕР";
                case PickupKind.Shield: return "ЩИТ";
                case PickupKind.Chest: return "СУНДУК";
                default: return "БОНУС";
            }
        }

        public static Color Color(PickupKind kind)
        {
            switch (kind)
            {
                case PickupKind.Repair: return new Color(0.36f, 1f, 0.55f);
                case PickupKind.Boost: return new Color(0.2f, 0.9f, 1f);
                case PickupKind.Shield: return new Color(0.42f, 0.68f, 1f);
                case PickupKind.Chest: return new Color(1f, 0.78f, 0.2f);
                default: return UnityEngine.Color.white;
            }
        }

        /// <summary>Ремонт выпадает чаще остальных: жизнь всегда нужна.</summary>
        public static PickupKind Roll(System.Random rng)
        {
            int roll = rng.Next(100);
            if (roll < 30) return PickupKind.Repair;
            if (roll < 58) return PickupKind.Boost;
            if (roll < 82) return PickupKind.Shield;
            return PickupKind.Chest;
        }
    }

    /// <summary>Метка бонуса на дороге: тип нужен менеджеру при сборе.</summary>
    public class Pickup2D : MonoBehaviour
    {
        public PickupKind kind;
    }
}
