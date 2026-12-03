using System.Collections;
using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// ULTIMATE (phase 3, on entering it and then every 25 s). Leaps to the arena centre, the arena darkens
    /// and the bell tolls a 3-count, then a full-arena blast. The only safe spot is behind a standing pillar
    /// (line of sight from the bell to the player is checked).
    /// </summary>
    public class RequiemTollState : AttackState
    {
        const float LeapTime = 0.8f;
        const float ChargeTime = 3f;
        const int Damage = 2;   // hearts: a quarter of the player's health
        const float ArenaRadius = 20f;
        static readonly Color Blood = new Color(1f, 0.1f, 0.1f);

        float baseLightIntensity = -1f;

        public RequiemTollState(WardenBoss boss) : base(boss) { }

        public override bool CanBeInterrupted => false;
        public override bool AllowsRepel => false;

        protected override IEnumerator Perform()
        {
            // LEAP to the centre.
            boss.SuppressGravity = true;
            boss.Controller.enabled = false;
            Vector3 start = boss.transform.position;
            Vector3 end = boss.ArenaCenter;
            end.y = start.y;
            for (float t = 0f; t < LeapTime; t += Time.deltaTime)
            {
                float k = t / LeapTime;
                boss.transform.position = Vector3.Lerp(start, end, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 5f;
                yield return null;
            }
            boss.transform.position = end;
            boss.Controller.enabled = true;
            boss.SuppressGravity = false;

            // WIND-UP: three tolls. Light dims, bell glows brighter, a red ring sweeps the arena each toll.
            if (boss.arenaLight && baseLightIntensity < 0f) baseLightIntensity = boss.arenaLight.intensity;
            var sweep = Track(Telegraph.Circle(boss.transform.position, 1f, Blood, 0.35f));

            for (float t = 0f; t < ChargeTime; t += Time.deltaTime)
            {
                float k = t / ChargeTime;
                float toll = Mathf.Repeat(t, 1f);
                boss.SetGlow(Blood, k);
                boss.SetBellLift(0.6f + (1f - toll) * 0.4f);
                boss.FacePlayer(120f);
                Telegraph.SetCircle(sweep, boss.transform.position, Mathf.Lerp(1f, ArenaRadius, toll));
                if (boss.arenaLight) boss.arenaLight.intensity = Mathf.Lerp(baseLightIntensity, baseLightIntensity * 0.15f, k);
                yield return null;
            }
            Untrack(sweep);

            // ACTIVE: the blast.
            InActiveWindow = true;
            if (boss.Player && !PlayerIsBehindPillar())
                boss.DamagePlayer(Damage, Vector3.zero);

            var flash = Track(Telegraph.Circle(boss.transform.position, 1f, Color.white, 1.2f));
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                Telegraph.SetCircle(flash, boss.transform.position, Mathf.Lerp(1f, ArenaRadius + 4f, t / 0.35f));
                yield return null;
            }
            Untrack(flash);
            InActiveWindow = false;
            boss.SetGlow(Blood, 0f);
            boss.SetBellLift(0f);

            // RECOVERY: light comes back, boss is spent.
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                if (boss.arenaLight) boss.arenaLight.intensity = Mathf.Lerp(baseLightIntensity * 0.15f, baseLightIntensity, t / 1.5f);
                boss.SetTilt(Mathf.Sin(t * Mathf.PI / 1.5f) * 12f);
                yield return null;
            }
        }

        bool PlayerIsBehindPillar()
        {
            Vector3 bellPoint = boss.transform.position + Vector3.up * 4.8f;
            var hits = Physics.RaycastAll(bellPoint, boss.PlayerChest - bellPoint,
                Vector3.Distance(bellPoint, boss.PlayerChest), ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                var pillar = h.collider.GetComponentInParent<BellPillar>();
                if (pillar && !pillar.Broken) return true;
            }
            return false;
        }

        public override void Exit()
        {
            base.Exit();
            boss.RequiemTimer = boss.requiemInterval;
            boss.SuppressGravity = false;
            boss.Controller.enabled = true;
            if (boss.arenaLight && baseLightIntensity >= 0f) boss.arenaLight.intensity = baseLightIntensity;
        }
    }
}
