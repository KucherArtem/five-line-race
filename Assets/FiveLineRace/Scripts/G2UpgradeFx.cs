using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Короткая анимация на машине после выбора карточки усиления.
    /// У каждой карточки свой рисунок: золотые монеты слетаются к машине,
    /// зелёные плюсы поднимаются вверх, вокруг спеца вспыхивают молнии,
    /// раскрывается синий купол щита или над машиной появляется «×2».
    /// </summary>
    public class UpgradeFx2D : MonoBehaviour
    {
        const float Duration = 1.2f;

        Transform root;
        Transform[] groups;
        UpgradeKind kind;
        float time;
        bool playing;

        float halfX;
        float halfY;

        // Магнит: сходящиеся монеты и сжимающееся кольцо.
        Transform[] magnetCoins;
        Transform magnetRing;

        // +1 жизнь: поднимающиеся плюсы и зелёная волна.
        Transform[] lifePluses;
        Transform lifeRing;

        // Быстрый спец: вращающееся кольцо и молнии по бокам.
        Transform fastRing;
        Transform[] fastBolts;

        // Неуязвимость: внешний купол и вращающийся внутренний ромб.
        Transform shieldOuter;
        Transform shieldInner;
        Transform[] shieldSparks;

        // Двойные очки: «×2» над машиной и розовые искры.
        Transform scoreSymbol;
        Transform[] scoreSparks;

        /// <summary>Привязывает эффект к новой машине игрока.</summary>
        public void Bind(Transform carVisual, CarSkin skin)
        {
            if (root != null)
            {
                root.gameObject.SetActive(false);
                Destroy(root.gameObject);
            }

            halfX = skin.HalfX;
            halfY = skin.HalfY;
            playing = false;
            time = 0f;

            var go = new GameObject("UpgradeFx");
            root = go.transform;
            root.SetParent(transform, false);
            groups = new Transform[5];

            BuildMagnet(Group("Magnet", UpgradeKind.Magnet));
            BuildLife(Group("Life", UpgradeKind.ExtraLife));
            BuildFast(Group("Fast", UpgradeKind.FastCooldown));
            BuildShield(Group("Shield", UpgradeKind.Invulnerable));
            BuildScore(Group("Score", UpgradeKind.DoubleScore));

            root.gameObject.SetActive(false);
        }

        /// <summary>Запускает анимацию выбранной карточки.</summary>
        public void Play(UpgradeKind value)
        {
            if (root == null) return;

            kind = value;
            time = 0f;
            playing = true;

            for (int i = 0; i < groups.Length; i++)
            {
                if (groups[i] != null) groups[i].gameObject.SetActive(i == (int)value);
            }

            ResetVisuals();
            root.gameObject.SetActive(true);
        }

        /// <summary>Убирает эффект при аварии, выходе или новом заезде.</summary>
        public void Clear()
        {
            playing = false;
            time = 0f;
            if (root != null) root.gameObject.SetActive(false);
        }

        Transform Group(string name, UpgradeKind value)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            groups[(int)value] = go.transform;
            return go.transform;
        }

        void BuildMagnet(Transform group)
        {
            Color gold = new Color(1f, 0.78f, 0.2f);
            magnetRing = new GameObject("Ring").transform;
            magnetRing.SetParent(group, false);
            Ring(magnetRing, halfX + 0.55f, halfY + 0.55f, 0.09f, gold);

            magnetCoins = new Transform[8];
            for (int i = 0; i < magnetCoins.Length; i++)
            {
                GameObject coin = G2Quad.CreateRotated(group, "Coin" + i, 0f, 0f,
                    0.22f, 45f, gold, -0.24f);
                magnetCoins[i] = coin.transform;
            }
        }

        void BuildLife(Transform group)
        {
            Color green = new Color(0.42f, 0.96f, 0.52f);
            lifeRing = new GameObject("Ring").transform;
            lifeRing.SetParent(group, false);
            Ring(lifeRing, halfX + 0.62f, halfY + 0.62f, 0.1f, green);

            lifePluses = new Transform[3];
            for (int i = 0; i < lifePluses.Length; i++)
            {
                var plus = new GameObject("Plus" + i).transform;
                plus.SetParent(group, false);
                G2Quad.Create(plus, "H", 0f, 0f, 0.44f, 0.1f, green, -0.24f);
                G2Quad.Create(plus, "V", 0f, 0f, 0.1f, 0.44f, green, -0.24f);
                lifePluses[i] = plus;
            }
        }

        void BuildFast(Transform group)
        {
            Color cyan = new Color(0.2f, 0.9f, 1f);
            fastRing = new GameObject("Ring").transform;
            fastRing.SetParent(group, false);
            Ring(fastRing, halfX + 0.68f, halfY + 0.68f, 0.09f, cyan);

            fastBolts = new Transform[2];
            for (int i = 0; i < fastBolts.Length; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var bolt = new GameObject("Bolt" + i).transform;
                bolt.SetParent(group, false);
                bolt.localPosition = new Vector3(side * (halfX + 0.8f), 0f, 0f);

                Zig(bolt, 0f, 0.24f, 28f, cyan);
                Zig(bolt, side * 0.1f, 0f, -28f, cyan);
                Zig(bolt, 0f, -0.24f, 28f, cyan);
                fastBolts[i] = bolt;
            }
        }

        void BuildShield(Transform group)
        {
            Color blue = new Color(0.38f, 0.72f, 1f);
            Color light = new Color(0.78f, 0.92f, 1f);

            shieldOuter = new GameObject("Outer").transform;
            shieldOuter.SetParent(group, false);
            Ring(shieldOuter, halfX + 0.38f, halfY + 0.38f, 0.1f, blue);

            shieldInner = new GameObject("Inner").transform;
            shieldInner.SetParent(group, false);
            Ring(shieldInner, halfX + 0.1f, halfY + 0.1f, 0.07f, light);
            shieldInner.localRotation = Quaternion.Euler(0f, 0f, 45f);

            shieldSparks = new Transform[4];
            float sx = halfX + 0.42f;
            float sy = halfY + 0.42f;
            shieldSparks[0] = Spark(group, "SparkTL", -sx, sy, blue);
            shieldSparks[1] = Spark(group, "SparkTR", sx, sy, blue);
            shieldSparks[2] = Spark(group, "SparkBL", -sx, -sy, blue);
            shieldSparks[3] = Spark(group, "SparkBR", sx, -sy, blue);
        }

        void BuildScore(Transform group)
        {
            Color pink = new Color(1f, 0.35f, 0.72f);
            scoreSymbol = new GameObject("Symbol").transform;
            scoreSymbol.SetParent(group, false);

            // Знак «×».
            Bar(scoreSymbol, "CrossA", -0.42f, 0.98f, 0.5f, 0.1f, 45f, pink);
            Bar(scoreSymbol, "CrossB", -0.42f, 0.98f, 0.5f, 0.1f, -45f, pink);

            // Цифра «2» из пяти прямоугольников.
            Bar(scoreSymbol, "TwoTop", 0.38f, 1.28f, 0.44f, 0.1f, 0f, pink);
            Bar(scoreSymbol, "TwoRight", 0.58f, 1.13f, 0.1f, 0.24f, 0f, pink);
            Bar(scoreSymbol, "TwoMid", 0.38f, 0.98f, 0.44f, 0.1f, 0f, pink);
            Bar(scoreSymbol, "TwoLeft", 0.18f, 0.83f, 0.1f, 0.24f, 0f, pink);
            Bar(scoreSymbol, "TwoBottom", 0.38f, 0.68f, 0.44f, 0.1f, 0f, pink);

            scoreSparks = new Transform[5];
            for (int i = 0; i < scoreSparks.Length; i++)
            {
                scoreSparks[i] = Spark(group, "ScoreSpark" + i, 0f, 0f, pink);
            }
        }

        void Ring(Transform parent, float hw, float hh, float thickness, Color color)
        {
            G2Quad.Create(parent, "Top", 0f, hh, hw * 2f, thickness, color, -0.22f);
            G2Quad.Create(parent, "Bottom", 0f, -hh, hw * 2f, thickness, color, -0.22f);
            G2Quad.Create(parent, "Left", -hw, 0f, thickness, hh * 2f, color, -0.22f);
            G2Quad.Create(parent, "Right", hw, 0f, thickness, hh * 2f, color, -0.22f);
        }

        void Zig(Transform parent, float x, float y, float angle, Color color)
        {
            GameObject bar = G2Quad.Create(parent, "Zig", x, y, 0.12f, 0.36f, color, -0.24f);
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        Transform Spark(Transform parent, string name, float x, float y, Color color)
        {
            GameObject spark = G2Quad.CreateRotated(parent, name, x, y, 0.14f, 45f, color, -0.24f);
            return spark.transform;
        }

        void Bar(Transform parent, string name, float x, float y, float w, float h,
            float angle, Color color)
        {
            GameObject bar = G2Quad.Create(parent, name, x, y, w, h, color, -0.24f);
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        void ResetVisuals()
        {
            if (magnetRing != null)
            {
                magnetRing.localScale = Vector3.one;
                magnetRing.gameObject.SetActive(true);
            }
            if (magnetCoins != null)
            {
                for (int i = 0; i < magnetCoins.Length; i++)
                {
                    Transform coin = magnetCoins[i];
                    if (coin == null) continue;

                    float angle = i * Mathf.PI * 2f / magnetCoins.Length;
                    coin.localPosition = new Vector3(
                        Mathf.Cos(angle) * 1.9f,
                        Mathf.Sin(angle) * 1.9f * 1.15f,
                        0f);
                    coin.localScale = new Vector3(0.22f, 0.22f, 1f);
                    coin.gameObject.SetActive(true);
                }
            }

            if (lifeRing != null)
            {
                lifeRing.localScale = Vector3.one;
                lifeRing.gameObject.SetActive(true);
            }
            if (lifePluses != null)
            {
                for (int i = 0; i < lifePluses.Length; i++)
                {
                    Transform plus = lifePluses[i];
                    if (plus == null) continue;

                    plus.localPosition = new Vector3((i - 1) * 0.62f, -0.35f, 0f);
                    plus.localScale = Vector3.one;
                    plus.gameObject.SetActive(true);
                }
            }

            if (fastRing != null)
            {
                fastRing.localRotation = Quaternion.identity;
                fastRing.localScale = Vector3.one;
                fastRing.gameObject.SetActive(true);
            }
            if (fastBolts != null)
            {
                for (int i = 0; i < fastBolts.Length; i++)
                {
                    if (fastBolts[i] != null) fastBolts[i].gameObject.SetActive(true);
                }
            }

            if (shieldOuter != null)
            {
                shieldOuter.localScale = Vector3.one;
                shieldOuter.gameObject.SetActive(true);
            }
            if (shieldInner != null)
            {
                shieldInner.localRotation = Quaternion.Euler(0f, 0f, 45f);
                shieldInner.localScale = Vector3.one;
                shieldInner.gameObject.SetActive(true);
            }
            ResetArray(shieldSparks, 0.14f, true);

            if (scoreSymbol != null)
            {
                scoreSymbol.localPosition = new Vector3(0f, halfY + 0.55f, 0f);
                scoreSymbol.localRotation = Quaternion.identity;
                scoreSymbol.localScale = Vector3.one;
                scoreSymbol.gameObject.SetActive(true);
            }
            if (scoreSparks != null)
            {
                for (int i = 0; i < scoreSparks.Length; i++)
                {
                    Transform spark = scoreSparks[i];
                    if (spark == null) continue;

                    float angle = i * Mathf.PI * 2f / scoreSparks.Length;
                    spark.localPosition = new Vector3(
                        Mathf.Cos(angle) * 0.5f,
                        Mathf.Sin(angle) * 0.5f * 0.9f + halfY * 0.35f,
                        0f);
                    spark.localScale = new Vector3(0.14f, 0.14f, 1f);
                    spark.gameObject.SetActive(true);
                }
            }
        }

        static void ResetArray(Transform[] parts, float scale, bool active)
        {
            if (parts == null) return;
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null) continue;
                parts[i].localScale = new Vector3(scale, scale, 1f);
                parts[i].gameObject.SetActive(active);
            }
        }

        void Update()
        {
            if (!playing) return;

            time += Time.deltaTime;

            switch (kind)
            {
                case UpgradeKind.Magnet: AnimateMagnet(); break;
                case UpgradeKind.ExtraLife: AnimateLife(); break;
                case UpgradeKind.FastCooldown: AnimateFast(); break;
                case UpgradeKind.Invulnerable: AnimateShield(); break;
                case UpgradeKind.DoubleScore: AnimateScore(); break;
            }

            if (time >= Duration) Clear();
        }

        void AnimateMagnet()
        {
            float wave = Mathf.Repeat(time * 1.7f, 1f);
            if (magnetRing != null)
            {
                float s = Mathf.Lerp(1.25f, 0.55f, wave);
                magnetRing.localScale = new Vector3(s, s, 1f);
            }

            for (int i = 0; i < magnetCoins.Length; i++)
            {
                Transform coin = magnetCoins[i];
                if (coin == null) continue;

                float p = Mathf.Repeat(time * 1.35f + i / (float)magnetCoins.Length, 1f);
                float radius = Mathf.Lerp(1.9f, 0.32f, p);
                float angle = i * Mathf.PI * 2f / magnetCoins.Length + time * 2.4f;
                coin.localPosition = new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius * 1.15f,
                    0f);

                float s = Mathf.Lerp(1.1f, 0.5f, p);
                coin.localScale = new Vector3(0.22f * s, 0.22f * s, 1f);
                coin.gameObject.SetActive(p < 0.94f);
            }
        }

        void AnimateLife()
        {
            if (lifeRing != null)
            {
                float k = Mathf.Clamp01(time / 0.5f);
                float s = Mathf.Lerp(0.6f, 1.18f, k);
                lifeRing.localScale = new Vector3(s, s, 1f);
                lifeRing.gameObject.SetActive(time < 0.55f);
            }

            for (int i = 0; i < lifePluses.Length; i++)
            {
                Transform plus = lifePluses[i];
                if (plus == null) continue;

                float p = Mathf.Repeat(time * 1.15f + i * 0.28f, 1f);
                plus.localPosition = new Vector3(
                    (i - 1) * 0.62f,
                    Mathf.Lerp(-0.35f, halfY + 1.1f, p),
                    0f);

                float s = 0.65f + 0.5f * Mathf.Sin(p * Mathf.PI);
                plus.localScale = new Vector3(s, s, 1f);
                plus.gameObject.SetActive(p < 0.93f);
            }
        }

        void AnimateFast()
        {
            if (fastRing != null)
            {
                fastRing.localRotation = Quaternion.Euler(0f, 0f, -time * 540f);
                float s = 1f + 0.08f * Mathf.Sin(time * 18f);
                fastRing.localScale = new Vector3(s, s, 1f);
            }

            for (int i = 0; i < fastBolts.Length; i++)
            {
                Transform bolt = fastBolts[i];
                if (bolt == null) continue;

                float side = i == 0 ? -1f : 1f;
                bolt.localPosition = new Vector3(
                    side * (halfX + 0.8f),
                    0.12f * Mathf.Sin(time * 22f + i * 1.7f),
                    0f);

                bool on = Mathf.Repeat(time + i * 0.05f, 0.16f) < 0.12f;
                bolt.gameObject.SetActive(on);
            }
        }

        void AnimateShield()
        {
            float open = Mathf.Clamp01(time / 0.22f);
            float pulse = 1f + 0.04f * Mathf.Sin(time * 14f);
            float s = Mathf.Lerp(0.55f, 1f, open) * pulse;

            if (shieldOuter != null) shieldOuter.localScale = new Vector3(s, s, 1f);

            if (shieldInner != null)
            {
                shieldInner.localRotation = Quaternion.Euler(0f, 0f, 45f + time * 85f);
                float inner = 1f + 0.06f * Mathf.Sin(time * 11f + 0.8f);
                shieldInner.localScale = new Vector3(inner, inner, 1f);
            }

            for (int i = 0; i < shieldSparks.Length; i++)
            {
                if (shieldSparks[i] == null) continue;
                bool on = Mathf.Repeat(time + i * 0.07f, 0.18f) < 0.11f;
                shieldSparks[i].gameObject.SetActive(on);
            }
        }

        void AnimateScore()
        {
            float k = Mathf.Clamp01(time / 0.32f);

            if (scoreSymbol != null)
            {
                float rise = Mathf.Lerp(-0.35f, 0f, k);
                scoreSymbol.localPosition = new Vector3(0f, halfY + 0.55f + rise, 0f);
                float s = Mathf.Lerp(0.45f, 1.15f, k);
                scoreSymbol.localScale = new Vector3(s, s, 1f);
                scoreSymbol.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 6f) * 4f);
            }

            for (int i = 0; i < scoreSparks.Length; i++)
            {
                Transform spark = scoreSparks[i];
                if (spark == null) continue;

                float p = Mathf.Repeat(time * 1.5f + i * 0.17f, 1f);
                float radius = Mathf.Lerp(0.5f, halfY + 0.9f, p);
                float angle = i * Mathf.PI * 2f / scoreSparks.Length + time * 1.8f;
                spark.localPosition = new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius * 0.9f + halfY * 0.35f,
                    0f);

                float s = 1f - 0.55f * p;
                spark.localScale = new Vector3(0.14f * s, 0.14f * s, 1f);
                spark.gameObject.SetActive(p < 0.9f);
            }
        }
    }
}
