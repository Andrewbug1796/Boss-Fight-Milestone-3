using System;

namespace AO.SunkenBell
{
    /// <summary>
    /// Base class for every Warden state (inheritance-based state machine).
    /// Each state is its own class with Enter / Tick / Exit.
    /// </summary>
    public abstract class BossState
    {
        protected readonly WardenBoss boss;

        protected BossState(WardenBoss boss) { this.boss = boss; }

        /// <summary>Name shown on the debug HUD.</summary>
        public virtual string Name => GetType().Name.Replace("State", "");

        /// <summary>Can a phase transition or Repel Peal cut into this state right now?</summary>
        public virtual bool CanBeInterrupted => true;

        /// <summary>Is the Repel Peal punishment allowed to fire from this state?</summary>
        public virtual bool AllowsRepel => true;

        public virtual void Enter() { }
        public virtual void Tick() { }
        public virtual void Exit() { }
    }

    /// <summary>Holds the current state and swaps between states.</summary>
    public class BossStateMachine
    {
        public BossState Current { get; private set; }
        public event Action<BossState> StateChanged;

        public void ChangeState(BossState next)
        {
            Current?.Exit();
            Current = next;
            StateChanged?.Invoke(next);
            Current?.Enter();
        }

        public void Tick() => Current?.Tick();
    }
}
