using System.Collections;
using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// DEFENSIVE / PUNISHMENT. Fires when the player hugs the boss (3 m for 2.5 s) or bursts it
    /// (15% max HP within 4 s). Short white flash, 360 knockback burst, then a backstep.
    /// The trigger itself lives in WardenBoss.RepelTriggered().
    /// </summary>
    public class RepelPealState : AttackState
    {
        const float Radius = 6f;
        const int Damage = 1;   // hearts
        const float BackstepDistance = 5f;

        public RepelPealState(WardenBoss boss) : base(boss) { }

        public override bool AllowsRepel => false;

        protected override IEnumerator Perform()
        {
            // WIND-UP: very short white flash (hard to react to = punishment).
            yield return WindUp(0.35f, Color.white, k => boss.SetBellLift(k * 0.3f));

            // ACTIVE: burst ring expands to full radius almost instantly.
            InActiveWindow = true;
            var ring = Track(Telegraph.Circle(boss.transform.position, 0.5f, Color.white, 0.5f));
            if (boss.DistanceToPlayer <= Radius)
            {
                Vector3 away = boss.FlatDirectionTo(boss.Player.position); // boss -> player = push the player away
                boss.DamagePlayer(Damage, away * 16f + Vector3.up * 5f);
            }
            for (float t = 0f; t < 0.15f; t += Time.deltaTime)
            {
                Telegraph.SetCircle(ring, boss.transform.position, Mathf.Lerp(0.5f, Radius, t / 0.15f));
                yield return null;
            }
            Untrack(ring);
            InActiveWindow = false;
            boss.SetGlow(Color.white, 0f);
            boss.SetBellLift(0f);

            // Backstep away from the player to reset spacing.
            Vector3 back = boss.Player ? -boss.FlatDirectionTo(boss.Player.position) : -boss.transform.forward;
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                boss.Move(back * (BackstepDistance / 0.3f) * Time.deltaTime);
                yield return null;
            }

            // RECOVERY
            yield return Wait(0.4f);
        }
    }
}
