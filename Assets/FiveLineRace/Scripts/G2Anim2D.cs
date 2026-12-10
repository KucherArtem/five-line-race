using UnityEngine;

namespace FiveLineRace
{
    /// <summary>Плавное «дыхание»: вывески, окна, световые пятна.</summary>
    public class Pulse2D : MonoBehaviour
    {
        public float speed = 2f;
        public float amount = 0.06f;
        public float phase;

        Vector3 baseScale;
        float basePhase;

        void Awake()
        {
            baseScale = transform.localScale;
            basePhase = phase;
        }

        void Update()
        {
            float t = Mathf.Sin(Time.time * speed + basePhase * Mathf.PI * 2f) * amount;
            transform.localScale = baseScale * (1f + t);
        }
    }

    /// <summary>Мигание с периодом и скважностью: неоновые вывески и поворотники.</summary>
    public class Blink2D : MonoBehaviour
    {
        public float period = 1.6f;
        public float duty = 0.5f;
        public float phase;
        public Renderer[] targets;

        Renderer[] renderers;

        void Awake()
        {
            renderers = targets != null && targets.Length > 0
                ? targets
                : GetComponentsInChildren<Renderer>(true);
        }

        void Update()
        {
            if (renderers == null || renderers.Length == 0 || period <= 0.01f) return;

            float t = Mathf.Repeat(Time.time / period + phase, 1f);
            bool visible = t < duty;

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].enabled = visible;
            }
        }
    }

    /// <summary>Редкое мерцание лампы или старой вывески.</summary>
    public class Flicker2D : MonoBehaviour
    {
        public float minDelay = 2.5f;
        public float maxDelay = 7f;
        public float minOff = 0.04f;
        public float maxOff = 0.12f;
        public float phase;

        Renderer target;
        float nextToggle;
        float offUntil;
        bool off;

        void Awake()
        {
            target = GetComponent<Renderer>();
            nextToggle = Time.time + minDelay + Mathf.Repeat(phase, 1f) * (maxDelay - minDelay);
        }

        void Update()
        {
            if (target == null) return;

            if (off)
            {
                if (Time.time >= offUntil)
                {
                    off = false;
                    target.enabled = true;
                    nextToggle = Time.time + Random.Range(minDelay, maxDelay);
                }
                return;
            }

            if (Time.time >= nextToggle)
            {
                off = true;
                target.enabled = false;
                offUntil = Time.time + Random.Range(minOff, maxOff);
            }
        }
    }
}
