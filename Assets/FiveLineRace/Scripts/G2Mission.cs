using UnityEngine;

namespace FiveLineRace
{
    /// <summary>Цель заезда: три миссии, которые дают монеты при выполнении.</summary>
    public enum MissionKind
    {
        Coins,
        Distance,
        Ability,
        Risk,
        Pickups
    }

    public class Mission
    {
        public MissionKind kind;
        public int target;
        public int reward;
        public bool done;
    }

    /// <summary>Пул миссий и их тексты. Три разные цели на каждый заезд.</summary>
    public static class G2Mission
    {
        static readonly MissionKind[] All =
        {
            MissionKind.Coins,
            MissionKind.Distance,
            MissionKind.Ability,
            MissionKind.Risk,
            MissionKind.Pickups
        };

        public static Mission[] Create(System.Random rng)
        {
            var pool = new MissionKind[All.Length];
            System.Array.Copy(All, pool, All.Length);

            for (int i = 0; i < pool.Length; i++)
            {
                int j = rng.Next(i, pool.Length);
                MissionKind tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }

            var result = new Mission[3];
            for (int i = 0; i < result.Length; i++) result[i] = Make(pool[i], rng);
            return result;
        }

        static Mission Make(MissionKind kind, System.Random rng)
        {
            int target;
            switch (kind)
            {
                case MissionKind.Coins:
                    target = 15 + rng.Next(0, 3) * 5;
                    break;
                case MissionKind.Distance:
                    target = 800 + rng.Next(0, 3) * 400;
                    break;
                case MissionKind.Ability:
                    target = 2 + rng.Next(0, 3);
                    break;
                case MissionKind.Risk:
                    target = 6 + rng.Next(0, 3) * 2;
                    break;
                default:
                    target = 2 + rng.Next(0, 3);
                    break;
            }

            return new Mission
            {
                kind = kind,
                target = target,
                reward = 15 + rng.Next(0, 3) * 5
            };
        }

        public static string Text(Mission mission, int progress)
        {
            int value = Mathf.Clamp(progress, 0, mission.target);

            switch (mission.kind)
            {
                case MissionKind.Coins:
                    return "МОНЕТЫ " + value + "/" + mission.target;
                case MissionKind.Distance:
                    return "ДИСТАНЦИЯ " + value + "/" + mission.target + " М";
                case MissionKind.Ability:
                    return "СПЕЦ " + value + "/" + mission.target;
                case MissionKind.Risk:
                    return "РИСК " + value + "/" + mission.target;
                default:
                    return "БОНУСЫ " + value + "/" + mission.target;
            }
        }
    }
}
