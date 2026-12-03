using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// Base for every attack. Each attack is a coroutine that runs
    /// Wind-up (telegraph) -> Active (hitbox on) -> Recovery (punish window).
    /// While InActiveWindow is true, phase transitions wait so a hitbox is never cut off halfway.
    /// </summary>
    public abstract class AttackState : BossState
    {
        Coroutine routine;
        readonly List<GameObject> telegraphs = new List<GameObject>();

        protected bool InActiveWindow;
        protected PhaseSettings S => boss.Settings;

        protected AttackState(WardenBoss boss) : base(boss) { }

        public override bool CanBeInterrupted => !InActiveWindow;

        public override void Enter()
        {
            InActiveWindow = false;
            routine = boss.StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            yield return Perform();
            routine = null;
            boss.OnAttackFinished();
        }

        /// <summary>The attack itself: wind-up, active, recovery.</summary>
        protected abstract IEnumerator Perform();

        public override void Exit()
        {
            if (routine != null) boss.StopCoroutine(routine);
            routine = null;
            InActiveWindow = false;

            foreach (var t in telegraphs) if (t) UnityEngine.Object.Destroy(t);
            telegraphs.Clear();

            boss.ResetVisuals();
        }

        // ---- helpers for subclasses ----

        /// <summary>Leave this attack early for another state (e.g. Bell Charge into Stunned).</summary>
        protected void GoTo(BossState next)
        {
            routine = null;
            boss.Machine.ChangeState(next);
        }

        /// <summary>Registers a telegraph so it is cleaned up if the attack is interrupted.</summary>
        protected T Track<T>(T component) where T : Component
        {
            telegraphs.Add(component.gameObject);
            return component;
        }

        protected void Untrack(Component component)
        {
            if (!component) return;
            telegraphs.Remove(component.gameObject);
            UnityEngine.Object.Destroy(component.gameObject);
        }

        /// <summary>Glow builds toward `color` over `duration`; `each` runs every frame (track the player, pose, etc).</summary>
        protected IEnumerator WindUp(float duration, Color color, Action<float> each = null)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                boss.SetGlow(color, k);
                each?.Invoke(k);
                yield return null;
            }
            boss.SetGlow(color, 1f);
            each?.Invoke(1f);
        }

        protected static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSeconds(seconds);
        }
    }
}
