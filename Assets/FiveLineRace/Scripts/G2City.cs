using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Кварталы города: каждый отрезок трассы имеет свою палитру зданий,
    /// окон, неона и фона. Название квартала показывается в HUD при въезде.
    /// </summary>
    public struct CityPalette
    {
        public readonly string Name;
        public readonly Color Backdrop;
        public readonly Color Building;
        public readonly Color FarBuilding;
        public readonly Color Facade;
        public readonly Color Roof;
        public readonly Color Window;
        public readonly Color WindowFar;
        public readonly Color Accent;
        public readonly Color Awning;
        public readonly Color Tree;

        public CityPalette(string name, Color backdrop, Color building, Color farBuilding,
            Color window, Color windowFar, Color accent, Color awning, Color tree)
        {
            Name = name;
            Backdrop = backdrop;
            Building = building;
            FarBuilding = farBuilding;
            Facade = G2.Lighten(building, 0.12f);
            Roof = G2.Darken(building, 0.7f);
            Window = window;
            WindowFar = windowFar;
            Accent = accent;
            Awning = awning;
            Tree = tree;
        }
    }

    public static class G2City
    {
        /// <summary>Длина одного квартала в метрах.</summary>
        public const float ZoneLength = 800f;

        public static readonly CityPalette[] Zones =
        {
            new CityPalette(
                "НЕОН-ЦЕНТР",
                G2.Night,
                G2.Building,
                G2.BuildingFar,
                G2.Window,
                G2.WindowFar,
                G2.Cyan,
                G2.Awning,
                G2.TreeLight),

            new CityPalette(
                "ИНДУСТРИАЛЬНЫЙ",
                new Color(0.115f, 0.09f, 0.10f),
                new Color(0.22f, 0.17f, 0.15f),
                new Color(0.13f, 0.10f, 0.10f),
                new Color(0.95f, 0.62f, 0.26f),
                new Color(0.52f, 0.34f, 0.16f),
                new Color(1f, 0.60f, 0.18f),
                new Color(0.45f, 0.20f, 0.12f),
                new Color(0.32f, 0.34f, 0.14f)),

            new CityPalette(
                "СТАРЫЙ ГОРОД",
                new Color(0.06f, 0.10f, 0.11f),
                new Color(0.14f, 0.20f, 0.19f),
                new Color(0.08f, 0.12f, 0.13f),
                new Color(0.62f, 0.82f, 0.60f),
                new Color(0.30f, 0.43f, 0.32f),
                new Color(0.40f, 1f, 0.62f),
                new Color(0.20f, 0.35f, 0.28f),
                new Color(0.16f, 0.38f, 0.22f)),

            new CityPalette(
                "КИБЕР-РАЙОН",
                new Color(0.10f, 0.06f, 0.16f),
                new Color(0.19f, 0.13f, 0.30f),
                new Color(0.10f, 0.07f, 0.18f),
                new Color(0.82f, 0.55f, 1f),
                new Color(0.42f, 0.27f, 0.58f),
                new Color(1f, 0.25f, 0.85f),
                new Color(0.42f, 0.15f, 0.48f),
                new Color(0.30f, 0.18f, 0.42f)),

            new CityPalette(
                "ДЕЛОВОЙ ЦЕНТР",
                new Color(0.055f, 0.075f, 0.15f),
                new Color(0.12f, 0.18f, 0.32f),
                new Color(0.07f, 0.10f, 0.20f),
                new Color(0.55f, 0.78f, 1f),
                new Color(0.28f, 0.40f, 0.60f),
                new Color(0.20f, 0.90f, 1f),
                new Color(0.12f, 0.28f, 0.42f),
                new Color(0.10f, 0.30f, 0.26f))
        };

        public static int ZoneIndex(float distance)
        {
            if (distance <= 0f) return 0;

            int index = Mathf.FloorToInt(distance / ZoneLength);
            return ((index % Zones.Length) + Zones.Length) % Zones.Length;
        }

        public static string NameAt(float distance)
        {
            return Zones[ZoneIndex(distance)].Name;
        }
    }
}
