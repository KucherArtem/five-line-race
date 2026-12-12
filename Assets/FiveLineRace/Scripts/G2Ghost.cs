using System;
using System.Collections.Generic;
using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Запись траектории лучшего заезда: через равные промежутки времени
    /// запоминаем пройденный путь и положение машины в полосе.
    /// Воспроизведение идёт по тому же времени, поэтому призрак
    /// «едет» с темпом лучшего заезда.
    /// </summary>
    public class GhostRecorder
    {
        public const float SampleDt = 0.08f;
        public const int MaxSamples = 4000;

        readonly List<ushort> distanceCm = new List<ushort>();
        readonly List<byte> lanes = new List<byte>();
        readonly int carId;

        float timer;
        float lastDistance;
        bool full;

        public GhostRecorder(int carId)
        {
            this.carId = carId;
            distanceCm.Add(0);
            lanes.Add(Quantize(0f));
        }

        /// <summary>Есть ли смысл сохранять запись (пара секунд заезда и больше).</summary>
        public bool HasData
        {
            get { return distanceCm.Count > 8; }
        }

        public void Sample(float dt, float distance, float laneX)
        {
            if (full || dt <= 0f) return;

            timer += dt;
            while (timer >= SampleDt)
            {
                timer -= SampleDt;

                float meters = Mathf.Max(0f, distance - lastDistance);
                int cm = Mathf.Clamp(Mathf.RoundToInt(meters * 100f), 0, 65535);

                distanceCm.Add((ushort)cm);
                lanes.Add(Quantize(laneX));
                lastDistance = distance;

                if (distanceCm.Count >= MaxSamples)
                {
                    full = true;
                    break;
                }
            }
        }

        /// <summary>Смещение в полосе (-5.5…5.5) упаковываем в один байт.</summary>
        public static byte Quantize(float laneX)
        {
            float k = (Mathf.Clamp(laneX, -5.5f, 5.5f) + 5.5f) / 11f;
            return (byte)Mathf.Clamp(Mathf.RoundToInt(k * 255f), 0, 255);
        }

        public static float Dequantize(byte packed)
        {
            return (packed / 255f) * 11f - 5.5f;
        }

        public byte[] ToBytes()
        {
            int count = distanceCm.Count;
            byte[] data = new byte[4 + count * 3];
            data[0] = 1;                       // версия формата
            data[1] = (byte)carId;             // чей силуэт у призрака
            data[2] = (byte)(count & 0xFF);
            data[3] = (byte)((count >> 8) & 0xFF);

            int p = 4;
            for (int i = 0; i < count; i++)
            {
                data[p++] = (byte)(distanceCm[i] & 0xFF);
                data[p++] = (byte)((distanceCm[i] >> 8) & 0xFF);
                data[p++] = lanes[i];
            }

            return data;
        }
    }

    /// <summary>
    /// Готовый призрак: массив точек «время → путь и полоса».
    /// </summary>
    public class GhostTrack
    {
        public readonly int CarId;
        readonly float[] lanes;
        readonly float[] distances;

        GhostTrack(int carId, float[] lanes, float[] distances)
        {
            CarId = carId;
            this.lanes = lanes;
            this.distances = distances;
        }

        public static GhostTrack FromBytes(byte[] data)
        {
            if (data == null || data.Length < 7 || data[0] != 1) return null;

            int carId = data[1];
            int count = data[2] | (data[3] << 8);
            if (count < 5 || data.Length < 4 + count * 3) return null;

            var distances = new float[count];
            var lanes = new float[count];

            int p = 4;
            float total = 0f;
            for (int i = 0; i < count; i++)
            {
                int deltaCm = data[p] | (data[p + 1] << 8);
                p += 2;

                total += deltaCm / 100f;
                distances[i] = total;
                lanes[i] = GhostRecorder.Dequantize(data[p++]);
            }

            return new GhostTrack(carId, lanes, distances);
        }

        /// <summary>Положение призрака на момент времени заезда.</summary>
        public void Evaluate(float time, out float distance, out float laneX)
        {
            int count = lanes.Length;
            if (count == 0)
            {
                distance = 0f;
                laneX = 0f;
                return;
            }

            float f = Mathf.Clamp(time / GhostRecorder.SampleDt, 0f, count - 1f);
            int index = Mathf.FloorToInt(f);

            if (index >= count - 1)
            {
                distance = distances[count - 1];
                laneX = lanes[count - 1];
                return;
            }

            float k = f - index;
            distance = Mathf.Lerp(distances[index], distances[index + 1], k);
            laneX = Mathf.Lerp(lanes[index], lanes[index + 1], k);
        }
    }

    /// <summary>Сохранение призрака лучшего заезда в PlayerPrefs.</summary>
    public static class G2Ghost
    {
        const string DataKey = "FiveLineRace.Ghost";
        const string BestKey = "FiveLineRace.GhostBest";

        public static GhostTrack Load(int best)
        {
            if (best <= 0) return null;
            if (PlayerPrefs.GetInt(BestKey, 0) != best) return null;

            string raw = PlayerPrefs.GetString(DataKey, string.Empty);
            if (string.IsNullOrEmpty(raw)) return null;

            try
            {
                return GhostTrack.FromBytes(Convert.FromBase64String(raw));
            }
            catch
            {
                return null;
            }
        }

        public static void Save(GhostRecorder recorder, int best)
        {
            if (recorder == null || !recorder.HasData) return;

            PlayerPrefs.SetInt(BestKey, best);
            PlayerPrefs.SetString(DataKey, Convert.ToBase64String(recorder.ToBytes()));
            PlayerPrefs.Save();
        }
    }
}
