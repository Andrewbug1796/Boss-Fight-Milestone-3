using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>Walks toward the player while the rest timer counts down, then picks an attack.</summary>
    public class PursueState : BossState
    {
        public PursueState(WardenBoss boss) : base(boss) { }

        public override void Tick()
        {
            if (!boss.Player) return;

            boss.FacePlayer(240f);
            if (boss.DistanceToPlayer > boss.stopDistance)
                boss.Move(boss.FlatDirectionTo(boss.Player.position) * boss.Settings.moveSpeed * Time.deltaTime);

            boss.RestTimer -= Time.deltaTime;
            if (boss.Settings.canRequiem) boss.RequiemTimer -= Time.deltaTime;

            if (boss.RestTimer <= 0f) boss.Machine.ChangeState(boss.Choose);
        }
    }
}
