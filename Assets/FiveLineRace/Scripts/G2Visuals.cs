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

        /// <summary>
        /// Полупрозрачный призрак лучшего заезда: тот же силуэт машины,
        /// но все детали подкрашены холодным неоном и пропускают фон.
        /// </summary>
        public static GameObject CreateGhost(Transform parent, CarSkin skin)        {
            var parts = G2VehicleArt.Build(skin, G2Cosmetics.BodyFor(skin), G2Cosmetics.RimColor,
                G2Cosmetics.AccentFor(skin));

            var root = new GameObject("GhostCarVisual");
            root.transform.SetParent(parent, false);

            Color tint = new Color(0.6f, 0.95f, 1f);

            for (int i = 0; i < parts.Count; i++)
            {
                VehiclePart part = parts[i];
                Color color = Color.Lerp(part.Color, tint, 0.78f);
                color.a = part.Soft ? 0.16f : 0.5f;

                if (part.Soft)
                {
                    G2Quad.CreateSoft(root.transform, "Part" + i, part.X, part.Y,
                        part.W, part.H, color, G2Soft.Radial, -0.004f * i);
                }
                else
                {
                    G2Quad.CreateSoft(root.transform, "Part" + i, part.X, part.Y,
                        part.W, part.H, color, null, -0.004f * i);
                }
            }

            G2Quad.CreateSoft(root.transform, "GhostGlow", 0f, 0f, 2.6f, 3.6f,
                new Color(0.3f, 0.85f, 1f, 0.14f), G2Soft.Radial, 0.12f);

            return root;
        }

        public static GameObject CreateTrafficCar(Transform parent, Color body)
        {
            return CreateTrafficCar(parent, body, TrafficBody.Sedan);
        }

        public static GameObject CreateTrafficCar(Transform parent, Color body, TrafficBody kind)
        {
            return CreateParts(parent, "TrafficCarVisual", G2VehicleArt.BuildCivilian(body, kind));
        }

        public static GameObject CreateTruck(Transform parent, Color cabColor)
        {
            return CreateTruck(parent, cabColor, G2.Cargo);
        }

        public static GameObject CreateTruck(Transform parent, Color cabColor, Color cargoColor)
        {
            return CreateParts(parent, "TruckVisual", G2VehicleArt.BuildCargoTruck(cabColor, cargoColor));
        }

        static GameObject CreateParts(Transform parent, string name, List<VehiclePart> parts)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            for (int i = 0; i < parts.Count; i++)
            {
                VehiclePart part = parts[i];

                if (part.Soft)
                {
                    G2Quad.CreateSoft(root.transform, "Part" + i, part.X, part.Y,
                        part.W, part.H, part.Color, G2Soft.Radial, -0.004f * i);
                }
                else
                {
                    G2Quad.Create(root.transform, "Part" + i, part.X, part.Y,
                        part.W, part.H, part.Color, -0.004f * i);
                }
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
            var lampL = G2Quad.Create(root.transform, "LampL", -0.66f, 0.38f, 0.12f, 0.12f,
                new Color(1f, 0.7f, 0.15f), -0.01f);
            var lampR = G2Quad.Create(root.transform, "LampR", 0.66f, 0.38f, 0.12f, 0.12f,
                new Color(1f, 0.7f, 0.15f), -0.01f);

            // Маячки мигают в противофазе, чтобы барьер замечали заранее.
            var blinkL = lampL.AddComponent<Blink2D>();
            blinkL.period = 0.9f;
            blinkL.duty = 0.55f;
            blinkL.phase = 0f;
            var blinkR = lampR.AddComponent<Blink2D>();
            blinkR.period = 0.9f;
            blinkR.duty = 0.55f;
            blinkR.phase = 0.5f;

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
        /// Дорожный бонус: мягкое свечение, тёмная подложка и крупная
        /// контрастная иконка, чтобы предмет читался на асфальте.
        /// </summary>
        public static GameObject CreatePickup(Transform parent, PickupKind kind)
        {
            var root = new GameObject("PickupVisual");
            root.transform.SetParent(parent, false);

            Color color = G2Pickup.Color(kind);
            Color icon = G2.Lighten(color, 0.45f);

            var glow = G2Quad.CreateSoft(root.transform, "Glow", 0f, 0f, 1.75f, 1.75f,
                new Color(color.r, color.g, color.b, 0.34f), G2Soft.Radial, 0.06f);
            var glowPulse = glow.AddComponent<Pulse2D>();
            glowPulse.speed = 2.8f;
            glowPulse.amount = 0.08f;

            G2Quad.CreateCircle(root.transform, "Base", 0f, 0f, 1.02f, 28,
                new Color(0.06f, 0.07f, 0.12f), 0f);
            G2Quad.CreateCircle(root.transform, "Ring", 0f, 0f, 0.94f, 28, color, -0.01f);
            G2Quad.CreateCircle(root.transform, "Inner", 0f, 0f, 0.78f, 28,
                new Color(0.09f, 0.1f, 0.16f), -0.02f);

            switch (kind)
            {
                case PickupKind.Repair:
                    G2Quad.Create(root.transform, "CrossH", 0f, 0f, 0.4f, 0.13f, icon, -0.03f);
                    G2Quad.Create(root.transform, "CrossV", 0f, 0f, 0.13f, 0.4f, icon, -0.031f);
                    break;

                case PickupKind.Boost:
                    G2Quad.Create(root.transform, "ArrowShaft", 0f, -0.07f, 0.12f, 0.3f, icon, -0.03f);
                    G2Quad.CreateRotated(root.transform, "ArrowL", -0.09f, 0.08f, 0.19f, 45f, icon, -0.031f);
                    G2Quad.CreateRotated(root.transform, "ArrowR", 0.09f, 0.08f, 0.19f, 45f, icon, -0.031f);
                    break;

                case PickupKind.Shield:
                    G2Quad.Create(root.transform, "ShieldTop", 0f, 0.11f, 0.38f, 0.1f, icon, -0.03f);
                    G2Quad.Create(root.transform, "ShieldMid", 0f, 0.01f, 0.3f, 0.1f, icon, -0.03f);
                    G2Quad.Create(root.transform, "ShieldLow", 0f, -0.09f, 0.2f, 0.1f, icon, -0.03f);
                    G2Quad.CreateRotated(root.transform, "ShieldTip", 0f, -0.16f, 0.14f, 45f, icon, -0.031f);
                    break;

                case PickupKind.Chest:
                    G2Quad.Create(root.transform, "ChestBody", 0f, -0.06f, 0.44f, 0.26f, color, -0.03f);
                    G2Quad.Create(root.transform, "ChestLid", 0f, 0.11f, 0.48f, 0.13f,
                        G2.Lighten(color, 0.3f), -0.031f);
                    G2Quad.Create(root.transform, "ChestLock", 0f, 0.02f, 0.1f, 0.12f,
                        new Color(0.1f, 0.08f, 0.04f), -0.032f);
                    G2Quad.Create(root.transform, "ChestShine", -0.14f, 0.16f, 0.08f, 0.03f,
                        Color.white, -0.033f);
                    break;
            }

            var pulse = root.AddComponent<Pulse2D>();
            pulse.speed = 2.2f;
            pulse.amount = 0.045f;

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

        /// <summary>
        /// Развилка: две светящиеся дорожки к наградам и неоновый «V» над ними.
        /// Цвета подсказывают, какой бонус ждёт слева и справа.
        /// </summary>
        public static void CreateForkMark(Transform parent, Color left, Color right)
        {
            G2Quad.CreateSoft(parent, "GuideL", G2.LaneX(1), 0f, 2.1f, 7.2f,
                new Color(left.r, left.g, left.b, 0.3f), G2Soft.Radial, 0.1f);
            G2Quad.CreateSoft(parent, "GuideR", G2.LaneX(3), 0f, 2.1f, 7.2f,
                new Color(right.r, right.g, right.b, 0.3f), G2Soft.Radial, 0.1f);

            Color edgeL = Color.Lerp(left, Color.white, 0.55f);
            Color edgeR = Color.Lerp(right, Color.white, 0.55f);

            // Две диагонали сходятся вверху в центре и расходятся к полосам.
            CreateBar(parent, "SplitL", -1.12f, 1.9f, 3.9f, 0.16f, 45f, edgeL);
            CreateBar(parent, "SplitR", 1.12f, 1.9f, 3.9f, 0.16f, -45f, edgeR);
        }

        static void CreateBar(Transform parent, string name, float x, float y,
            float width, float height, float angle, Color color)
        {
            var bar = G2Quad.Create(parent, name, x, y, width, height, color, 0f);
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        /// <summary>
        /// Трамплин: тёмная площадка с зелёным свечением и тремя неоновыми
        /// шевронами, указывающими вперёд.
        /// </summary>
        public static GameObject CreateRamp(Transform parent)
        {
            var root = new GameObject("RampVisual");
            root.transform.SetParent(parent, false);

            G2Quad.CreateSoft(root.transform, "Glow", 0f, 0f, 2.6f, 4.8f,
                new Color(0.25f, 1f, 0.6f, 0.4f), G2Soft.Radial, 0.05f);
            G2Quad.Create(root.transform, "Pad", 0f, 0f, 1.55f, 3.5f,
                new Color(0.03f, 0.22f, 0.12f, 0.94f), 0.02f);
            G2Quad.Create(root.transform, "Inner", 0f, 0f, 1.25f, 3.15f,
                new Color(0.06f, 0.38f, 0.2f, 0.5f), 0.03f);

            Color rail = new Color(0.35f, 1f, 0.62f, 0.9f);
            CreateBar(root.transform, "RailL", -0.735f, 0f, 0.07f, 3.5f, 0f, rail);
            CreateBar(root.transform, "RailR", 0.735f, 0f, 0.07f, 3.5f, 0f, rail);
            CreateBar(root.transform, "EdgeTop", 0f, 1.72f, 1.55f, 0.07f, 0f, rail);
            CreateBar(root.transform, "EdgeBottom", 0f, -1.72f, 1.55f, 0.07f, 0f, rail);

            Color edge = new Color(0.62f, 1f, 0.78f, 0.98f);
            for (int i = 0; i < 3; i++)
            {
                float y = 1.05f - i * 0.95f;
                CreateBar(root.transform, "ChevronL" + i, -0.26f, y, 0.74f, 0.13f, 45f, edge);
                CreateBar(root.transform, "ChevronR" + i, 0.26f, y, 0.74f, 0.13f, -45f, edge);
            }

            return root;
        }
    }
}
