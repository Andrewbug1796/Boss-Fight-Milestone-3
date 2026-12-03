using System.Collections.Generic;
using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// Stone bell pillar. Bell Charge into it = boss stunned + 1 crack. Two cracks = broken (stump).
    /// Standing pillars block Requiem Toll's line of sight.
    /// </summary>
    public class BellPillar : MonoBehaviour
    {
        public static readonly List<BellPillar> All = new List<BellPillar>();

        [SerializeField] int hitsToBreak = 2;
        [SerializeField] Color crackedColor = new Color(0.35f, 0.3f, 0.28f);

        public bool Broken { get; private set; }
        int cracks;
        Vector3 fullScale, fullPosition;
        Renderer rend;
        Color baseColor;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Awake()
        {
            fullScale = transform.localScale;
            fullPosition = transform.position;
            rend = GetComponent<Renderer>();
            if (rend) baseColor = rend.material.GetColor("_BaseColor");
        }

        public void Crack()
        {
            if (Broken) return;
            cracks++;

            if (cracks >= hitsToBreak)
            {
                Broken = true;
                // Leave a short stump that no longer gives cover.
                transform.localScale = new Vector3(fullScale.x, fullScale.y * 0.15f, fullScale.z);
                transform.position = new Vector3(fullPosition.x, fullScale.y * 0.15f, fullPosition.z);
            }

            if (rend) rend.material.SetColor("_BaseColor", Color.Lerp(baseColor, crackedColor, (float)cracks / hitsToBreak));
        }

        public void Restore()
        {
            cracks = 0;
            Broken = false;
            transform.localScale = fullScale;
            transform.position = fullPosition;
            if (rend) rend.material.SetColor("_BaseColor", baseColor);
        }

        /// <summary>Phase 3 safety net: if every pillar is gone, one rises again so Requiem Toll is survivable.</summary>
        public static void RestoreOneIfAllBroken()
        {
            if (All.Count == 0) return;
            foreach (var p in All) if (!p.Broken) return;
            All[Random.Range(0, All.Count)].Restore();
        }
    }
}
