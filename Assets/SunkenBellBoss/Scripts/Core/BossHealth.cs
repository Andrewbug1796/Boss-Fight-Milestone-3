using System;
using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// Read-only adapter over the course's <see cref="Damageable"/> (which we are not allowed to edit).
    /// Damageable does the real work (taking hits from the player's sword/projectiles, flashing, sounds,
    /// OnDeath). This class tracks current/max HP from Damageable's events so the Warden's state machine
    /// can read health fractions for phase changes and the Repel Peal burst check.
    /// </summary>
    [RequireComponent(typeof(Damageable))]
    public class BossHealth : MonoBehaviour
    {
        Damageable damageable;
        bool initialized;

        public Damageable Damageable => damageable;
        public int Max { get; private set; } = 1;
        public int Current { get; private set; } = 1;
        public float Fraction => Max > 0 ? (float)Current / Max : 0f;
        public bool IsDead => initialized && Current <= 0;

        /// <summary>
        /// While true the boss can't be hurt (intro, phase roars). Done by refreshing Damageable's
        /// built-in i-frames every frame, so no course script needs changing.
        /// </summary>
        public bool Invulnerable { get; set; }

        /// <summary>Fires with the damage just taken (used for the Repel Peal burst check).</summary>
        public event Action<float> Damaged;
        public event Action Died;

        void Awake()
        {
            damageable = GetComponent<Damageable>();

            // Subscribe in Awake: Damageable fires OnInitialize/OnHealthChanged in its Start.
            damageable.OnInitialize.AddListener(max =>
            {
                Max = Mathf.Max(1, max);
                Current = Max;
                initialized = true;
            });

            damageable.OnHealthChanged.AddListener((change, current) =>
            {
                int before = Current;
                Current = Mathf.Max(0, current);
                if (initialized && Current < before) Damaged?.Invoke(before - Current);
            });

            damageable.OnDeath.AddListener(() => Died?.Invoke());
        }

        void Update()
        {
            if (Invulnerable || IsDead) damageable.ResetIFrames();
        }

        /// <summary>Debug helper (F1/F2/F3 while recording): deals damage through the normal Damageable.Hit path.</summary>
        public void DebugDamageTo(float targetFraction)
        {
            if (IsDead || Invulnerable) return;
            int target = Mathf.FloorToInt(Mathf.Clamp01(targetFraction) * Max);
            int amount = Current - target;
            if (amount <= 0) return;
            damageable.Hit(new Damage { amount = amount, direction = Vector3.zero, knockbackForce = 0f });
        }
    }
}
