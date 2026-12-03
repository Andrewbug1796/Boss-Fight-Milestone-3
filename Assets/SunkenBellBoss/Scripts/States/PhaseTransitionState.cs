using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>2 s invulnerable roar. Swaps phase data and colours. Phase 3 opens with Requiem Toll.</summary>
    public class PhaseTransitionState : BossState
    {
        const float Duration = 2f;
        float timer;

        public int TargetPhase { get; set; }

        public PhaseTransitionState(WardenBoss boss) : base(boss) { }

        public override bool CanBeInterrupted => false;
        public override bool AllowsRepel => false;

        public override void Enter()
        {
            timer = 0f;
            boss.Health.Invulnerable = true;
            boss.Phase = TargetPhase;
            boss.ApplyPhaseLook();

            if (TargetPhase == 2)
            {
                BellPillar.RestoreOneIfAllBroken();
                boss.RequiemTimer = 0f;
            }
        }

        public override void Tick()
        {
            timer += Time.deltaTime;

            // Roar: rear back, shake, and flash the new phase colour.
            float shake = Mathf.Sin(timer * 40f) * 3f;
            boss.SetTilt(-15f + shake);
            boss.SetGlow(boss.Settings.bellColor, 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(timer * 10f)));
            boss.SetBellLift(0.3f);

            if (timer >= Duration)
                boss.Machine.ChangeState(TargetPhase == 2 ? boss.Requiem : boss.Pursue);
        }

        public override void Exit()
        {
            boss.Health.Invulnerable = false;
            boss.RestTimer = 0.5f;
            boss.ResetVisuals();
        }
    }
}
