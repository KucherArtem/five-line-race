using System.Collections.Generic;
using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Внешний вид машинок, фур, отбойников и монет — плоские фигуры, вид сверху.
    /// Машинка «смотрит» вверх (по +Y).
    /// </summary>
    public static class G2Visuals
    {
        public static GameObject CreatePlayer(Transform parent)
        {
            return CreatePlayer(parent, G2Cars.All[0]);
        }

        public static GameObject CreatePlayer(Transform parent, CarSkin skin)
        {
            var parts = G2VehicleArt.Build(skin, G2Cosmetics.BodyFor(skin), G2Cosmetics.RimColor,
                G2Cosmetics.AccentFor(skin));
            return CreateParts(parent, "PlayerCarVisual", parts);
        }

        public static GameObject CreateTrafficCar(Transform parent, Color body)
        {
            return CreateParts(parent, "TrafficCarVisual", G2VehicleArt.BuildCivilian(body));
        }

        public static GameObject CreateTruck(Transform parent, Color cabColor)
        {
            return CreateParts(parent, "TruckVisual", G2VehicleArt.BuildCargoTruck(cabColor));
        }

        static GameObject CreateParts(Transform parent, string name, List<VehiclePart> parts)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            for (int i = 0; i < parts.Count; i++)
            {
                VehiclePart part = parts[i];
                G2Quad.Create(root.transform, "Part" + i, part.X, part.Y,
                    part.W, part.H, part.Color, -0.004f * i);
            }

            return root;
        }

        public static GameObject CreateBarrier(Transform parent)
        {
            var root = new GameObject("BarrierVisual");
            root.transform.SetParent(parent, false);

            // Тень и опоры.
            G2Quad.Create(root.transform, "Shadow", 0.05f, -0.36f, 1.72f, 0.2f,
                new Color(0.05f, 0.055f, 0.1f), 0.03f);
            G2Quad.Create(root.transform, "LegL", -0.62f, -0.12f, 0.1f, 0.5f,
                new Color(0.16f, 0.17f, 0.22f), 0.02f);
            G2Quad.Create(root.transform, "LegR", 0.62f, -0.12f, 0.1f, 0.5f,
                new Color(0.16f, 0.17f, 0.22f), 0.02f);

            G2Quad.Create(root.transform, "Base", 0f, -0.32f, 1.6f, 0.14f, new Color(0.3f, 0.32f, 0.38f), 0.01f);
            G2Quad.Create(root.transform, "Board", 0f, 0f, 1.46f, 0.5f, new Color(1f, 0.45f, 0.08f), 0f);
            G2Quad.Create(root.transform, "TrimTop", 0f, 0.27f, 1.5f, 0.045f, new Color(0.12f, 0.13f, 0.17f), -0.005f);
            G2Quad.Create(root.transform, "TrimBottom", 0f, -0.27f, 1.5f, 0.045f, new Color(0.12f, 0.13f, 0.17f), -0.005f);

            for (int i = 0; i < 4; i++)
            {
                G2Quad.Create(root.transform, "Stripe", -0.54f + i * 0.36f, 0f, 0.2f, 0.42f,
                    new Color(1f, 0.85f, 0.2f), -0.01f);
            }

            G2Quad.Create(root.transform, "LampBaseL", -0.66f, 0.38f, 0.18f, 0.18f,
                new Color(0.16f, 0.17f, 0.22f), -0.008f);
            G2Quad.Create(root.transform, "LampBaseR", 0.66f, 0.38f, 0.18f, 0.18f,
                new Color(0.16f, 0.17f, 0.22f), -0.008f);
            G2Quad.Create(root.transform, "LampL", -0.66f, 0.38f, 0.12f, 0.12f, new Color(1f, 0.7f, 0.15f), -0.01f);
            G2Quad.Create(root.transform, "LampR", 0.66f, 0.38f, 0.12f, 0.12f, new Color(1f, 0.7f, 0.15f), -0.01f);

            return root;
        }

        public static GameObject CreateCoin(Transform parent)
        {
            var root = new GameObject("CoinVisual");
            root.transform.SetParent(parent, false);

            G2Quad.CreateRotated(root.transform, "CoinEdge", 0f, 0f, 0.6f, 45f,
                new Color(0.32f, 0.22f, 0.05f), 0.01f);
            G2Quad.CreateRotated(root.transform, "Coin", 0f, 0f, 0.52f, 45f, G2.Gold, 0f);
            G2Quad.CreateRotated(root.transform, "CoinInner", 0f, 0f, 0.26f, 45f, G2.GoldLight, -0.01f);
            G2Quad.CreateRotated(root.transform, "CoinShine", -0.11f, 0.11f, 0.08f, 45f,
                new Color(1f, 0.98f, 0.8f), -0.02f);

            return root;
        }

        /// <summary>
        /// Заранее готовит обе текстуры люков, чтобы во время заезда
        /// не было паузы на их рисование.
        /// </summary>
        public static void WarmupManholes()
        {
            G2ManholeArt.GetTexture(false);
            G2ManholeArt.GetTexture(true);
        }

        /// <summary>Круглая крышка люка: стальной рант, цветное кольцо и стрелка.</summary>
        public static GameObject CreateManhole(Transform parent, bool faster)
        {
            var root = new GameObject("ManholeVisual");
            root.transform.SetParent(parent, false);

            var lid = G2Quad.CreateCircle(root.transform, "Lid", 0f, 0f, 1.1f, 48,
                Color.white, 0f);
            lid.GetComponent<Renderer>().sharedMaterial = G2ManholeArt.GetMaterial(faster);

            return root;
        }
    }
}
