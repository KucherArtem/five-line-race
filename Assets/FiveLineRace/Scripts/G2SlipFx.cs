using System.Collections.Generic;
using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Ветер вокруг машины во время слипстрима: несколько тонких полос
    /// проносятся назад и создают ощущение плотного потока воздуха.
    /// </summary>
    public class SlipFx2D : MonoBehaviour
    {
        Transform root;
        readonly List<Transform> streaks = new List<Transform>();
        readonly List<float> phases = new List<float>();

        public void Build(Transform parent)
        {
            if (root != null) Destroy(root.gameObject);

            var go = new GameObject("SlipFx");
            root = go.transform;
            root.SetParent(parent, false);

            for (int i = 0; i < 12; i++)
            {
                int pair = i / 2;
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (0.85f + 0.22f * (pair % 3));
                float y = -1.2f + (pair % 6) * 0.9f;

                var streak = G2Quad.Create(root, "Streak" + i, x, y, 0.055f, 1.15f,
                    i % 3 == 0
                        ? new Color(1f, 1f, 1f)
                        : new Color(0.62f, 0.94f, 1f), 0.35f);

                streaks.Add(streak.transform);
                phases.Add(0.17f * i);
            }

            root.gameObject.SetActive(false);
        }

        public void SetActive(bool on)
        {
            if (root != null) root.gameObject.SetActive(on);
        }

        void Update()
        {
            if (root == null || !root.gameObject.activeSelf) return;

            float dt = Time.deltaTime;
            for (int i = 0; i < streaks.Count; i++)
            {
                Transform streak = streaks[i];
                if (streak == null) continue;

                Vector3 p = streak.localPosition;
                p.y -= (10.5f + (i % 4) * 1.2f) * dt;
                if (p.y < -1.8f) p.y = 4.2f + phases[i];
                streak.localPosition = p;
            }
        }
    }
}
