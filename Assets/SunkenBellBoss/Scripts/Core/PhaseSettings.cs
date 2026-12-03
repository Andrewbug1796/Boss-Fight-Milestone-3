using System;
using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>Tuning for one phase. The Warden holds three: Initial, Mid-Battle, Enraged.</summary>
    [Serializable]
    public class PhaseSettings
    {
        public string label = "Initial";
        public float moveSpeed = 3.5f;
        [Tooltip("Seconds of Pursue between attacks.")]
        public float restTime = 1.5f;
        [Tooltip("Multiplies every wind-up time. Lower = faster tells.")]
        public float windUpScale = 1f;

        [Header("Attack strength")]
        public int slamHits = 1;
        public int boltCount = 1;
        public int shockwaveRings = 1;
        public bool canCharge = false;
        public bool canRequiem = false;

        [Header("Look")]
        public Color bellColor = new Color(1f, 0.8f, 0.3f);

        public static PhaseSettings[] Defaults() => new[]
        {
            new PhaseSettings
            {
                label = "Initial", moveSpeed = 3.5f, restTime = 2.2f, windUpScale = 1.3f,
                slamHits = 1, boltCount = 1, shockwaveRings = 1, canCharge = false, canRequiem = false,
                bellColor = new Color(1f, 0.8f, 0.3f)
            },
            new PhaseSettings
            {
                label = "Mid-Battle", moveSpeed = 4.2f, restTime = 1.6f, windUpScale = 1.1f,
                slamHits = 2, boltCount = 3, shockwaveRings = 2, canCharge = true, canRequiem = false,
                bellColor = new Color(0.3f, 0.6f, 1f)
            },
            new PhaseSettings
            {
                label = "Enraged", moveSpeed = 5f, restTime = 1.1f, windUpScale = 0.9f,
                slamHits = 3, boltCount = 5, shockwaveRings = 3, canCharge = true, canRequiem = true,
                bellColor = new Color(1f, 0.25f, 0.2f)
            },
        };
    }
}
