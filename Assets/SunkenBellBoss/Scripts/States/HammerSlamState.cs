using System.Collections;
using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// MELEE. Hammer goes overhead and glows gold, then slams the area in front.
    /// 1 hit in phase 1, a 2-hit combo in phase 2, 3 hits in phase 3.
    /// </summary>
    public class HammerSlamState : AttackState
    {
        const float Reach = 4.5f;
        const float HalfAngle = 70f;
        const int Damage = 1;   // hearts (player has 8)
        static readonly Color Gold = new Color(1f, 0.75f, 0.2f);

        public HammerSlamState(WardenBoss boss) : base(boss) { }

        protected override IEnumerator Perform()
        {
            int hits = S.slamHits;
            for (int i = 0; i < hits; i++)
            {
                // WIND-UP: raise the hammer overhead while turning to face the player.
                float windUp = (i == 0 ? 0.8f : 0.5f) * S.windUpScale;
                float startAngle = i == 0 ? 0f : -35f;
                yield return WindUp(windUp, Gold, k =>
                {
                    boss.SetHammerAngle(Mathf.Lerp(startAngle, 150f, k));
                    boss.SetTilt(Mathf.Lerp(i == 0 ? 0f : 20f, -8f, k)); // rear back
                    boss.FacePlayer(360f);
                });

                // ACTIVE: quick lunge + slam into the floor (lean forward so the head hits the ground).
                InActiveWindow = true;
                for (float t = 0f; t < 0.12f; t += Time.deltaTime)
                {
                    float k = t / 0.12f;
                    boss.SetHammerAngle(Mathf.Lerp(150f, -35f, k));
                    boss.SetTilt(Mathf.Lerp(-8f, 20f, k));
                    boss.Move(boss.transform.forward * 12f * Time.deltaTime);
                    yield return null;
                }
                boss.SetHammerAngle(-35f);
                boss.SetTilt(20f);
                boss.SetGlow(Gold, 0f);

                if (PlayerInSlamArc())
                    boss.DamagePlayer(Damage, boss.transform.forward * 6f + Vector3.up * 3f);

                InActiveWindow = false;
                yield return Wait(0.25f);
            }

            // RECOVERY: hammer stuck in the floor = punish window.
            yield return Wait(0.7f);
        }

        bool PlayerInSlamArc()
        {
            if (!boss.Player) return false;
            if (boss.DistanceToPlayer > Reach) return false;
            float angle = Vector3.Angle(boss.transform.forward, boss.FlatDirectionTo(boss.Player.position));
            return angle <= HalfAngle;
        }
    }
}
