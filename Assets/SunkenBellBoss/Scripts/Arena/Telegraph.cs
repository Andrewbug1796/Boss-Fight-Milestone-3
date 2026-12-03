using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>Flat ground decals (circles and lines) built from LineRenderers, used for telegraphs.</summary>
    public static class Telegraph
    {
        const int Segments = 64;
        const float GroundOffset = 0.06f;
        static Material material;

        static Material Mat
        {
            get
            {
                if (!material) material = new Material(Shader.Find("Sprites/Default"));
                return material;
            }
        }

        static LineRenderer Create(string name, Color color, float width, bool loop, int points)
        {
            var go = new GameObject(name);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // lie flat on the ground
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.TransformZ;
            lr.loop = loop;
            lr.positionCount = points;
            lr.widthMultiplier = width;
            lr.material = Mat;
            lr.startColor = lr.endColor = color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        public static LineRenderer Circle(Vector3 center, float radius, Color color, float width)
        {
            var lr = Create("Telegraph_Circle", color, width, true, Segments);
            SetCircle(lr, center, radius);
            return lr;
        }

        public static void SetCircle(LineRenderer lr, Vector3 center, float radius)
        {
            if (!lr) return;
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                lr.SetPosition(i, new Vector3(center.x + Mathf.Cos(a) * radius, GroundOffset, center.z + Mathf.Sin(a) * radius));
            }
        }

        public static LineRenderer Line(Vector3 from, Vector3 to, Color color, float width)
        {
            var lr = Create("Telegraph_Line", color, width, false, 2);
            SetLine(lr, from, to);
            return lr;
        }

        public static void SetLine(LineRenderer lr, Vector3 from, Vector3 to)
        {
            if (!lr) return;
            lr.SetPosition(0, new Vector3(from.x, GroundOffset, from.z));
            lr.SetPosition(1, new Vector3(to.x, GroundOffset, to.z));
        }
    }
}
