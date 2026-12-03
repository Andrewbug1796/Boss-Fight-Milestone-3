using System.Collections;
using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// AoE / MULTI-STAGE. The bell lifts and a red ring pulses under the boss, then a ground slam sends
    /// out low expanding rings the player has to jump or dodge through: 1 / 2 / 3 rings by phase.
    /// </summary>
    public class TollShockwaveState : AttackState
    {
        static readonly Color Warning = new Color(1f, 0.15f, 0.1f);

        public TollShockwaveState(WardenBoss boss) : base(boss) { }

        protected override IEnumerator Perform()
        {
            int rings = S.shockwaveRings;
            for (int i = 0; i < rings; i++)
            {
                // WIND-UP: red ring decal pulses, bell rises.
                var decal = Track(Telegraph.Circle(boss.transform.position, 3f, Warning, 0.25f));
                float windUp = (i == 0 ? 1f : 0.55f) * S.windUpScale;
                yield return WindUp(windUp, Warning, k =>
                {
                    boss.SetBellLift(k * 0.8f);
                    float pulse = 3f + Mathf.Sin(k * Mathf.PI * 6f) * 0.4f;
                    Telegraph.SetCircle(decal, boss.transform.position, pulse);
                });
                Untrack(decal);

                // ACTIVE: slam, ring goes out.
                InActiveWindow = true;
                boss.SetBellLift(0f);
                boss.SetGlow(Warning, 0f);
                ShockwaveRing.Spawn(boss.transform.position, boss);
                InActiveWindow = false;
                yield return Wait(0.15f);
            }

            // RECOVERY
            yield return Wait(0.8f);
        }
    }
}
