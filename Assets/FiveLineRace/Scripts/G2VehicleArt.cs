using System.Collections.Generic;
using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Один прямоугольник машины в локальных координатах (вид сверху).
    /// Порядок в списке — порядок отрисовки: поздние детали выше.
    /// </summary>
    public struct VehiclePart
    {
        public readonly float X;
        public readonly float Y;
        public readonly float W;
        public readonly float H;
        public readonly Color Color;

        /// <summary>Мягкая деталь: рисуется полупрозрачной текстурой (тень).</summary>
        public readonly bool Soft;

        public VehiclePart(float x, float y, float w, float h, Color color, bool soft = false)
        {
            X = x;
            Y = y;
            W = w;
            H = h;
            Color = color;
            Soft = soft;
        }
    }

    /// <summary>Тип гражданского кузова в потоке.</summary>
    public enum TrafficBody
    {
        Sedan,
        Hatchback,
        Van,
        Pickup,
        Taxi
    }

    /// <summary>
    /// Геометрия машин из прямоугольников. Один и тот же список используется
    /// и для машинки в игре, и для превью в гараже.
    ///
    /// Машины собраны слоями: тень, колёса, кузов, стёкла, мелочи.
    /// Так силуэт читается и в заезде, и на карточке гаража.
    /// </summary>
    public static class G2VehicleArt
    {
        static readonly Color Headlight = new Color(1f, 0.97f, 0.82f);
        static readonly Color HeadlightCore = new Color(1f, 1f, 0.95f);
        static readonly Color Dark = new Color(0.10f, 0.11f, 0.15f);
        static readonly Color Deep = new Color(0.065f, 0.075f, 0.11f);
        static readonly Color Shadow = new Color(0.075f, 0.085f, 0.13f);
        static readonly Color Metal = new Color(0.72f, 0.75f, 0.82f);
        static readonly Color Steel = new Color(0.52f, 0.57f, 0.67f);
        static readonly Color Plate = new Color(0.90f, 0.94f, 1f);
        static readonly Color Amber = new Color(1f, 0.67f, 0.12f);
        static readonly Color PoliceBlue = new Color(0.2f, 0.5f, 1f);

        // Колёса и гонщик: одинаковые для всех машин, чтобы силуэт читался
        // и на тёмном асфальте, и на тёмной карточке гаража.
        static readonly Color Rubber = new Color(0.30f, 0.33f, 0.40f);
        static readonly Color RiderJacket = new Color(0.20f, 0.24f, 0.34f);
        static readonly Color RiderStripe = new Color(0.13f, 0.94f, 1f);
        static readonly Color Helmet = new Color(0.94f, 0.96f, 1f);

        public static readonly Color DefaultRim = new Color(0.70f, 0.74f, 0.82f);
        static Color rimPaint = DefaultRim;
        static Color accentPaint = new Color(0.16f, 0.17f, 0.22f);
        static Color cargoPaint = G2.Cargo;
        // Мягкая тень: тёмная, без подсветки, с плавным краем.
        static readonly Color ShadowSoft = new Color(0.045f, 0.05f, 0.09f, 0.7f);

        public static List<VehiclePart> Build(CarSkin skin)
        {
            return Build(skin, skin.Body, DefaultRim, G2.Darken(skin.Body, 0.62f));
        }

        /// <summary>Сборка с косметикой: произвольный цвет кузова и дисков.</summary>
        public static List<VehiclePart> Build(CarSkin skin, Color body, Color rim)
        {
            return Build(skin, body, rim, G2.Darken(body, 0.62f));
        }

        /// <summary>
        /// Сборка с косметикой: кузов, диски и контрастный акцент
        /// (полоса, крыша, крылья), чтобы светлые краски не сливались.
        /// </summary>
        public static List<VehiclePart> Build(CarSkin skin, Color body, Color rim, Color accent)
        {
            rimPaint = rim;
            accentPaint = accent;
            cargoPaint = G2.Cargo;
            var parts = new List<VehiclePart>(48);

            switch (skin.Kind)
            {
                case VehicleKind.Police: BuildPolice(parts, body); break;
                case VehicleKind.Ferrari: BuildFerrari(parts, body); break;
                case VehicleKind.Quad: BuildQuad(parts, body); break;
                case VehicleKind.Motorcycle: BuildMotorcycle(parts, body); break;
                case VehicleKind.Formula: BuildFormula(parts, body); break;
                case VehicleKind.TruckMedium: BuildTruckMedium(parts, body); break;
                case VehicleKind.TruckLong: BuildTruckLong(parts, body); break;
                default: BuildCar(parts, body); break;
            }

            return parts;
        }

        /// <summary>Гражданская легковушка для потока (тот же рисунок, свой цвет).</summary>
        public static List<VehiclePart> BuildCivilian(Color body)
        {
            return BuildCivilian(body, TrafficBody.Sedan);
        }

        /// <summary>Гражданский транспорт: несколько разных силуэтов для потока.</summary>
        public static List<VehiclePart> BuildCivilian(Color body, TrafficBody kind)
        {
            rimPaint = DefaultRim;
            accentPaint = G2.Darken(body, 0.58f);
            cargoPaint = G2.Cargo;

            var parts = new List<VehiclePart>(56);

            switch (kind)
            {
                case TrafficBody.Hatchback: BuildHatchback(parts, body); break;
                case TrafficBody.Van: BuildVan(parts, body); break;
                case TrafficBody.Pickup: BuildPickup(parts, body); break;
                case TrafficBody.Taxi: BuildTaxi(parts, body); break;
                default: BuildCar(parts, body); break;
            }

            return parts;
        }

        /// <summary>Грузовик потока: цветная кабина и серый кузов.</summary>
        public static List<VehiclePart> BuildCargoTruck(Color cab)
        {
            return BuildCargoTruck(cab, G2.Cargo);
        }

        /// <summary>Грузовик потока с произвольным цветом кузова.</summary>
        public static List<VehiclePart> BuildCargoTruck(Color cab, Color cargo)
        {
            rimPaint = DefaultRim;
            accentPaint = G2.Darken(cab, 0.58f);
            cargoPaint = cargo;

            var parts = new List<VehiclePart>(64);
            BuildTruckMedium(parts, cab);
            return parts;
        }

        static void Add(List<VehiclePart> parts, float x, float y, float w, float h, Color color)
        {
            parts.Add(new VehiclePart(x, y, w, h, color));
        }

        static void AddSoft(List<VehiclePart> parts, float x, float y, float w, float h, Color color)
        {
            parts.Add(new VehiclePart(x, y, w, h, color, true));
        }

        /// <summary>
        /// Мягкая тень под кузовом: плавный овал, а не чёрный прямоугольник.
        /// Подсветки нет — только затемнение асфальта под машиной.
        /// </summary>
        static void GroundShadow(List<VehiclePart> parts, float w, float h)
        {
            AddSoft(parts, 0.03f, -0.06f, w + 0.44f, h + 0.5f, ShadowSoft);
        }

        /// <summary>Инструментальный бокс на борту грузовика: корпус, крышка и замок.</summary>
        static void ToolBox(List<VehiclePart> parts, float x, float y, float w, float h)
        {
            Color body = G2.Darken(Steel, 0.52f);
            Add(parts, x, y, w, h, body);
            Add(parts, x, y + h * 0.5f - 0.035f, w * 1.18f, 0.07f, G2.Darken(Steel, 0.32f));
            Add(parts, x, y - h * 0.5f + 0.03f, w * 1.05f, 0.05f, Deep);
            Add(parts, x + Mathf.Sign(x) * (w * 0.5f - 0.015f), y, 0.035f, h * 0.42f, Deep);
            Add(parts, x, y, 0.035f, h * 0.62f, G2.Lighten(Steel, 0.12f));
        }

        /// <summary>Колесо с диском и ступицей.</summary>
        static void Wheel(List<VehiclePart> parts, float x, float y, float w, float h)
        {
            Add(parts, x, y, w, h, G2.Tire);
            Add(parts, x, y, w * 0.52f, h * 0.48f, rimPaint);
            Add(parts, x, y, w * 0.2f, h * 0.18f, G2.Darken(rimPaint, 0.5f));
        }

        static void Wheels(List<VehiclePart> parts, float x, float y, float w, float h)
        {
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    Wheel(parts, sx * x, sy * y, w, h);
                }
            }
        }

        /// <summary>Грузовое колесо: крупная шина, небольшой стальной диск.</summary>
        static void TruckWheel(List<VehiclePart> parts, float x, float y, float w, float h)
        {
            Add(parts, x, y, w, h, G2.Tire);
            Add(parts, x, y, w * 0.5f, h * 0.42f, Steel);
            Add(parts, x, y, w * 0.28f, h * 0.22f, G2.Darken(Steel, 0.55f));
            Add(parts, x, y, w * 0.12f, h * 0.1f, Deep);
        }

        // ---------- Обычная легковушка ----------

        static void BuildCar(List<VehiclePart> parts, Color body)
        {
            Color darkBody = G2.Darken(body, 0.55f);
            Color panel = G2.Darken(body, 0.86f);
            Color shade = G2.Darken(body, 0.72f);

            GroundShadow(parts, 0.98f, 2.2f);
            Wheels(parts, 0.47f, 0.66f, 0.16f, 0.46f);

            // Кузов и пороги.
            Add(parts, 0f, 0f, 0.98f, 2.2f, body);
            Add(parts, -0.46f, -0.02f, 0.06f, 1.56f, shade);
            Add(parts, 0.46f, -0.02f, 0.06f, 1.56f, shade);

            // Бамперы, капот с швом и воздухозаборник.
            Add(parts, 0f, 1.07f, 0.9f, 0.09f, darkBody);
            Add(parts, 0f, -1.07f, 0.9f, 0.09f, darkBody);
            Add(parts, 0f, 0.8f, 0.72f, 0.42f, panel);
            Add(parts, 0f, 0.8f, 0.022f, 0.4f, shade);
            Add(parts, 0f, 0.54f, 0.5f, 0.06f, Dark);
            Add(parts, 0f, 1.115f, 0.36f, 0.045f, Dark);

            // Крыша в контрастном акценте и стёкла.
            Add(parts, 0f, 0.1f, 0.72f, 1.02f, accentPaint);
            Add(parts, 0f, 0.58f, 0.62f, 0.3f, G2.Glass);
            Add(parts, 0f, -0.64f, 0.58f, 0.24f, G2.Glass);
            Add(parts, -0.395f, 0.1f, 0.05f, 0.46f, G2.Glass);
            Add(parts, 0.395f, 0.1f, 0.05f, 0.46f, G2.Glass);

            // Зеркала с тёмным основанием и ручки дверей.
            Add(parts, -0.5f, 0.46f, 0.06f, 0.14f, Dark);
            Add(parts, 0.5f, 0.46f, 0.06f, 0.14f, Dark);
            Add(parts, -0.545f, 0.47f, 0.12f, 0.2f, body);
            Add(parts, 0.545f, 0.47f, 0.12f, 0.2f, body);
            Add(parts, -0.425f, -0.02f, 0.06f, 0.12f, Plate);
            Add(parts, 0.425f, -0.02f, 0.06f, 0.12f, Plate);

            // Фары, стопы и номер.
            Add(parts, -0.29f, 1.05f, 0.24f, 0.12f, Headlight);
            Add(parts, 0.29f, 1.05f, 0.24f, 0.12f, Headlight);
            Add(parts, -0.29f, 1.05f, 0.11f, 0.06f, HeadlightCore);
            Add(parts, 0.29f, 1.05f, 0.11f, 0.06f, HeadlightCore);
            Add(parts, 0f, -1.02f, 0.62f, 0.05f, G2.Tail);
            Add(parts, -0.29f, -1.05f, 0.22f, 0.1f, G2.Tail);
            Add(parts, 0.29f, -1.05f, 0.22f, 0.1f, G2.Tail);
            Add(parts, 0f, -1.12f, 0.2f, 0.06f, Plate);
        }

        // ---------- Хэтчбек ----------

        static void BuildHatchback(List<VehiclePart> parts, Color body)
        {
            Color darkBody = G2.Darken(body, 0.55f);
            Color panel = G2.Darken(body, 0.86f);
            Color shade = G2.Darken(body, 0.72f);

            GroundShadow(parts, 0.94f, 1.92f);
            Wheels(parts, 0.47f, 0.56f, 0.16f, 0.42f);

            // Короткий кузов с покатой кормой.
            Add(parts, 0f, 0f, 0.94f, 1.92f, body);
            Add(parts, -0.44f, 0f, 0.06f, 1.34f, shade);
            Add(parts, 0.44f, 0f, 0.06f, 1.34f, shade);
            Add(parts, 0f, 0.93f, 0.86f, 0.08f, darkBody);
            Add(parts, 0f, -0.93f, 0.86f, 0.08f, darkBody);
            Add(parts, 0f, 0.66f, 0.68f, 0.36f, panel);
            Add(parts, 0f, 0.66f, 0.022f, 0.34f, shade);
            Add(parts, 0f, -0.72f, 0.72f, 0.26f, panel);
            Add(parts, 0f, -0.72f, 0.5f, 0.06f, Dark);

            // Крыша, стёкла и стойки.
            Add(parts, 0f, 0.02f, 0.68f, 0.88f, accentPaint);
            Add(parts, 0f, 0.44f, 0.58f, 0.3f, G2.Glass);
            Add(parts, 0f, -0.48f, 0.54f, 0.3f, G2.Glass);
            Add(parts, -0.375f, 0f, 0.05f, 0.38f, G2.Glass);
            Add(parts, 0.375f, 0f, 0.05f, 0.38f, G2.Glass);

            // Зеркала и ручки.
            Add(parts, -0.48f, 0.34f, 0.06f, 0.13f, Dark);
            Add(parts, 0.48f, 0.34f, 0.06f, 0.13f, Dark);
            Add(parts, -0.52f, 0.35f, 0.11f, 0.18f, body);
            Add(parts, 0.52f, 0.35f, 0.11f, 0.18f, body);
            Add(parts, -0.405f, -0.12f, 0.06f, 0.11f, Plate);
            Add(parts, 0.405f, -0.12f, 0.06f, 0.11f, Plate);

            // Свет и номер.
            Add(parts, -0.28f, 0.91f, 0.23f, 0.11f, Headlight);
            Add(parts, 0.28f, 0.91f, 0.23f, 0.11f, Headlight);
            Add(parts, 0f, -0.88f, 0.2f, 0.09f, G2.Tail);
            Add(parts, -0.27f, -0.9f, 0.2f, 0.09f, G2.Tail);
            Add(parts, 0.27f, -0.9f, 0.2f, 0.09f, G2.Tail);
            Add(parts, 0f, -0.99f, 0.18f, 0.055f, Plate);
        }

        // ---------- Фургон ----------

        static void BuildVan(List<VehiclePart> parts, Color body)
        {
            Color darkBody = G2.Darken(body, 0.55f);
            Color panel = G2.Darken(body, 0.86f);
            Color shade = G2.Darken(body, 0.72f);

            GroundShadow(parts, 1.04f, 2.35f);
            Wheels(parts, 0.5f, 0.74f, 0.17f, 0.46f);

            // Высокий прямоугольный кузов.
            Add(parts, 0f, 0f, 1.04f, 2.35f, body);
            Add(parts, -0.49f, -0.02f, 0.06f, 1.72f, shade);
            Add(parts, 0.49f, -0.02f, 0.06f, 1.72f, shade);
            Add(parts, 0f, 1.14f, 0.98f, 0.09f, darkBody);
            Add(parts, 0f, -1.14f, 0.98f, 0.09f, darkBody);

            // Короткий капот и решётка.
            Add(parts, 0f, 0.85f, 0.8f, 0.32f, panel);
            Add(parts, 0f, 0.85f, 0.022f, 0.3f, shade);
            Add(parts, 0f, 1.05f, 0.56f, 0.06f, Dark);
            Add(parts, 0f, 0.9f, 0.34f, 0.045f, Dark);

            // Крыша фургона с рёбрами жёсткости.
            Add(parts, 0f, -0.3f, 0.86f, 1.5f, accentPaint);
            Add(parts, 0f, -0.75f, 0.86f, 0.035f, G2.Darken(accentPaint, 0.65f));
            Add(parts, 0f, -0.25f, 0.86f, 0.035f, G2.Darken(accentPaint, 0.65f));
            Add(parts, 0f, 0.25f, 0.86f, 0.035f, G2.Darken(accentPaint, 0.65f));

            // Лобовое и передние боковые стёкла.
            Add(parts, 0f, 0.66f, 0.7f, 0.3f, G2.Glass);
            Add(parts, -0.4f, 0.55f, 0.05f, 0.3f, G2.Glass);
            Add(parts, 0.4f, 0.55f, 0.05f, 0.3f, G2.Glass);

            // Задние двери: шов и ручки.
            Add(parts, 0f, -1.02f, 0.03f, 0.5f, darkBody);
            Add(parts, -0.16f, -0.86f, 0.08f, 0.04f, Plate);
            Add(parts, 0.16f, -0.86f, 0.08f, 0.04f, Plate);

            // Зеркала на ножках.
            Add(parts, -0.52f, 0.6f, 0.05f, 0.16f, Deep);
            Add(parts, 0.52f, 0.6f, 0.05f, 0.16f, Deep);
            Add(parts, -0.58f, 0.66f, 0.12f, 0.16f, body);
            Add(parts, 0.58f, 0.66f, 0.12f, 0.16f, body);

            // Фары, стопы и номер.
            Add(parts, -0.3f, 1.1f, 0.24f, 0.12f, Headlight);
            Add(parts, 0.3f, 1.1f, 0.24f, 0.12f, Headlight);
            Add(parts, 0f, -1.07f, 0.62f, 0.05f, G2.Tail);
            Add(parts, -0.3f, -1.1f, 0.22f, 0.1f, G2.Tail);
            Add(parts, 0.3f, -1.1f, 0.22f, 0.1f, G2.Tail);
            Add(parts, 0f, -1.19f, 0.2f, 0.06f, Plate);
        }

        // ---------- Пикап ----------

        static void BuildPickup(List<VehiclePart> parts, Color body)
        {
            Color darkBody = G2.Darken(body, 0.55f);
            Color panel = G2.Darken(body, 0.86f);
            Color shade = G2.Darken(body, 0.72f);
            Color bed = new Color(0.12f, 0.13f, 0.18f);

            GroundShadow(parts, 0.98f, 2.28f);
            Wheels(parts, 0.47f, 0.7f, 0.16f, 0.44f);

            // Кабина.
            Add(parts, 0f, 0.42f, 0.98f, 1.42f, body);
            Add(parts, -0.46f, 0.42f, 0.06f, 1f, shade);
            Add(parts, 0.46f, 0.42f, 0.06f, 1f, shade);
            Add(parts, 0f, 1.1f, 0.9f, 0.09f, darkBody);
            Add(parts, 0f, 0.94f, 0.74f, 0.3f, panel);
            Add(parts, 0f, 0.94f, 0.022f, 0.28f, shade);

            // Крыша и стёкла.
            Add(parts, 0f, 0.34f, 0.7f, 0.8f, accentPaint);
            Add(parts, 0f, 0.64f, 0.6f, 0.3f, G2.Glass);
            Add(parts, 0f, 0.02f, 0.56f, 0.24f, G2.Glass);
            Add(parts, -0.385f, 0.32f, 0.05f, 0.36f, G2.Glass);
            Add(parts, 0.385f, 0.32f, 0.05f, 0.36f, G2.Glass);

            // Зеркала и ручки.
            Add(parts, -0.5f, 0.56f, 0.06f, 0.13f, Dark);
            Add(parts, 0.5f, 0.56f, 0.06f, 0.13f, Dark);
            Add(parts, -0.54f, 0.57f, 0.11f, 0.18f, body);
            Add(parts, 0.54f, 0.57f, 0.11f, 0.18f, body);
            Add(parts, -0.415f, 0.22f, 0.06f, 0.11f, Plate);
            Add(parts, 0.415f, 0.22f, 0.06f, 0.11f, Plate);

            // Открытый кузов: тёмный пол, борта и задний борт.
            Add(parts, 0f, -0.88f, 0.92f, 0.78f, bed);
            Add(parts, 0f, -0.88f, 0.72f, 0.6f, G2.Darken(bed, 0.8f));
            Add(parts, -0.44f, -0.86f, 0.09f, 0.8f, body);
            Add(parts, 0.44f, -0.86f, 0.09f, 0.8f, body);
            Add(parts, -0.44f, -0.86f, 0.05f, 0.76f, shade);
            Add(parts, 0.44f, -0.86f, 0.05f, 0.76f, shade);
            Add(parts, 0f, -0.5f, 0.9f, 0.08f, darkBody);
            Add(parts, 0f, -1.24f, 0.92f, 0.12f, body);
            Add(parts, 0f, -1.24f, 0.92f, 0.04f, shade);

            // Груз в кузове: коробка с креплением.
            Add(parts, 0f, -0.95f, 0.5f, 0.4f, G2.Darken(G2.Cargo, 0.8f));
            Add(parts, 0f, -0.95f, 0.52f, 0.05f, G2.Darken(G2.Cargo, 0.62f));
            Add(parts, 0f, -0.95f, 0.05f, 0.42f, G2.Darken(G2.Cargo, 0.55f));

            // Свет и номера.
            Add(parts, -0.29f, 1.07f, 0.24f, 0.12f, Headlight);
            Add(parts, 0.29f, 1.07f, 0.24f, 0.12f, Headlight);
            Add(parts, -0.32f, -1.27f, 0.2f, 0.09f, G2.Tail);
            Add(parts, 0.32f, -1.27f, 0.2f, 0.09f, G2.Tail);
            Add(parts, 0f, -1.32f, 0.18f, 0.055f, Plate);
        }

        // ---------- Такси ----------

        static void BuildTaxi(List<VehiclePart> parts, Color body)
        {
            BuildCar(parts, body);

            // Шашка такси на крыше.
            Add(parts, 0f, 0.12f, 0.36f, 0.2f, new Color(0.06f, 0.07f, 0.1f));
            Add(parts, 0f, 0.12f, 0.3f, 0.13f, new Color(1f, 0.92f, 0.55f));

            // Шахматная полоса по обоим бортам.
            for (int i = 0; i < 7; i++)
            {
                float y = -0.62f + i * 0.17f;
                Color cell = i % 2 == 0 ? Plate : Dark;
                Add(parts, -0.495f, y, 0.05f, 0.11f, cell);
                Add(parts, 0.495f, y, 0.05f, 0.11f, cell);
            }
        }


        static void BuildPolice(List<VehiclePart> parts, Color body)
        {
            GroundShadow(parts, 0.98f, 2.2f);
            Wheels(parts, 0.47f, 0.66f, 0.16f, 0.46f);

            Add(parts, 0f, 0f, 0.98f, 2.2f, body);

            // Чёрные капот и багажник.
            Add(parts, 0f, 0.82f, 0.86f, 0.46f, Dark);
            Add(parts, 0f, -0.92f, 0.86f, 0.32f, Dark);

            // Синие полосы по бортам и белые двери.
            Add(parts, -0.45f, -0.05f, 0.07f, 1.6f, PoliceBlue);
            Add(parts, 0.45f, -0.05f, 0.07f, 1.6f, PoliceBlue);
            Add(parts, -0.395f, 0.02f, 0.05f, 0.4f, Plate);
            Add(parts, 0.395f, 0.02f, 0.05f, 0.4f, Plate);

            Add(parts, 0f, 0.12f, 0.72f, 1.02f, body);
            Add(parts, 0f, 0.62f, 0.62f, 0.3f, G2.Glass);
            Add(parts, 0f, -0.62f, 0.6f, 0.24f, G2.Glass);
            Add(parts, -0.395f, 0.12f, 0.05f, 0.46f, G2.Glass);
            Add(parts, 0.395f, 0.12f, 0.05f, 0.46f, G2.Glass);

            // Отбойник спереди.
            Add(parts, 0f, 1.15f, 0.9f, 0.07f, Dark);
            Add(parts, -0.3f, 1.08f, 0.06f, 0.16f, Dark);
            Add(parts, 0.3f, 1.08f, 0.06f, 0.16f, Dark);

            // Проблесковые маячки на крыше.
            Add(parts, 0f, 0.16f, 0.56f, 0.14f, Deep);
            Add(parts, -0.15f, 0.16f, 0.24f, 0.1f, new Color(1f, 0.12f, 0.18f));
            Add(parts, 0.15f, 0.16f, 0.24f, 0.1f, PoliceBlue);
            Add(parts, 0f, 0.16f, 0.05f, 0.1f, Plate);

            // Прожектор и зеркала.
            Add(parts, -0.46f, 0.5f, 0.1f, 0.1f, Headlight);
            Add(parts, -0.5f, 0.46f, 0.06f, 0.14f, Dark);
            Add(parts, 0.5f, 0.46f, 0.06f, 0.14f, Dark);
            Add(parts, -0.545f, 0.47f, 0.12f, 0.2f, body);
            Add(parts, 0.545f, 0.47f, 0.12f, 0.2f, body);

            Add(parts, -0.29f, 1.05f, 0.24f, 0.12f, Headlight);
            Add(parts, 0.29f, 1.05f, 0.24f, 0.12f, Headlight);
            Add(parts, 0f, -1.02f, 0.62f, 0.05f, G2.Tail);
            Add(parts, -0.29f, -1.05f, 0.22f, 0.1f, G2.Tail);
            Add(parts, 0.29f, -1.05f, 0.22f, 0.1f, G2.Tail);
            Add(parts, 0f, -1.12f, 0.2f, 0.06f, Plate);
        }

        // ---------- Красный спорткар ----------

        static void BuildFerrari(List<VehiclePart> parts, Color body)
        {
            Color darkBody = G2.Darken(body, 0.55f);
            Color shade = G2.Darken(body, 0.72f);

            GroundShadow(parts, 0.96f, 2.55f);
            Wheels(parts, 0.5f, 0.68f, 0.18f, 0.5f);

            // Кузов с вытянутым носом.
            Add(parts, 0f, 0f, 0.96f, 2.2f, body);
            Add(parts, 0f, 1.15f, 0.72f, 0.38f, body);
            Add(parts, 0f, 1.17f, 0.98f, 0.08f, Dark);

            // Гоночная полоса в контрастном акценте.
            Add(parts, 0f, 0.05f, 0.16f, 2.5f, accentPaint);

            // Воздухозаборники по бокам и жабры на капоте.
            Add(parts, -0.38f, -0.15f, 0.14f, 0.42f, Dark);
            Add(parts, 0.38f, -0.15f, 0.14f, 0.42f, Dark);
            Add(parts, -0.2f, 0.66f, 0.14f, 0.2f, Dark);
            Add(parts, 0.2f, 0.66f, 0.14f, 0.2f, Dark);

            // Стекло кабины, шлем и моторный отсек.
            Add(parts, 0f, 0.28f, 0.58f, 0.52f, G2.Glass);
            Add(parts, 0f, 0.22f, 0.2f, 0.2f, Helmet);
            Add(parts, 0f, -0.65f, 0.72f, 0.58f, darkBody);
            Add(parts, 0f, -0.53f, 0.5f, 0.035f, shade);
            Add(parts, 0f, -0.65f, 0.5f, 0.035f, shade);
            Add(parts, 0f, -0.77f, 0.5f, 0.035f, shade);

            // Антикрыло, пилон и торцевые пластины.
            Add(parts, 0f, -1.12f, 1.12f, 0.13f, G2.Darken(body, 0.45f));
            Add(parts, 0f, -0.99f, 0.08f, 0.2f, Deep);
            Add(parts, -0.55f, -1.05f, 0.07f, 0.26f, Dark);
            Add(parts, 0.55f, -1.05f, 0.07f, 0.26f, Dark);

            // Диффузор и выхлоп.
            Add(parts, 0f, -1.2f, 0.7f, 0.09f, Dark);
            Add(parts, -0.13f, -1.19f, 0.08f, 0.06f, Metal);
            Add(parts, 0.13f, -1.19f, 0.08f, 0.06f, Metal);

            // Зеркала на ножках.
            Add(parts, -0.52f, 0.36f, 0.05f, 0.1f, Dark);
            Add(parts, 0.52f, 0.36f, 0.05f, 0.1f, Dark);
            Add(parts, -0.56f, 0.4f, 0.1f, 0.12f, accentPaint);
            Add(parts, 0.56f, 0.4f, 0.1f, 0.12f, accentPaint);

            Add(parts, -0.28f, 1.3f, 0.26f, 0.1f, Headlight);
            Add(parts, 0.28f, 1.3f, 0.26f, 0.1f, Headlight);
            Add(parts, 0f, -1.04f, 0.56f, 0.05f, G2.Tail);
            Add(parts, -0.3f, -1.02f, 0.22f, 0.1f, G2.Tail);
            Add(parts, 0.3f, -1.02f, 0.22f, 0.1f, G2.Tail);
        }

        // ---------- Квадроцикл ----------

        static void BuildQuad(List<VehiclePart> parts, Color body)
        {
            Color shade = G2.Darken(body, 0.75f);

            GroundShadow(parts, 0.86f, 1.58f);

            // Колёса с дисками: на асфальте и в гараже их хорошо видно.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    Add(parts, sx * 0.52f, sy * 0.52f, 0.28f, 0.44f, Rubber);
                    Add(parts, sx * 0.52f, sy * 0.52f, 0.13f, 0.24f, rimPaint);
                    Add(parts, sx * 0.52f, sy * 0.52f, 0.05f, 0.1f, Deep);
                }
            }

            // Крылья над колёсами в контрастном акценте с рёбрами.
            Add(parts, -0.43f, 0.45f, 0.24f, 0.56f, accentPaint);
            Add(parts, 0.43f, 0.45f, 0.24f, 0.56f, accentPaint);
            Add(parts, -0.43f, 0.6f, 0.2f, 0.035f, Dark);
            Add(parts, 0.43f, 0.6f, 0.2f, 0.035f, Dark);
            Add(parts, -0.43f, 0.3f, 0.2f, 0.035f, Dark);
            Add(parts, 0.43f, 0.3f, 0.2f, 0.035f, Dark);

            // Кузов, решётка и багажники.
            Add(parts, 0f, 0f, 0.72f, 1.4f, body);
            Add(parts, 0f, 0.74f, 0.6f, 0.22f, Dark);
            Add(parts, 0f, -0.66f, 0.56f, 0.18f, Dark);
            Add(parts, 0f, 0.86f, 0.44f, 0.035f, shade);
            Add(parts, 0f, 0.8f, 0.44f, 0.035f, shade);
            Add(parts, 0f, 0.36f, 0.62f, 0.08f, Dark);
            Add(parts, 0f, 0.84f, 0.2f, 0.12f, Headlight);

            // Сиденье с прострочкой.
            Add(parts, 0f, -0.14f, 0.5f, 0.5f, Dark);
            Add(parts, 0f, -0.05f, 0.4f, 0.03f, accentPaint);

            // Гонщик: корпус, руки к рулю, шлем.
            Add(parts, -0.19f, -0.34f, 0.12f, 0.22f, Deep);
            Add(parts, 0.19f, -0.34f, 0.12f, 0.22f, Deep);
            Add(parts, 0f, 0.06f, 0.42f, 0.5f, RiderJacket);
            Add(parts, 0f, 0.06f, 0.09f, 0.46f, RiderStripe);
            Add(parts, 0f, 0.27f, 0.52f, 0.16f, RiderJacket);
            Add(parts, -0.25f, 0.45f, 0.1f, 0.44f, RiderJacket);
            Add(parts, 0.25f, 0.45f, 0.1f, 0.44f, RiderJacket);
            Add(parts, -0.28f, 0.66f, 0.12f, 0.1f, Dark);
            Add(parts, 0.28f, 0.66f, 0.12f, 0.1f, Dark);
            Add(parts, 0f, 0.36f, 0.32f, 0.3f, Helmet);
            Add(parts, 0f, 0.42f, 0.24f, 0.09f, Dark);

            Add(parts, -0.18f, -0.8f, 0.14f, 0.08f, G2.Tail);
            Add(parts, 0.18f, -0.8f, 0.14f, 0.08f, G2.Tail);
        }

        // ---------- Мотоцикл ----------

        static void BuildMotorcycle(List<VehiclePart> parts, Color body)
        {
            GroundShadow(parts, 0.42f, 1.95f);

            // Колёса, диски и крылья.
            Add(parts, 0f, 0.85f, 0.22f, 0.54f, Rubber);
            Add(parts, 0f, 0.85f, 0.09f, 0.3f, rimPaint);
            Add(parts, 0f, 0.86f, 0.3f, 0.28f, body);
            Add(parts, 0f, -0.78f, 0.24f, 0.58f, Rubber);
            Add(parts, 0f, -0.78f, 0.1f, 0.32f, rimPaint);
            Add(parts, 0f, -0.84f, 0.34f, 0.24f, body);

            // Вилка и руль.
            Add(parts, -0.09f, 0.6f, 0.04f, 0.5f, Metal);
            Add(parts, 0.09f, 0.6f, 0.04f, 0.5f, Metal);
            Add(parts, 0f, 0.55f, 0.72f, 0.07f, Dark);
            Add(parts, -0.33f, 0.55f, 0.1f, 0.1f, Deep);
            Add(parts, 0.33f, 0.55f, 0.1f, 0.1f, Deep);

            // Рама, бак и хвост.
            Add(parts, 0f, 0f, 0.34f, 1.5f, body);
            Add(parts, 0f, 0.18f, 0.42f, 0.42f, accentPaint);
            Add(parts, -0.15f, 0.18f, 0.05f, 0.34f, G2.Darken(accentPaint, 0.6f));
            Add(parts, 0.15f, 0.18f, 0.05f, 0.34f, G2.Darken(accentPaint, 0.6f));
            Add(parts, 0f, -0.36f, 0.34f, 0.44f, Dark);
            Add(parts, 0f, -0.62f, 0.26f, 0.16f, body);

            // Двигатель с рёбрами и выхлоп.
            Add(parts, 0f, -0.1f, 0.36f, 0.34f, Deep);
            Add(parts, 0f, -0.03f, 0.32f, 0.03f, Metal);
            Add(parts, 0f, -0.13f, 0.32f, 0.03f, Metal);
            Add(parts, 0.27f, -0.45f, 0.08f, 0.72f, Metal);
            Add(parts, 0.27f, -0.84f, 0.1f, 0.12f, Deep);

            // Гонщик: колени, корпус, руки на руле, шлем.
            Add(parts, -0.19f, -0.3f, 0.12f, 0.4f, Deep);
            Add(parts, 0.19f, -0.3f, 0.12f, 0.4f, Deep);
            Add(parts, 0f, -0.02f, 0.5f, 0.55f, RiderJacket);
            Add(parts, 0f, -0.02f, 0.08f, 0.5f, RiderStripe);
            Add(parts, 0f, 0.23f, 0.6f, 0.16f, RiderJacket);
            Add(parts, -0.28f, 0.4f, 0.1f, 0.4f, RiderJacket);
            Add(parts, 0.28f, 0.4f, 0.1f, 0.4f, RiderJacket);
            Add(parts, -0.3f, 0.55f, 0.12f, 0.09f, Dark);
            Add(parts, 0.3f, 0.55f, 0.12f, 0.09f, Dark);
            Add(parts, 0f, 0.34f, 0.34f, 0.3f, Helmet);
            Add(parts, 0f, 0.4f, 0.24f, 0.09f, Dark);
            Add(parts, 0f, 0.35f, 0.16f, 0.05f, G2.Glass);

            Add(parts, 0f, 1.0f, 0.16f, 0.1f, Headlight);
            Add(parts, 0f, -0.96f, 0.16f, 0.08f, G2.Tail);
            Add(parts, 0f, -1.02f, 0.14f, 0.06f, Plate);
        }

        // ---------- Болид ----------

        static void BuildFormula(List<VehiclePart> parts, Color body)
        {
            Color darkBody = G2.Darken(body, 0.62f);

            // Тень под открытыми колёсами и узким корпусом: сплошная плита
            // под болидом выглядела бы чёрным прямоугольником.
            GroundShadow(parts, 0.46f, 2.5f);
            Add(parts, -0.63f, 0.93f, 0.42f, 0.74f, Shadow);
            Add(parts, 0.63f, 0.93f, 0.42f, 0.74f, Shadow);
            Add(parts, -0.67f, -0.74f, 0.48f, 0.78f, Shadow);
            Add(parts, 0.67f, -0.74f, 0.48f, 0.78f, Shadow);

            // Колёса вынесены наружу, с дисками и цветными метками.
            Add(parts, -0.62f, 0.95f, 0.3f, 0.6f, Rubber);
            Add(parts, 0.62f, 0.95f, 0.3f, 0.6f, Rubber);
            Add(parts, -0.66f, -0.72f, 0.34f, 0.64f, Rubber);
            Add(parts, 0.66f, -0.72f, 0.34f, 0.64f, Rubber);

            Add(parts, -0.62f, 0.95f, 0.14f, 0.34f, rimPaint);
            Add(parts, 0.62f, 0.95f, 0.14f, 0.34f, rimPaint);
            Add(parts, -0.66f, -0.72f, 0.16f, 0.38f, rimPaint);
            Add(parts, 0.66f, -0.72f, 0.16f, 0.38f, rimPaint);
            Add(parts, -0.62f, 0.95f, 0.05f, 0.12f, accentPaint);
            Add(parts, 0.62f, 0.95f, 0.05f, 0.12f, accentPaint);
            Add(parts, -0.66f, -0.72f, 0.06f, 0.14f, accentPaint);
            Add(parts, 0.66f, -0.72f, 0.06f, 0.14f, accentPaint);

            // Рычаги подвески.
            Add(parts, -0.44f, 0.95f, 0.26f, 0.07f, Deep);
            Add(parts, 0.44f, 0.95f, 0.26f, 0.07f, Deep);
            Add(parts, -0.46f, -0.72f, 0.28f, 0.07f, Deep);
            Add(parts, 0.46f, -0.72f, 0.28f, 0.07f, Deep);

            // Переднее крыло и нос.
            Add(parts, 0f, 1.34f, 1.66f, 0.13f, G2.Darken(body, 0.65f));
            Add(parts, -0.83f, 1.32f, 0.05f, 0.26f, darkBody);
            Add(parts, 0.83f, 1.32f, 0.05f, 0.26f, darkBody);
            Add(parts, 0f, 0.9f, 0.28f, 0.9f, body);

            // Монокок и боковые понтоны.
            Add(parts, 0f, 0.02f, 0.62f, 2.25f, body);
            Add(parts, -0.4f, -0.22f, 0.3f, 0.9f, G2.Darken(body, 0.8f));
            Add(parts, 0.4f, -0.22f, 0.3f, 0.9f, G2.Darken(body, 0.8f));
            Add(parts, -0.4f, 0.1f, 0.16f, 0.26f, Deep);
            Add(parts, 0.4f, 0.1f, 0.16f, 0.26f, Deep);

            // Кокпит, шлем и дуга безопасности.
            Add(parts, 0f, 0.18f, 0.36f, 0.5f, G2.Glass);
            Add(parts, 0f, 0.12f, 0.2f, 0.2f, Helmet);
            Add(parts, 0f, 0.45f, 0.42f, 0.05f, Deep);
            Add(parts, -0.21f, 0.27f, 0.05f, 0.34f, Deep);
            Add(parts, 0.21f, 0.27f, 0.05f, 0.34f, Deep);

            // Заднее крыло с краями.
            Add(parts, 0f, -1.16f, 1.36f, 0.19f, G2.Darken(body, 0.6f));
            Add(parts, -0.68f, -1.12f, 0.08f, 0.3f, Dark);
            Add(parts, 0.68f, -1.12f, 0.08f, 0.3f, Dark);
            Add(parts, 0f, -1.09f, 0.9f, 0.04f, accentPaint);

            // Акценты в цвете кузова/краски.
            Add(parts, 0f, 0.55f, 0.1f, 0.6f, accentPaint);
            Add(parts, 0f, -0.55f, 0.1f, 0.3f, accentPaint);
            Add(parts, 0f, -0.62f, 0.08f, 0.66f, accentPaint);

            Add(parts, 0f, -1.27f, 0.08f, 0.06f, G2.Tail);
        }

        // ---------- Средний грузовик ----------

        static void BuildTruckMedium(List<VehiclePart> parts, Color body)
        {
            Color shade = G2.Darken(body, 0.7f);

            GroundShadow(parts, 1.4f, 3.35f);

            TruckWheel(parts, -0.62f, 1.12f, 0.18f, 0.54f);
            TruckWheel(parts, 0.62f, 1.12f, 0.18f, 0.54f);
            TruckWheel(parts, -0.62f, 0.05f, 0.18f, 0.54f);
            TruckWheel(parts, 0.62f, 0.05f, 0.18f, 0.54f);
            TruckWheel(parts, -0.62f, -1.05f, 0.18f, 0.54f);
            TruckWheel(parts, 0.62f, -1.05f, 0.18f, 0.54f);

            // Кабина.
            Add(parts, 0f, 1.32f, 1.24f, 1.05f, body);
            Add(parts, 0f, 1.42f, 1.04f, 0.4f, accentPaint);
            Add(parts, 0f, 1.7f, 1.02f, 0.2f, G2.Glass);
            Add(parts, -0.6f, 1.5f, 0.05f, 0.3f, G2.Glass);
            Add(parts, 0.6f, 1.5f, 0.05f, 0.3f, G2.Glass);

            // Решётка, бампер и фары.
            Add(parts, 0f, 1.78f, 0.9f, 0.05f, Deep);
            Add(parts, 0f, 1.72f, 0.9f, 0.04f, shade);
            Add(parts, 0f, 1.84f, 1.1f, 0.12f, Metal);
            Add(parts, -0.42f, 1.8f, 0.22f, 0.1f, Headlight);
            Add(parts, 0.42f, 1.8f, 0.22f, 0.1f, Headlight);

            // Зеркала на ножках.
            Add(parts, -0.65f, 1.62f, 0.05f, 0.2f, Deep);
            Add(parts, 0.65f, 1.62f, 0.05f, 0.2f, Deep);
            Add(parts, -0.72f, 1.7f, 0.13f, 0.09f, Metal);
            Add(parts, 0.72f, 1.7f, 0.13f, 0.09f, Metal);

            // Кузов с рёбрами и стойками.
            Add(parts, 0f, -0.55f, 1.3f, 1.9f, cargoPaint);
            Add(parts, 0f, 0.44f, 1.3f, 0.05f, Dark);
            Add(parts, 0f, 0.74f, 0.98f, 0.06f, Dark);
            Add(parts, 0f, -0.1f, 1.3f, 0.035f, G2.Darken(cargoPaint, 0.82f));
            Add(parts, 0f, -0.55f, 1.3f, 0.035f, G2.Darken(cargoPaint, 0.78f));
            Add(parts, 0f, -1.0f, 1.3f, 0.035f, G2.Darken(cargoPaint, 0.78f));
            Add(parts, -0.42f, -0.55f, 0.04f, 1.86f, G2.Darken(cargoPaint, 0.72f));
            Add(parts, 0.42f, -0.55f, 0.04f, 1.86f, G2.Darken(cargoPaint, 0.72f));
            Add(parts, 0f, -0.55f, 0.03f, 1.8f, G2.Darken(cargoPaint, 0.8f));

            // Задние двери: шов и ручки.
            Add(parts, 0f, -1.5f, 0.03f, 0.86f, G2.Darken(cargoPaint, 0.6f));
            Add(parts, -0.2f, -1.32f, 0.1f, 0.045f, Plate);
            Add(parts, 0.2f, -1.32f, 0.1f, 0.045f, Plate);

            // Сцепка: рама и седло вместо чёрного провала между кабиной и кузовом.
            Add(parts, 0f, 0.61f, 0.9f, 0.46f, G2.Darken(Metal, 0.42f));
            Add(parts, 0f, 0.61f, 0.16f, 0.6f, Deep);
            Add(parts, 0f, 0.61f, 0.5f, 0.05f, G2.Darken(Metal, 0.25f));

            // Боковые полосы кузова в цвете краски.
            Add(parts, -0.6f, -0.55f, 0.045f, 1.58f, accentPaint);
            Add(parts, 0.6f, -0.55f, 0.045f, 1.58f, accentPaint);

            // Топливный бак и брызговики.
            Add(parts, 0.65f, -0.5f, 0.18f, 0.5f, Metal);
            Add(parts, -0.62f, -1.34f, 0.16f, 0.08f, Deep);
            Add(parts, 0.62f, -1.34f, 0.16f, 0.08f, Deep);

            // Инструментальные боксы между колёсами.
            ToolBox(parts, -0.665f, 0.58f, 0.13f, 0.42f);
            ToolBox(parts, 0.665f, 0.58f, 0.13f, 0.42f);
            ToolBox(parts, -0.665f, -0.5f, 0.13f, 0.46f);

            // Габариты и стопы.
            Add(parts, -0.56f, 0.36f, 0.08f, 0.06f, Amber);
            Add(parts, 0.56f, 0.36f, 0.08f, 0.06f, Amber);
            Add(parts, -0.56f, -1.5f, 0.08f, 0.06f, Amber);
            Add(parts, 0.56f, -1.5f, 0.08f, 0.06f, Amber);
            Add(parts, -0.42f, -1.56f, 0.26f, 0.12f, G2.Tail);
            Add(parts, 0.42f, -1.56f, 0.26f, 0.12f, G2.Tail);
            Add(parts, 0f, -1.58f, 0.22f, 0.06f, Plate);
        }

        // ---------- Длинная фура ----------

        static void BuildTruckLong(List<VehiclePart> parts, Color body)
        {
            Color shade = G2.Darken(body, 0.7f);

            GroundShadow(parts, 1.44f, 4.3f);

            TruckWheel(parts, -0.64f, 1.86f, 0.2f, 0.56f);
            TruckWheel(parts, 0.64f, 1.86f, 0.2f, 0.56f);
            TruckWheel(parts, -0.64f, 0.92f, 0.2f, 0.56f);
            TruckWheel(parts, 0.64f, 0.92f, 0.2f, 0.56f);
            TruckWheel(parts, -0.64f, -0.92f, 0.2f, 0.56f);
            TruckWheel(parts, 0.64f, -0.92f, 0.2f, 0.56f);
            TruckWheel(parts, -0.64f, -1.62f, 0.2f, 0.56f);
            TruckWheel(parts, 0.64f, -1.62f, 0.2f, 0.56f);

            // Кабина.
            Add(parts, 0f, 1.9f, 1.26f, 1.0f, body);
            Add(parts, 0f, 2.0f, 1.06f, 0.42f, accentPaint);
            Add(parts, 0f, 2.26f, 1.04f, 0.2f, G2.Glass);
            Add(parts, -0.61f, 2.06f, 0.05f, 0.3f, G2.Glass);
            Add(parts, 0.61f, 2.06f, 0.05f, 0.3f, G2.Glass);

            // Решётка, бампер и фары.
            Add(parts, 0f, 2.34f, 0.92f, 0.05f, Deep);
            Add(parts, 0f, 2.28f, 0.92f, 0.04f, shade);
            Add(parts, 0f, 2.4f, 1.12f, 0.12f, Metal);
            Add(parts, -0.43f, 2.36f, 0.22f, 0.1f, Headlight);
            Add(parts, 0.43f, 2.36f, 0.22f, 0.1f, Headlight);

            // Зеркала.
            Add(parts, -0.66f, 2.16f, 0.05f, 0.2f, Deep);
            Add(parts, 0.66f, 2.16f, 0.05f, 0.2f, Deep);
            Add(parts, -0.73f, 2.24f, 0.13f, 0.09f, Metal);
            Add(parts, 0.73f, 2.24f, 0.13f, 0.09f, Metal);

            // Длинный прицеп с рёбрами.
            Add(parts, 0f, -0.42f, 1.36f, 2.78f, cargoPaint);
            Add(parts, 0f, 0.98f, 1.36f, 0.05f, Dark);
            Add(parts, 0f, 1.1f, 1.0f, 0.06f, Dark);
            Add(parts, 0f, 0.34f, 1.36f, 0.035f, G2.Darken(cargoPaint, 0.82f));
            Add(parts, 0f, -0.42f, 1.36f, 0.035f, G2.Darken(cargoPaint, 0.78f));
            Add(parts, 0f, -1.18f, 1.36f, 0.035f, G2.Darken(cargoPaint, 0.78f));
            Add(parts, -0.44f, -0.42f, 0.04f, 2.74f, G2.Darken(cargoPaint, 0.72f));
            Add(parts, 0.44f, -0.42f, 0.04f, 2.74f, G2.Darken(cargoPaint, 0.72f));
            Add(parts, 0f, -0.42f, 0.03f, 2.66f, G2.Darken(cargoPaint, 0.8f));

            // Задние двери прицепа: шов и ручки.
            Add(parts, 0f, -1.78f, 0.03f, 1.2f, G2.Darken(cargoPaint, 0.6f));
            Add(parts, -0.22f, -1.56f, 0.1f, 0.05f, Plate);
            Add(parts, 0.22f, -1.56f, 0.1f, 0.05f, Plate);

            // Сцепка: рама и седло вместо чёрного провала между кабиной и прицепом.
            Add(parts, 0f, 1.2f, 0.92f, 0.5f, G2.Darken(Metal, 0.42f));
            Add(parts, 0f, 1.2f, 0.16f, 0.66f, Deep);
            Add(parts, 0f, 1.2f, 0.52f, 0.05f, G2.Darken(Metal, 0.25f));

            // Боковые полосы прицепа в цвете краски.
            Add(parts, -0.63f, -0.42f, 0.045f, 2.46f, accentPaint);
            Add(parts, 0.63f, -0.42f, 0.045f, 2.46f, accentPaint);

            Add(parts, 0.66f, -0.6f, 0.18f, 0.52f, Metal);
            Add(parts, -0.64f, -1.92f, 0.18f, 0.08f, Deep);
            Add(parts, 0.64f, -1.92f, 0.18f, 0.08f, Deep);

            // Инструментальные боксы на бортах прицепа.
            ToolBox(parts, -0.68f, 0.32f, 0.13f, 0.46f);
            ToolBox(parts, 0.68f, 0.32f, 0.13f, 0.46f);
            ToolBox(parts, -0.68f, -0.32f, 0.13f, 0.42f);

            Add(parts, -0.58f, 0.9f, 0.08f, 0.06f, Amber);
            Add(parts, 0.58f, 0.9f, 0.08f, 0.06f, Amber);
            Add(parts, -0.58f, -1.84f, 0.08f, 0.06f, Amber);
            Add(parts, 0.58f, -1.84f, 0.08f, 0.06f, Amber);
            Add(parts, -0.44f, -1.82f, 0.28f, 0.12f, G2.Tail);
            Add(parts, 0.44f, -1.82f, 0.28f, 0.12f, G2.Tail);
            Add(parts, 0f, -1.86f, 0.24f, 0.07f, Plate);
        }
    }
}
