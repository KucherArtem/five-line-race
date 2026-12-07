using System.Collections.Generic;
using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Короткие визуальные эффекты способностей вокруг машины игрока:
    /// мигалка, пламя нитро, броня, замедление и таран. Сами эффекты —
    /// те же плоские прямоугольники, что и вся остальная графика.
    /// </summary>
    public class AbilityFx2D : MonoBehaviour
    {
        AbilityKind kind;
        Transform root;
        Transform spinRoot;
        readonly List<GameObject> parts = new List<GameObject>();

        GameObject sirenRed;
        GameObject sirenBlue;
        GameObject[] nitroOuter;
        GameObject[] nitroInner;
        float nitroOuterW, nitroOuterH;
        float nitroInnerW, nitroInnerH;

        bool active;
        float time;

        public void Bind(Transform carVisual, CarSkin skin)
        {
            kind = G2Ability.Of(skin.Kind);
            Build(skin);
        }

        /// <summary>Включает или выключает эффект текущей способности.</summary>
        public void Set(AbilityKind value, bool on)
        {
            if (on) kind = value;
            active = on;
            time = 0f;

            if (root != null)
            {
                root.localScale = Vector3.one;
                root.localRotation = Quaternion.identity;
                root.gameObject.SetActive(on);
            }

            HideAll();
            if (on) ShowAll();
        }

        public void Clear()
        {
            Set(kind, false);
        }

        void Build(CarSkin skin)
        {
            if (root != null)
            {
                root.gameObject.SetActive(false);
                Destroy(root.gameObject);
            }

            parts.Clear();
            sirenRed = null;
            sirenBlue = null;
            nitroOuter = null;
            nitroInner = null;
            spinRoot = null;

            var go = new GameObject("AbilityFx");
            root = go.transform;
            root.SetParent(transform, false);

            switch (kind)
            {
                case AbilityKind.Siren: BuildSiren(skin); break;
                case AbilityKind.Nitro: BuildNitro(skin); break;
                case AbilityKind.Shield: BuildShield(skin); break;
                case AbilityKind.SlowMo: BuildSlowMo(skin); break;
                case AbilityKind.Ram: BuildRam(skin); break;
            }

            root.gameObject.SetActive(false);
        }

        void BuildSiren(CarSkin skin)
        {
            // Фонари на крыше: две крупные секции, мигают по очереди.
            // Размер заметно больше «родной» полоски, чтобы способность
            // читалась даже на маленьком экране телефона.
            sirenRed = Part("SirenRed", -0.26f, 0.15f, 0.54f, 0.46f,
                new Color(1f, 0.1f, 0.16f));
            sirenBlue = Part("SirenBlue", 0.26f, 0.15f, 0.54f, 0.46f,
                new Color(0.1f, 0.4f, 1f));
            Part("SirenBarL", -0.62f, 0.15f, 0.06f, 0.54f,
                new Color(0.8f, 0.86f, 0.96f));
            Part("SirenBarR", 0.62f, 0.15f, 0.06f, 0.54f,
                new Color(0.8f, 0.86f, 0.96f));
        }

        void BuildNitro(CarSkin skin)
        {
            float y = -skin.HalfY - 0.32f;
            nitroOuterW = 0.24f;
            nitroOuterH = 0.72f;
            nitroInnerW = 0.12f;
            nitroInnerH = 0.4f;

            nitroOuter = new GameObject[2];
            nitroInner = new GameObject[2];

            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.26f : 0.26f;
                nitroOuter[i] = Part("NitroOuter" + i, x, y, nitroOuterW, nitroOuterH,
                    new Color(1f, 0.48f, 0.1f));
                nitroInner[i] = Part("NitroInner" + i, x, y + 0.08f, nitroInnerW, nitroInnerH,
                    new Color(1f, 0.92f, 0.45f));
            }
        }

        void BuildShield(CarSkin skin)
        {
            float hw = skin.HalfX + 0.2f;
            float hh = skin.HalfY + 0.2f;
            Color color = new Color(0.35f, 0.75f, 1f);

            Part("ShieldTop", 0f, hh, hw * 2f + 0.12f, 0.1f, color);
            Part("ShieldBottom", 0f, -hh, hw * 2f + 0.12f, 0.1f, color);
            Part("ShieldLeft", -hw, 0f, 0.1f, hh * 2f + 0.12f, color);
            Part("ShieldRight", hw, 0f, 0.1f, hh * 2f + 0.12f, color);
        }

        void BuildSlowMo(CarSkin skin)
        {
            float hw = skin.HalfX + 0.32f;
            float hh = skin.HalfY + 0.32f;
            Color color = new Color(0.28f, 0.92f, 1f);
            const float len = 0.42f;

            spinRoot = new GameObject("SlowSpin").transform;
            spinRoot.SetParent(root, false);

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    float x = sx * hw;
                    float y = sy * hh;
                    PartOn(spinRoot, "BracketH", x - sx * len * 0.5f, y,
                        len, 0.08f, color);
                    PartOn(spinRoot, "BracketV", x, y - sy * len * 0.5f,
                        0.08f, len, color);
                }
            }
        }

        void BuildRam(CarSkin skin)
        {
            float y = skin.HalfY + 0.12f;
            Color color = new Color(1f, 0.3f, 0.36f);

            Part("RamBar", 0f, y - 0.06f, skin.HalfX * 2f + 0.14f, 0.12f, color);
            Part("RamLeft", -skin.HalfX * 0.57f, y + 0.24f, 0.2f, 0.5f, color);
            Part("RamMid", 0f, y + 0.32f, 0.22f, 0.66f, color);
            Part("RamRight", skin.HalfX * 0.57f, y + 0.24f, 0.2f, 0.5f, color);
        }

        GameObject Part(string name, float x, float y, float w, float h, Color color)
        {
            return PartOn(root, name, x, y, w, h, color);
        }

        GameObject PartOn(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            GameObject go = G2Quad.Create(parent, name, x, y, w, h, color, -0.18f);
            go.SetActive(false);
            parts.Add(go);
            return go;
        }

        void HideAll()
        {
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i] != null) parts[i].SetActive(false);
            }
        }

        void ShowAll()
        {
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i] != null) parts[i].SetActive(true);
            }
        }

        void Update()
        {
            if (!active) return;

            time += Time.deltaTime;

            switch (kind)
            {
                case AbilityKind.Siren:
                {
                    bool red = Mathf.Repeat(time, 0.24f) < 0.12f;
                    if (sirenRed != null) sirenRed.SetActive(red);
                    if (sirenBlue != null) sirenBlue.SetActive(!red);
                    break;
                }

                case AbilityKind.Nitro:
                {
                    float pulse = 0.8f + 0.3f * Mathf.Sin(time * 38f);
                    if (nitroOuter != null)
                    {
                        for (int i = 0; i < nitroOuter.Length; i++)
                        {
                            if (nitroOuter[i] != null)
                            {
                                nitroOuter[i].transform.localScale =
                                    new Vector3(nitroOuterW, nitroOuterH * pulse, 1f);
                            }
                            if (nitroInner[i] != null)
                            {
                                nitroInner[i].transform.localScale =
                                    new Vector3(nitroInnerW, nitroInnerH * (1.7f - pulse), 1f);
                            }
                        }
                    }
                    break;
                }

                case AbilityKind.Shield:
                {
                    float pulse = 1f + 0.035f * Mathf.Sin(time * 6f);
                    if (root != null) root.localScale = new Vector3(pulse, pulse, 1f);
                    break;
                }

                case AbilityKind.SlowMo:
                {
                    if (spinRoot != null)
                    {
                        spinRoot.localRotation = Quaternion.Euler(0f, 0f, time * 80f);
                    }
                    break;
                }

                case AbilityKind.Ram:
                {
                    float pulse = 1f + 0.05f * Mathf.Sin(time * 24f);
                    if (root != null) root.localScale = new Vector3(1f, pulse, 1f);
                    break;
                }
            }
        }
    }
}
