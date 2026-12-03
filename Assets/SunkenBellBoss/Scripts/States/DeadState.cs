using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// The course Damageable's OnDeath has fired. The Warden collapses, the bell goes dark,
    /// and the boss rush moves on: GameManager.GoToNextLevel() (fades out, loads the next boss).
    /// </summary>
    public class DeadState : BossState
    {
        float timer;

        public DeadState(WardenBoss boss) : base(boss) { }

        public override bool CanBeInterrupted => false;
        public override bool AllowsRepel => false;

        public override void Enter()
        {
            timer = 0f;
            boss.StopAllCoroutines();
            boss.ResetVisuals();
            boss.Health.Invulnerable = true;

            boss.DimBell();
            var rig = boss.GetComponent<WardenRig>();
            if (rig) rig.SetEyes(Color.black);

            // Boss-rush hook required by the assignment.
            if (GameManager.instance) GameManager.instance.GoToNextLevel();
            else Debug.LogWarning("[Sunken Bell] No GameManager in the scene, so GoToNextLevel was not called.");
        }

        public override void Tick()
        {
            timer += Time.deltaTime;
            boss.SetTilt(Mathf.Lerp(0f, 80f, Mathf.SmoothStep(0f, 1f, timer / 1.5f)));
        }
    }
}
