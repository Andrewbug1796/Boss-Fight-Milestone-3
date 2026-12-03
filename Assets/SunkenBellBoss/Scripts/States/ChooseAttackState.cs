using System.Collections.Generic;
using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// Picks the next attack: weighted random from the current phase's list, filtered by range,
    /// never the same attack twice in a row. Requiem Toll takes priority when its timer is up.
    /// </summary>
    public class ChooseAttackState : BossState
    {
        readonly List<(BossState state, float weight)> options = new List<(BossState, float)>();

        public ChooseAttackState(WardenBoss boss) : base(boss) { }

        public override void Enter()
        {
            var s = boss.Settings;

            if (s.canRequiem && boss.RequiemTimer <= 0f)
            {
                Go(boss.Requiem);
                return;
            }

            float d = boss.DistanceToPlayer;
            options.Clear();

            if (d < 5f)
            {
                options.Add((boss.Slam, 3f));
                options.Add((boss.Shockwave, 1.5f));
            }
            else if (d < 9f)
            {
                options.Add((boss.Shockwave, 2f));
                options.Add((boss.Bolts, 1.5f));
                if (s.canCharge) options.Add((boss.Charge, 1f));
            }
            else
            {
                options.Add((boss.Bolts, 2.5f));
                options.Add((boss.Shockwave, 1f));
                if (s.canCharge) options.Add((boss.Charge, 2.5f));
            }

            if (options.Count > 1) options.RemoveAll(o => o.state == boss.LastAttack);

            Go(PickWeighted());
        }

        BossState PickWeighted()
        {
            float total = 0f;
            foreach (var o in options) total += o.weight;

            float roll = Random.value * total;
            foreach (var o in options)
            {
                roll -= o.weight;
                if (roll <= 0f) return o.state;
            }
            return options[options.Count - 1].state;
        }

        void Go(BossState attack)
        {
            boss.LastAttack = attack;
            boss.Machine.ChangeState(attack);
        }
    }
}
