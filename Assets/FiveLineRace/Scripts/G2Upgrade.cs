using UnityEngine;

namespace FiveLineRace
{
    /// <summary>Усиление, которое игрок выбирает из трёх карточек по ходу заезда.</summary>
    public enum UpgradeKind
    {
        Magnet,
        ExtraLife,
        FastCooldown,
        Invulnerable,
        DoubleScore
    }

    /// <summary>Каталог усилений: названия, подсказки и длительность.</summary>
    public static class G2Upgrade
    {
        public const float ChoiceTime = 10f;
        public const float DistanceStep = 600f;

        public static readonly UpgradeKind[] All =
        {
            UpgradeKind.Magnet,
            UpgradeKind.ExtraLife,
            UpgradeKind.FastCooldown,
            UpgradeKind.Invulnerable,
            UpgradeKind.DoubleScore
        };

        public static string Name(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Magnet: return "МАГНИТ";
                case UpgradeKind.ExtraLife: return "+1 ЖИЗНЬ";
                case UpgradeKind.FastCooldown: return "БЫСТРЫЙ СПЕЦ";
                case UpgradeKind.Invulnerable: return "НЕУЯЗВИМОСТЬ";
                case UpgradeKind.DoubleScore: return "ДВОЙНЫЕ ОЧКИ";
                default: return "БОНУС";
            }
        }

        public static string Hint(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Magnet: return "ПРИТЯГИВАЕТ МОНЕТЫ 10 С";
                case UpgradeKind.ExtraLife: return "СРАЗУ ЕЩЁ ОДНО КОЛЕСО";
                case UpgradeKind.FastCooldown: return "ПЕРЕЗАРЯДКА СПЕЦА ×3 НА 10 С";
                case UpgradeKind.Invulnerable: return "ЩИТ ОТ УДАРОВ НА 3 С";
                case UpgradeKind.DoubleScore: return "ОЧКИ ЗА РИСК ×2 НА 10 С";
                default: return string.Empty;
            }
        }

        public static string ShortName(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Magnet: return "МАГНИТ";
                case UpgradeKind.ExtraLife: return "+ЖИЗНЬ";
                case UpgradeKind.FastCooldown: return "СПЕЦ ×3";
                case UpgradeKind.Invulnerable: return "ЩИТ";
                case UpgradeKind.DoubleScore: return "×2 ОЧКИ";
                default: return string.Empty;
            }
        }

        public static Color Color(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Magnet: return new Color(1f, 0.78f, 0.2f);
                case UpgradeKind.ExtraLife: return new Color(0.42f, 0.96f, 0.52f);
                case UpgradeKind.FastCooldown: return new Color(0.2f, 0.9f, 1f);
                case UpgradeKind.Invulnerable: return new Color(0.38f, 0.72f, 1f);
                case UpgradeKind.DoubleScore: return new Color(1f, 0.35f, 0.72f);
                default: return UnityEngine.Color.white;
            }
        }

        public static float Duration(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Magnet: return 10f;
                case UpgradeKind.FastCooldown: return 10f;
                case UpgradeKind.Invulnerable: return 3f;
                case UpgradeKind.DoubleScore: return 10f;
                default: return 0f;
            }
        }

        /// <summary>Три разных карточки из пяти. Одинаковый сид даёт одинаковый выбор.</summary>
        public static UpgradeKind[] Offer(System.Random rng)
        {
            var pool = new UpgradeKind[All.Length];
            System.Array.Copy(All, pool, All.Length);

            for (int i = 0; i < pool.Length; i++)
            {
                int j = rng.Next(i, pool.Length);
                UpgradeKind tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }

            return new[] { pool[0], pool[1], pool[2] };
        }
    }
}
