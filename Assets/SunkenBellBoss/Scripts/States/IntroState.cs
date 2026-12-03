using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>The bell rings three times while the boss is invulnerable, then the fight starts.</summary>
    public class IntroState : BossState
    {
        const float Duration = 3f;
        float timer;

        public IntroState(WardenBoss boss) : base(boss) { }

        public override bool CanBeInterrupted => false;
        public override bool AllowsRepel => false;

        public override void Enter()
        {
            timer = 0f;
            boss.Health.Invulnerable = true;
        }

        public override void Tick()
        {
            timer += Time.deltaTime;
            boss.FacePlayer(180f);

            // Three tolls: the bell lifts and glows on each beat.
            float beat = Mathf.Repeat(timer, 1f);
            float pulse = 1f - beat;
            boss.SetBellLift(pulse * 0.5f);
            boss.SetGlow(boss.Settings.bellColor, pulse * 0.6f);

            if (timer >= Duration) boss.Machine.ChangeState(boss.Pursue);
        }

        public override void Exit()
        {
            boss.Health.Invulnerable = false;
            boss.RestTimer = 1f;
            boss.ResetVisuals();
        }
    }
}
