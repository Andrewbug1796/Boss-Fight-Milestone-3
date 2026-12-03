using System.Collections;
using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// RANGED. The boss glows cyan with rising chimes, then fires slow homing sound orbs
    /// in a fan: 1 / 3 / 5 by phase.
    /// </summary>
    public class ChimeBoltsState : AttackState
    {
        static readonly Color Cyan = new Color(0.3f, 0.9f, 1f);
        const float FanStep = 20f;

        public ChimeBoltsState(WardenBoss boss) : base(boss) { }

        protected override IEnumerator Perform()
        {
            // WIND-UP
            yield return WindUp(0.6f * S.windUpScale, Cyan, k =>
            {
                boss.FacePlayer(360f);
                boss.SetBellLift(Mathf.Sin(k * Mathf.PI * 3f) * 0.15f);
            });

            // ACTIVE: spawn the fan.
            InActiveWindow = true;
            int count = S.boltCount;
            Vector3 origin = boss.transform.position + Vector3.up * 2.8f + boss.transform.forward * 1.6f;
            for (int i = 0; i < count; i++)
            {
                float yaw = (i - (count - 1) * 0.5f) * FanStep;
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * boss.transform.forward;
                ChimeBolt.Spawn(origin, dir, boss);
            }
            InActiveWindow = false;
            boss.SetGlow(Cyan, 0f);

            // RECOVERY
            yield return Wait(0.7f);
        }
    }
}
