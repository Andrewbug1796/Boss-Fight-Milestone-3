using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>After Bell Charge hits a pillar: kneels, dazed, for 3 s. A free window for the player to attack.</summary>
    public class StunnedState : BossState
    {
        const float Duration = 3f;
        float timer;

        public StunnedState(WardenBoss boss) : base(boss) { }

        public override bool CanBeInterrupted => false; // let the player cash in the stun
        public override bool AllowsRepel => false;

        public override void Enter()
        {
            timer = 0f;
        }

        public override void Tick()
        {
            timer += Time.deltaTime;

            // Slumped forward with a wobbling bell and a yellow "dazed" flicker.
            boss.SetTilt(25f + Mathf.Sin(timer * 8f) * 4f);
            boss.SetGlow(Color.yellow, 0.3f + 0.3f * Mathf.Abs(Mathf.Sin(timer * 6f)));

            if (timer >= Duration) boss.Machine.ChangeState(boss.Pursue);
        }

        public override void Exit()
        {
            boss.RestTimer = 0.5f;
            boss.ResetVisuals();
        }
    }
}
