using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// Procedural animation for the Warden's knight body (no Animator needed):
    /// walk cycle driven by actual movement speed, idle breathing, swinging off-hand,
    /// a cape that trails behind when it moves, and eyes that glow in the phase colour.
    /// Attack poses (hammer arm, bell, lean) are still driven by the states through WardenBoss.
    /// </summary>
    [RequireComponent(typeof(WardenBoss))]
    public class WardenRig : MonoBehaviour
    {
        [Header("Rig parts")]
        public Transform torso;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftArm;
        public Transform cape;
        public Renderer[] eyeRenderers;

        [Header("Feel")]
        public float strideDegrees = 32f;
        public float strideFrequency = 0.55f;   // cycles per metre walked
        public float armSwingDegrees = 20f;
        public float breatheAmount = 0.04f;

        WardenBoss boss;
        Vector3 lastPosition;
        Vector3 torsoRest;
        float phase;
        float smoothedSpeed;
        Material[] eyeMats;

        void Awake()
        {
            boss = GetComponent<WardenBoss>();
            lastPosition = transform.position;
            if (torso) torsoRest = torso.localPosition;

            eyeMats = new Material[eyeRenderers != null ? eyeRenderers.Length : 0];
            for (int i = 0; i < eyeMats.Length; i++)
            {
                eyeMats[i] = eyeRenderers[i].material;
                eyeMats[i].EnableKeyword("_EMISSION");
            }
        }

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);

            // Horizontal speed from how far we actually moved this frame.
            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            lastPosition = transform.position;
            float speed = delta.magnitude / dt;
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, Mathf.Min(speed, 20f), 10f * dt);

            bool dead = boss.Health && boss.Health.IsDead;
            float walk = dead ? 0f : Mathf.Clamp01(smoothedSpeed / 3f);

            // Walk cycle
            phase += smoothedSpeed * strideFrequency * dt * Mathf.PI * 2f;
            float swing = Mathf.Sin(phase) * strideDegrees * walk;

            if (leftLeg) leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (rightLeg) rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (leftArm) leftArm.localRotation = Quaternion.Euler(-swing * armSwingDegrees / strideDegrees, 0f, -6f);

            // Torso: heavy step bob when walking, slow breathing when standing.
            if (torso)
            {
                float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.08f * walk;
                float breathe = Mathf.Sin(Time.time * 1.6f) * breatheAmount * (1f - walk);
                torso.localPosition = torsoRest + Vector3.up * (bob + breathe);
            }

            // Cape trails back with speed and flutters a little.
            if (cape)
            {
                float trail = 6f + smoothedSpeed * 3.5f;
                float flutter = Mathf.Sin(Time.time * 3f + phase * 0.5f) * (2f + smoothedSpeed * 0.6f);
                cape.localRotation = Quaternion.Euler(Mathf.Clamp(trail + flutter, 0f, 70f), 0f, 0f);
            }

            // Eyes glow in the phase colour and pulse faster as the fight escalates.
            if (dead) SetEyes(Color.black);
            else
            {
                float rate = 1.5f + boss.Phase * 1.5f;
                float pulse = 2.5f + Mathf.Sin(Time.time * rate * Mathf.PI) * 1f;
                SetEyes(boss.Settings.bellColor * pulse);
            }
        }

        public void SetEyes(Color emission)
        {
            if (eyeMats == null) return;
            foreach (var m in eyeMats)
            {
                if (!m) continue;
                m.SetColor("_EmissionColor", emission);
                m.SetColor("_BaseColor", emission.maxColorComponent > 0f ? Color.white : Color.black);
            }
        }
    }
}
