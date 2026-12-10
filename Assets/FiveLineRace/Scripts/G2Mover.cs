using UnityEngine;

namespace FiveLineRace
{
    /// <summary>Тип препятствия: от него зависят прыжок, таран и мигалка.</summary>
    public enum ObstacleKind
    {
        Barrier,
        Car,
        Truck
    }

    /// <summary>
    /// Движение препятствий и монет сверху вниз.
    /// relativeSpeed: 1 — объект стоит на месте, меньше 1 — «едет» в ту же сторону.
    /// </summary>
    public class Mover2D : MonoBehaviour
    {
        public float relativeSpeed = 1f;
        public bool spin;
        public ObstacleKind kind = ObstacleKind.Car;

        // Базовая X полосы: мировая X зависит от поворота трассы.
        public float baseX;

        // Полуразмеры для проверки столкновения.
        public float halfX = 0.6f;
        public float halfY = 1.15f;

        public Transform visual;

        // Перестроение: машина плавно меняет полосу, мигая поворотником.
        public bool weaving;
        public int lane;
        public float weaveTarget;
        public float weaveDelay;
        public float weaveSpeed = 1.2f;
        public GameObject turnSignal;

        // Опасный обгон уже засчитан в комбо: второй раз за то же препятствие не начисляем.
        public bool riskScored;

        float phase;

        void Update()
        {
            var gm = Game2Manager.Instance;
            if (gm == null) return;

            if (weaving)
            {
                if (weaveDelay > 0f)
                {
                    weaveDelay -= Time.deltaTime;
                }
                else if (Mathf.Abs(baseX - weaveTarget) > 0.01f)
                {
                    baseX = Mathf.MoveTowards(baseX, weaveTarget, weaveSpeed * Time.deltaTime);
                }
                else
                {
                    weaving = false;
                    if (turnSignal != null) turnSignal.SetActive(false);
                }
            }

            float dy = gm.ScrollSpeed * relativeSpeed * Time.deltaTime;
            var p = transform.position;
            p.y -= dy;
            p.x = G2Path.XAtY(baseX, p.y, gm.Distance);
            transform.position = p;

            if (spin && visual != null)
            {
                phase += Time.deltaTime * 3.4f;
                float sx = Mathf.Max(0.14f, Mathf.Abs(Mathf.Cos(phase)));
                visual.localScale = new Vector3(sx, 1f, 1f);
                visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * 6f);
            }

            if (transform.position.y < G2.DespawnY)
            {
                Destroy(gameObject);
            }
        }
    }
}
