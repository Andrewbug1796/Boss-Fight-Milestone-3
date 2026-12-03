using System.Collections;
using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// SPECIAL / ENVIRONMENT (phase 2+). A red line shows the charge path while the boss tracks the player,
    /// then the path locks and it charges. Hitting a standing pillar cracks it and stuns the boss.
    /// </summary>
    public class BellChargeState : AttackState
    {
        const float Speed = 18f;
        const float MaxTime = 1.3f;
        const float PathLength = 22f;
        const int Damage = 1;   // hearts
        static readonly Color Warning = new Color(1f, 0.15f, 0.1f);

        public BellChargeState(WardenBoss boss) : base(boss) { }

        protected override IEnumerator Perform()
        {
            // WIND-UP: track for the first 70%, then lock the direction. The line shows the path.
            Vector3 dir = boss.transform.forward;
            var line = Track(Telegraph.Line(boss.transform.position, boss.transform.position + dir * PathLength, Warning, 1.6f));

            yield return WindUp(1f * S.windUpScale, Warning, k =>
            {
                if (k < 0.7f)
                {
                    boss.FacePlayer(540f);
                    dir = boss.transform.forward;
                }
                Telegraph.SetLine(line, boss.transform.position, boss.transform.position + dir * PathLength);
                boss.SetTilt(Mathf.Sin(k * Mathf.PI * 8f) * 3f + 10f * k); // foot scrape / lean in
            });
            Untrack(line);
            boss.SetTilt(15f);

            // ACTIVE: charge until we hit something or run out of time.
            InActiveWindow = true;
            bool hitPlayer = false;
            boss.ClearLastHit();

            for (float t = 0f; t < MaxTime; t += Time.deltaTime)
            {
                boss.Move(dir * Speed * Time.deltaTime);

                if (!hitPlayer && boss.Player && boss.DistanceToPlayer < 2.2f)
                {
                    hitPlayer = true;
                    boss.DamagePlayer(Damage, dir * 14f + Vector3.up * 4f);
                }

                var hit = boss.LastHit;
                if (hit != null && hit.collider)
                {
                    var pillar = hit.collider.GetComponentInParent<BellPillar>();
                    if (pillar && !pillar.Broken)
                    {
                        pillar.Crack();
                        GoTo(boss.Stunned);
                        yield break;
                    }
                    bool isPlayer = boss.Player && hit.collider.transform.IsChildOf(boss.Player);
                    if (!isPlayer) break; // hit a wall (running into the player just keeps going)
                    boss.ClearLastHit();
                }
                yield return null;
            }
            InActiveWindow = false;
            boss.SetGlow(Warning, 0f);

            // RECOVERY: skids to a stop, open to punishment.
            yield return Wait(0.9f);
        }
    }
}
