using System.Collections.Generic;
using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Плоская трасса: асфальт, разметка, неоновые борта, город по бокам, фонари.
    /// Всё «едущее» складывается в WorldScroller2D.
    /// </summary>
    public static class G2World
    {
        public static GameObject Build(out WorldScroller2D scroller)
        {
            var root = new GameObject("World");
            var moving = new List<Transform>();
            var tints = new List<CityZone2D.Tint>();

            // --- Фон ---
            var backdrop = G2Quad.Create(root.transform, "Backdrop", 0f, 0f, 70f, 70f, G2.Night, 9f);
            tints.Add(CityZone2D.Tint.Of(backdrop, CityZone2D.Kind.Backdrop, G2.Night));

            // --- Дорога, борта и тротуары ---
            // Это гладкие ленты: они изгибаются вслед за поворотами трассы
            // и раздвигаются, когда дорога становится шире.
            float hw = G2.RoadHalfWidth;
            float walk = hw + 0.05f;

            Ribbon2D.Create(root.transform, "Road", -hw, hw, RibbonSide.Both, G2.Asphalt, 5.1f);
            Ribbon2D.Create(root.transform, "SidewalkL", -walk - 0.72f, -walk, RibbonSide.Left, G2.Sidewalk, 5.3f);
            Ribbon2D.Create(root.transform, "SidewalkR", walk, walk + 0.72f, RibbonSide.Right, G2.Sidewalk, 5.3f);

            // Светлый бордюр между асфальтом и тротуаром.
            Ribbon2D.Create(root.transform, "CurbL", -walk - 0.17f, -walk - 0.01f, RibbonSide.Left, G2.Curb, 5.0f);
            Ribbon2D.Create(root.transform, "CurbR", walk + 0.01f, walk + 0.17f, RibbonSide.Right, G2.Curb, 5.0f);

            // Следы шин в каждой полосе — асфальт перестаёт быть ровной заливкой.
            for (int lane = 0; lane < G2.LaneCount; lane++)
            {
                float cx = G2.LaneX(lane);
                Ribbon2D.Create(root.transform, "WearL" + lane, cx - 0.5f, cx - 0.34f,
                    RibbonSide.None, G2.AsphaltWear, 5.06f);
                Ribbon2D.Create(root.transform, "WearR" + lane, cx + 0.34f, cx + 0.5f,
                    RibbonSide.None, G2.AsphaltWear, 5.06f);
            }

            float edgeX = hw - 0.09f;
            Ribbon2D.Create(root.transform, "EdgeCyan", -edgeX - 0.1f, -edgeX + 0.1f, RibbonSide.Left, G2.Cyan, 4.95f);
            Ribbon2D.Create(root.transform, "EdgeMagenta", edgeX - 0.1f, edgeX + 0.1f, RibbonSide.Right, G2.Magenta, 4.95f);

            // Отражение неоновых бортов на мокром асфальте: мягкий градиент,
            // яркий у борта и растворяющийся к центру полосы.
            var reflectCyan = Ribbon2D.Create(root.transform, "ReflectCyan",
                -edgeX + 0.08f, -edgeX + 0.52f, RibbonSide.Left,
                new Color(0.5f, 0.8f, 0.95f, 0.5f), 5.02f,
                G2Mats.MakeSoft(new Color(0.5f, 0.8f, 0.95f, 0.5f), G2Soft.FadeLeft));
            var reflectMagenta = Ribbon2D.Create(root.transform, "ReflectMagenta",
                edgeX - 0.52f, edgeX - 0.08f, RibbonSide.Right,
                new Color(0.95f, 0.4f, 0.7f, 0.42f), 5.02f,
                G2Mats.MakeSoft(new Color(0.95f, 0.4f, 0.7f, 0.42f), G2Soft.FadeRight));
            reflectCyan.name = "ReflectCyan";
            reflectMagenta.name = "ReflectMagenta";

            // --- Прерывистая разметка между полосами (4 разделителя) ---
            for (int divider = 0; divider < G2.LaneCount - 1; divider++)
            {
                float x = G2.LaneX(divider) + G2.LaneWidth * 0.5f;

                for (int i = 0; i < 11; i++)
                {
                    float y = G2.WrapBottom + i * 3.8f + divider * 0.45f;
                    var dash = G2Quad.Create(root.transform, "Dash", x, y, 0.08f, 1.7f, G2.Line, 4.9f);
                    moving.Add(dash.transform);

                    // Светоотражающий глазок на конце каждого второго штриха.
                    if (i % 2 == 1)
                    {
                        var stud = G2Quad.Create(root.transform, "Stud", x, y - 1.05f,
                            0.09f, 0.14f, G2.RoadStud, 4.88f);
                        moving.Add(stud.transform);
                    }
                }
            }

            // --- Пешеходные переходы: две зебры по ширине трассы ---
            float[] crossY = { G2.WrapBottom + 6.5f, G2.WrapBottom + 25.5f };
            for (int c = 0; c < crossY.Length; c++)
            {
                for (int s = 0; s < 14; s++)
                {
                    float x = -4.55f + s * 0.7f;
                    var stripe = G2Quad.Create(root.transform, "Crosswalk", x, crossY[c],
                        0.3f, 1.15f, G2.Crosswalk, 5.04f);
                    moving.Add(stripe.transform);
                }
            }

            // --- Заплатки, трещины и швы на асфальте ---
            for (int i = 0; i < 5; i++)
            {
                float y = G2.WrapBottom + i * 7.4f + Random.Range(0.5f, 2.5f);
                var patch = G2Quad.Create(root.transform, "Patch",
                    Random.Range(-3.6f, 3.6f), y,
                    Random.Range(0.7f, 1.7f), Random.Range(0.5f, 1.3f),
                    G2.AsphaltPatch, 5.08f);
                patch.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-8f, 8f));
                moving.Add(patch.transform);
            }

            for (int i = 0; i < 4; i++)
            {
                float y = G2.WrapBottom + i * 9.2f + 4f;
                var crack = G2Quad.Create(root.transform, "Crack",
                    Random.Range(-4f, 4f), y, 0.04f, Random.Range(0.6f, 1.4f),
                    G2.Darken(G2.Asphalt, 0.55f), 5.05f);
                crack.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f));
                moving.Add(crack.transform);
            }

            for (int i = 0; i < 3; i++)
            {
                float y = G2.WrapBottom + i * 12.5f + 6f;
                var seam = G2Quad.Create(root.transform, "Seam",
                    Random.Range(-3.2f, 3.2f), y, 0.05f, 2.4f,
                    G2.Darken(G2.Asphalt, 0.62f), 5.05f);
                seam.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-4f, 4f));
                moving.Add(seam.transform);
            }

            // --- Город по бокам ---
            Color[] neonColors =
            {
                G2.Cyan,
                G2.Magenta,
                G2.Gold,
                G2.NeonViolet
            };

            Color[] awningColors =
            {
                G2.Awning,
                new Color(0.15f, 0.35f, 0.5f),
                new Color(0.38f, 0.17f, 0.44f)
            };

            for (int side = -1; side <= 1; side += 2)
            {
                // Дальний ряд домов: тёмный силуэт в глубине, без лишних деталей.
                for (int i = 0; i < 6; i++)
                {
                    float y = G2.WrapBottom + i * 6.6f + Random.Range(-1.5f, 1.5f);
                    float w = Random.Range(2.4f, 4.2f);
                    float h = Random.Range(5f, 10f);
                    float cx = side * Random.Range(8.8f, 10.6f);

                    var far = G2Quad.Create(root.transform, "FarBuilding", cx, y, w, h,
                        G2.BuildingFar, 6.8f);
                    moving.Add(far.transform);
                    tints.Add(CityZone2D.Tint.Of(far, CityZone2D.Kind.FarBuilding, G2.BuildingFar));

                    int farRows = Mathf.Clamp(Mathf.FloorToInt(h / 1.5f), 1, 5);
                    for (int r = 0; r < farRows; r++)
                    {
                        if (Random.value > 0.62f) continue;
                        float wy = y - h * 0.5f + 1f + r * 1.5f;
                        var window = G2Quad.Create(root.transform, "FarWindow",
                            cx + Random.Range(-w * 0.3f, w * 0.3f), wy, 0.2f, 0.26f,
                            G2.WindowFar, 6.75f);
                        moving.Add(window.transform);
                        tints.Add(CityZone2D.Tint.Of(window, CityZone2D.Kind.WindowFar, G2.WindowFar));
                    }
                }

                // Ближний ряд домов с неоном, окнами и козырьками.
                // Ставим дома по ближней к дороге грани, а не по центру:
                // так фасад остаётся в кадре даже на узком экране телефона.
                // Восемь домов подряд образуют почти непрерывную улицу.
                for (int i = 0; i < 8; i++)
                {
                    float y = G2.WrapBottom + i * 4.6f + Random.Range(-0.9f, 0.9f);
                    float w = Random.Range(1.8f, 3.2f);
                    float h = Random.Range(3f, 7.5f);
                    float nearEdge = Random.Range(5.62f, 6.0f);
                    float cx = side * (nearEdge + w * 0.5f);

                    var building = G2Quad.Create(root.transform, "Building", cx, y, w, h,
                        G2.Building, 6.6f);
                    moving.Add(building.transform);
                    tints.Add(CityZone2D.Tint.Of(building, CityZone2D.Kind.Building, G2.Building));

                    // Неоновая полоса на ближнем к дороге торце.
                    Color neon = neonColors[Random.Range(0, neonColors.Length)];
                    float stripX = cx - side * (w * 0.5f - 0.09f);

                    // Освещённая стена фасада: широкая полоса у ближней грани,
                    // чтобы дом читался на телефоне, а не только неоновая линия.
                    Color facadeColor = G2.Lighten(G2.Building, 0.12f);
                    var facade = G2Quad.Create(root.transform, "Facade",
                        stripX + side * 0.25f, y, 0.46f, h * 0.94f,
                        facadeColor, 6.58f);
                    moving.Add(facade.transform);
                    tints.Add(CityZone2D.Tint.Of(facade, CityZone2D.Kind.Facade, facadeColor));

                    var strip = G2Quad.Create(root.transform, "NeonStrip", stripX, y,
                        0.07f, h * 0.8f, neon, 6.5f);
                    moving.Add(strip.transform);
                    tints.Add(CityZone2D.Tint.Of(strip, CityZone2D.Kind.Neon, neon));

                    var stripCore = G2Quad.Create(root.transform, "NeonCore",
                        stripX, y, 0.025f, h * 0.74f, G2.Lighten(neon, 0.45f), 6.49f);
                    tints.Add(CityZone2D.Tint.Of(stripCore, CityZone2D.Kind.NeonCore, G2.Lighten(neon, 0.45f)));
                    var neonPulse = stripCore.AddComponent<Pulse2D>();
                    neonPulse.speed = Random.Range(2.4f, 5.2f);
                    neonPulse.amount = 0.045f;
                    neonPulse.phase = Random.value;
                    moving.Add(stripCore.transform);

                    // Козырёк над входом, обращённый к дороге. Он чуть впереди
                    // тротуара, поэтому его видно и на узком экране.
                    float awningY = y - h * 0.5f + Random.Range(0.5f, 1.4f);
                    Color awningColor = awningColors[Random.Range(0, awningColors.Length)];
                    var awning = G2Quad.Create(root.transform, "Awning",
                        stripX - side * 0.18f, awningY, 0.44f, Random.Range(0.7f, 1.3f),
                        awningColor, 5.27f);
                    moving.Add(awning.transform);
                    tints.Add(CityZone2D.Tint.Of(awning, CityZone2D.Kind.Awning, awningColor));

                    // Свет из витрины мягко ложится на тротуар.
                    var shopGlow = G2Quad.CreateSoft(root.transform, "ShopGlow",
                        stripX - side * 0.4f, awningY, 1.05f, 1.55f,
                        new Color(1f, 0.82f, 0.55f, 0.17f), G2Soft.Radial, 5.26f);
                    var glowPulse = shopGlow.AddComponent<Pulse2D>();
                    glowPulse.speed = Random.Range(1.4f, 2.4f);
                    glowPulse.amount = 0.06f;
                    glowPulse.phase = Random.value;
                    moving.Add(shopGlow.transform);

                    // Вентиляция на крыше ближней к дороге части дома.
                    Color roofColor = G2.Darken(G2.Building, 0.7f);
                    var roofUnit = G2Quad.Create(root.transform, "RoofUnit",
                        stripX + side * Random.Range(0.2f, 0.5f), y + h * 0.5f - 0.9f,
                        0.7f, 0.55f, roofColor, 6.55f);
                    moving.Add(roofUnit.transform);
                    tints.Add(CityZone2D.Tint.Of(roofUnit, CityZone2D.Kind.Roof, roofColor));

                    // Окна на освещённом фасаде.
                    int rows = Mathf.Clamp(Mathf.FloorToInt(h / 0.85f), 1, 6);
                    float band = Mathf.Max(0.16f, Mathf.Min(0.5f, w * 0.42f));
                    for (int r = 0; r < rows; r++)
                    {
                        float wy = y - h * 0.5f + 0.55f + r * 0.85f;
                        float wx = stripX + side * Random.Range(0.14f, band);
                        var window = G2Quad.Create(root.transform, "Window",
                            wx, wy, 0.24f, 0.32f, G2.Window, 6.55f);
                        tints.Add(CityZone2D.Tint.Of(window, CityZone2D.Kind.Window, G2.Window));
                        if (Random.value < 0.16f)
                        {
                            var flicker = window.AddComponent<Flicker2D>();
                            flicker.phase = Random.value;
                        }
                        moving.Add(window.transform);
                    }

                    // Второй, более тусклый ряд окон в глубине фасада:
                    // на широком экране дом не выглядит пустой плитой.
                    float dimMin = band + 0.22f;
                    float dimMax = w * 0.5f - 0.12f;
                    if (dimMax > dimMin)
                    {
                        for (int r = 0; r < rows; r += 2)
                        {
                            float wy = y - h * 0.5f + 0.55f + r * 0.85f;
                            float wx = stripX + side * Random.Range(dimMin, dimMax);
                            Color dimColor = G2.Darken(G2.Window, 0.55f);
                            var window = G2Quad.Create(root.transform, "WindowDim",
                                wx, wy, 0.22f, 0.3f, dimColor, 6.54f);
                            moving.Add(window.transform);
                            tints.Add(CityZone2D.Tint.Of(window, CityZone2D.Kind.WindowFar, dimColor));
                        }
                    }
                }

                // --- Фонари вдоль дороги с мягким светлым пятном на асфальте ---
                for (int i = 0; i < 4; i++)
                {
                    float y = G2.WrapBottom + i * 9.5f + 2f;
                    float x = side * 5.5f;

                    var pool = G2Quad.CreateSoft(root.transform, "LampPool",
                        side * 4.15f, y + 0.2f, 1.8f, 3f,
                        new Color(1f, 0.86f, 0.6f, 0.2f), G2Soft.Radial, 5.08f);
                    var poolPulse = pool.AddComponent<Pulse2D>();
                    poolPulse.speed = Random.Range(0.8f, 1.4f);
                    poolPulse.amount = 0.035f;
                    poolPulse.phase = Random.value;
                    moving.Add(pool.transform);

                    var pole = G2Quad.Create(root.transform, "Pole", x, y, 0.1f, 1.1f,
                        new Color(0.16f, 0.17f, 0.24f), 5.2f);
                    moving.Add(pole.transform);

                    var lamp = G2Quad.Create(root.transform, "Lamp", x - side * 0.22f, y + 0.5f, 0.34f, 0.16f,
                        G2.Lamp, 5.1f);
                    moving.Add(lamp.transform);

                    var lampCore = G2Quad.Create(root.transform, "LampCore",
                        x - side * 0.22f, y + 0.5f, 0.16f, 0.08f,
                        G2.Lighten(G2.Lamp, 0.5f), 5.09f);
                    moving.Add(lampCore.transform);

                    // Мягкий ореол вокруг самой лампы.
                    var halo = G2Quad.CreateSoft(root.transform, "LampHalo",
                        x - side * 0.22f, y + 0.5f, 1.05f, 1.05f,
                        new Color(1f, 0.88f, 0.62f, 0.28f), G2Soft.Radial, 5.07f);
                    moving.Add(halo.transform);
                }

                // --- Урны, деревья и вывески на тротуаре ---
                for (int i = 0; i < 2; i++)
                {
                    float y = G2.WrapBottom + i * 19f + 7f;
                    float x = side * 5.18f;

                    var bin = G2Quad.Create(root.transform, "Bin", x, y, 0.32f, 0.42f,
                        new Color(0.14f, 0.2f, 0.17f), 5.12f);
                    moving.Add(bin.transform);

                    var lid = G2Quad.Create(root.transform, "BinLid", x, y + 0.23f, 0.36f, 0.07f,
                        new Color(0.1f, 0.14f, 0.12f), 5.11f);
                    moving.Add(lid.transform);
                }

                for (int i = 0; i < 2; i++)
                {
                    float y = G2.WrapBottom + i * 19f + 16f;
                    float x = side * 5.3f;

                    var trunk = G2Quad.Create(root.transform, "Trunk", x, y - 0.1f, 0.1f, 0.28f,
                        new Color(0.22f, 0.16f, 0.12f), 5.12f);
                    moving.Add(trunk.transform);

                    var canopy = G2Quad.CreateCircle(root.transform, "Canopy", x, y, 0.95f, 20,
                        G2.TreeDark, 5.11f);
                    moving.Add(canopy.transform);
                    tints.Add(CityZone2D.Tint.Of(canopy, CityZone2D.Kind.Tree, G2.TreeDark));

                    var canopyTop = G2Quad.CreateCircle(root.transform, "CanopyTop", x, y + 0.05f, 0.58f, 18,
                        G2.TreeLight, 5.1f);
                    moving.Add(canopyTop.transform);
                    tints.Add(CityZone2D.Tint.Of(canopyTop, CityZone2D.Kind.Tree, G2.TreeLight));
                }

                for (int i = 0; i < 2; i++)
                {
                    float y = G2.WrapBottom + i * 17f + 3f;
                    float x = side * 5.42f;

                    var pole = G2Quad.Create(root.transform, "SignPole", x, y, 0.07f, 1.0f,
                        new Color(0.16f, 0.17f, 0.24f), 5.15f);
                    moving.Add(pole.transform);

                    var panel = G2Quad.Create(root.transform, "SignPanel", x, y + 0.62f, 0.6f, 0.46f,
                        new Color(0.08f, 0.09f, 0.14f), 5.13f);
                    moving.Add(panel.transform);

                    Color neon = neonColors[Random.Range(0, neonColors.Length)];
                    var barTop = G2Quad.Create(root.transform, "SignBar", x, y + 0.83f, 0.62f, 0.045f, neon, 5.12f);
                    var barBottom = G2Quad.Create(root.transform, "SignBar", x, y + 0.41f, 0.62f, 0.045f, neon, 5.12f);
                    var barLeft = G2Quad.Create(root.transform, "SignBar", x - 0.29f, y + 0.62f, 0.045f, 0.46f, neon, 5.12f);
                    var barRight = G2Quad.Create(root.transform, "SignBar", x + 0.29f, y + 0.62f, 0.045f, 0.46f, neon, 5.12f);
                    moving.Add(barTop.transform);
                    moving.Add(barBottom.transform);
                    moving.Add(barLeft.transform);
                    moving.Add(barRight.transform);
                    tints.Add(CityZone2D.Tint.Of(barTop, CityZone2D.Kind.Neon, neon));
                    tints.Add(CityZone2D.Tint.Of(barBottom, CityZone2D.Kind.Neon, neon));
                    tints.Add(CityZone2D.Tint.Of(barLeft, CityZone2D.Kind.Neon, neon));
                    tints.Add(CityZone2D.Tint.Of(barRight, CityZone2D.Kind.Neon, neon));
                }
            }

            // --- Отражения/блики на асфальте (лёгкие блики скорости) ---
            for (int i = 0; i < 10; i++)
            {
                float x = Random.Range(-4.0f, 4.0f);
                float y = G2.WrapBottom + i * 3.8f + Random.Range(-1f, 1f);
                var streak = G2Quad.Create(root.transform, "Streak", x, y, 0.04f, Random.Range(0.9f, 2.2f),
                    new Color(0.24f, 0.28f, 0.4f), 4.8f);
                moving.Add(streak.transform);
            }

            var zones = root.AddComponent<CityZone2D>();
            zones.Init(tints);

            scroller = root.AddComponent<WorldScroller2D>();
            scroller.Init(moving.ToArray());

            return root;
        }
    }

    /// <summary>
    /// Бесконечная прокрутка декораций вниз (на игрока) с зацикливанием.
    /// Каждый элемент помнит свою базовую X и смещается по кривой трассы;
    /// всё, что стоит за обочиной, дополнительно отъезжает при расширении дороги.
    /// </summary>
    public class WorldScroller2D : MonoBehaviour
    {
        /// <summary>Всё, что левее/правее этой координаты, считаем придорожным.</summary>
        const float RoadsideX = 4.5f;

        Transform[] items;
        float[] baseX;
        int[] sides;

        public void Init(Transform[] items)
        {
            this.items = items;
            baseX = new float[items.Length];
            sides = new int[items.Length];

            for (int i = 0; i < items.Length; i++)
            {
                baseX[i] = items[i] != null ? items[i].localPosition.x : 0f;
                sides[i] = baseX[i] > RoadsideX ? 1 : (baseX[i] < -RoadsideX ? -1 : 0);
            }
        }

        void Update()
        {
            var gm = Game2Manager.Instance;
            if (gm == null || items == null) return;

            float dy = gm.ScrollSpeed * Time.deltaTime;
            float travelled = gm.Distance;

            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                if (item == null) continue;

                var p = item.position;
                p.y -= dy;
                if (p.y < G2.WrapBottom) p.y += G2.WrapLength;

                p.x = baseX[i]
                    + G2Path.OffsetAtY(p.y, travelled)
                    + sides[i] * G2Path.ExtraAtY(p.y, travelled);
                item.position = p;
            }
        }
    }
}
