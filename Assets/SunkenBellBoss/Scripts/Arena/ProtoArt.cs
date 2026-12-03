using System.Collections.Generic;
using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>Runtime placeholder materials (URP Lit) for spawned objects like Chime Bolts.</summary>
    public static class ProtoArt
    {
        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

        public static Material Lit(Color color, float emission = 0f)
        {
            if (cache.TryGetValue(color, out var cached) && cached) return cached;

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            if (emission > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * emission);
            }
            cache[color] = mat;
            return mat;
        }
    }
}
