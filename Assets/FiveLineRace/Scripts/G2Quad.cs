using System.Collections.Generic;
using UnityEngine;

namespace FiveLineRace
{
    /// <summary>
    /// Создание плоских прямоугольников (quad'ов). Вся графика игры собирается из них.
    /// Чем меньше z, тем ближе к камере.
    /// </summary>
    public static class G2Quad
    {
        static readonly Dictionary<int, Mesh> CircleMeshes = new Dictionary<int, Mesh>();

        public static GameObject Create(Transform parent, string name, float x, float y,
            float width, float height, Color color, float z = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;

            var collider = go.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);

            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(width, height, 1f);

            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = G2Mats.Make(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return go;
        }

        public static GameObject CreateRotated(Transform parent, string name, float x, float y,
            float size, float angle, Color color, float z = 0f)
        {
            var go = Create(parent, name, x, y, size, size, color, z);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            return go;
        }

        /// <summary>
        /// Полупрозрачный квад с мягкой текстурой: тень, световое пятно, градиент.
        /// Цвет задаёт оттенок и прозрачность, текстура — форму края.
        /// </summary>
        public static GameObject CreateSoft(Transform parent, string name, float x, float y,
            float width, float height, Color color, Texture2D texture, float z = 0f)
        {
            var go = Create(parent, name, x, y, width, height, color, z);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = G2Mats.MakeSoft(color, texture);
            return go;
        }

        /// <summary>
        /// Круглый диск с UV-развёрткой на весь круг: текстура ложится
        /// без углов, которых не бывает у настоящей крышки люка.
        /// Меш один на число сегментов и переиспользуется.
        /// </summary>
        public static GameObject CreateCircle(Transform parent, string name, float x, float y,
            float diameter, int segments, Color color, float z = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(diameter, diameter, 1f);

            go.AddComponent<MeshFilter>().sharedMesh = CircleMesh(Mathf.Max(12, segments));

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = G2Mats.Make(color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return go;
        }

        static Mesh CircleMesh(int segments)
        {
            Mesh mesh;
            if (CircleMeshes.TryGetValue(segments, out mesh) && mesh != null) return mesh;

            var vertices = new Vector3[segments + 1];
            var uvs = new Vector2[segments + 1];
            var triangles = new int[segments * 3];

            vertices[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                float cx = Mathf.Cos(angle);
                float cy = Mathf.Sin(angle);

                vertices[i + 1] = new Vector3(cx * 0.5f, cy * 0.5f, 0f);
                uvs[i + 1] = new Vector2(cx * 0.5f + 0.5f, cy * 0.5f + 0.5f);

                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = ((i + 1) % segments) + 1;
            }

            mesh = new Mesh();
            mesh.name = "Circle" + segments;
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();

            CircleMeshes[segments] = mesh;
            return mesh;
        }
    }
}
