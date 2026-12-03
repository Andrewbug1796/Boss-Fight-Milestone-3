using System.Collections.Generic;
using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// The Warden's "brain": owns the state machine, the phase data, the global
    /// interrupt checks (Dead > Phase Transition > Repel Peal) and shared helpers
    /// the states use (movement, facing, glow, damaging the player).
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(BossHealth))]
    public class WardenBoss : MonoBehaviour
    {
        [Header("Visual references")]
        public Transform visualRoot;
        public Transform bellVisual;
        public Transform hammerPivot;
        public Renderer[] glowRenderers;
        [Tooltip("Every part of the bell crown; they take the phase colour.")]
        public Renderer[] bellRenderers;

        [Header("Arena")]
        public Transform arenaCenter;
        public Light arenaLight;

        [Header("Phases (0 = Initial, 1 = Mid-Battle, 2 = Enraged)")]
        public PhaseSettings[] phases = PhaseSettings.Defaults();
        [Range(0f, 1f)] public float phase2At = 0.6f;
        [Range(0f, 1f)] public float phase3At = 0.3f;
        public float requiemInterval = 40f;

        [Header("Repel Peal trigger")]
        public float closeRange = 3f;
        public float closeTimeLimit = 2.5f;
        [Range(0f, 1f)] public float burstFraction = 0.15f;
        public float burstWindow = 4f;
        public float repelCooldown = 10f;

        [Header("Movement")]
        public float gravity = -25f;
        public float stopDistance = 3f;

        // ---- runtime ----
        public CharacterController Controller { get; private set; }
        public BossHealth Health { get; private set; }
        public Transform Player { get; private set; }
        public BossStateMachine Machine { get; private set; }
        public int Phase { get; set; }
        public PhaseSettings Settings => phases[Mathf.Clamp(Phase, 0, phases.Length - 1)];
        public string StateName => Machine?.Current != null ? Machine.Current.Name : "-";

        public float RestTimer { get; set; }
        public float RequiemTimer { get; set; }
        public BossState LastAttack { get; set; }
        public bool SuppressGravity { get; set; }
        public ControllerColliderHit LastHit { get; private set; }

        // ---- states ----
        public IntroState Intro { get; private set; }
        public PursueState Pursue { get; private set; }
        public ChooseAttackState Choose { get; private set; }
        public StunnedState Stunned { get; private set; }
        public PhaseTransitionState PhaseTransition { get; private set; }
        public DeadState Dead { get; private set; }
        public RepelPealState Repel { get; private set; }
        public HammerSlamState Slam { get; private set; }
        public ChimeBoltsState Bolts { get; private set; }
        public TollShockwaveState Shockwave { get; private set; }
        public BellChargeState Charge { get; private set; }
        public RequiemTollState Requiem { get; private set; }

        float verticalVelocity;
        float closeTimer;
        float repelCooldownTimer;
        readonly Queue<(float time, float amount)> recentDamage = new Queue<(float, float)>();
        Color[] baseColors;
        Material[] glowMats;
        Material[] bellMats;
        Vector3 bellRestPosition;
        CharacterController playerController;
        Damageable playerDamageable;

        public Vector3 ArenaCenter => arenaCenter ? arenaCenter.position : Vector3.zero;

        void Awake()
        {
            Controller = GetComponent<CharacterController>();
            Health = GetComponent<BossHealth>();
            Machine = new BossStateMachine();

            Intro = new IntroState(this);
            Pursue = new PursueState(this);
            Choose = new ChooseAttackState(this);
            Stunned = new StunnedState(this);
            PhaseTransition = new PhaseTransitionState(this);
            Dead = new DeadState(this);
            Repel = new RepelPealState(this);
            Slam = new HammerSlamState(this);
            Bolts = new ChimeBoltsState(this);
            Shockwave = new TollShockwaveState(this);
            Charge = new BellChargeState(this);
            Requiem = new RequiemTollState(this);

            if (bellVisual) bellRestPosition = bellVisual.localPosition;

            // Cache our own material instances. (Damageable's hit flash temporarily swaps the
            // renderer's materials and then restores these same instances, so caching is safe.)
            glowMats = new Material[glowRenderers.Length];
            baseColors = new Color[glowRenderers.Length];
            for (int i = 0; i < glowRenderers.Length; i++)
            {
                glowMats[i] = glowRenderers[i].material; // instance per boss
                baseColors[i] = glowMats[i].GetColor("_BaseColor");
                glowMats[i].EnableKeyword("_EMISSION");
                glowMats[i].SetColor("_EmissionColor", Color.black);
            }

            bellMats = new Material[bellRenderers != null ? bellRenderers.Length : 0];
            for (int i = 0; i < bellMats.Length; i++)
            {
                bellMats[i] = bellRenderers[i].material;
                bellMats[i].EnableKeyword("_EMISSION");
            }
        }

        void Start()
        {
            FindPlayer();

            Health.Damaged += OnDamaged;
            Health.Died += () => Machine.ChangeState(Dead);

            ApplyPhaseLook();
            Machine.ChangeState(Intro);
        }

        /// <summary>The course player is untagged, so find it by its PlayerLogic component.</summary>
        void FindPlayer()
        {
            var logic = FindFirstObjectByType<PlayerLogic>();
            if (!logic) return;
            Player = logic.transform;
            playerController = logic.GetComponent<CharacterController>();
            playerDamageable = logic.GetComponent<Damageable>() ?? logic.GetComponentInChildren<Damageable>();
        }

        void Update()
        {
            if (Player == null) FindPlayer();

            if (!SuppressGravity) ApplyGravity();

            if (Machine.Current != Dead)
            {
                UpdateRepelTimers();

                // Global interrupts, in priority order (Dead is handled by the OnDeath event).
                int desiredPhase = Health.Fraction <= phase3At ? 2 : Health.Fraction <= phase2At ? 1 : 0;
                if (desiredPhase > Phase && Machine.Current.CanBeInterrupted)
                {
                    PhaseTransition.TargetPhase = desiredPhase;
                    Machine.ChangeState(PhaseTransition);
                }
                else if (RepelTriggered())
                {
                    Machine.ChangeState(Repel);
                }
            }

            Machine.Tick();
        }

        // ------------------------------------------------------------ interrupts

        void OnDamaged(float amount) => recentDamage.Enqueue((Time.time, amount));

        void UpdateRepelTimers()
        {
            repelCooldownTimer -= Time.deltaTime;
            closeTimer = (Player && DistanceToPlayer < closeRange) ? closeTimer + Time.deltaTime : 0f;
            while (recentDamage.Count > 0 && Time.time - recentDamage.Peek().time > burstWindow)
                recentDamage.Dequeue();
        }

        bool RepelTriggered()
        {
            if (repelCooldownTimer > 0f) return false;
            var current = Machine.Current;
            if (!current.AllowsRepel || !current.CanBeInterrupted) return false;

            float burst = 0f;
            foreach (var d in recentDamage) burst += d.amount;

            if (closeTimer >= closeTimeLimit || burst >= burstFraction * Health.Max)
            {
                closeTimer = 0f;
                recentDamage.Clear();
                repelCooldownTimer = repelCooldown;
                return true;
            }
            return false;
        }

        /// <summary>Called by attack states when their Recovery ends.</summary>
        public void OnAttackFinished()
        {
            RestTimer = Settings.restTime;
            Machine.ChangeState(Pursue);
        }

        // ------------------------------------------------------------ movement helpers

        void ApplyGravity()
        {
            if (!Controller.enabled) return;
            if (Controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            Controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
        }

        public void Move(Vector3 horizontalDelta)
        {
            if (Controller.enabled) Controller.Move(horizontalDelta);
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y < 0.5f) LastHit = hit; // ignore the floor
        }

        public void ClearLastHit() => LastHit = null;

        public Vector3 FlatDirectionTo(Vector3 point)
        {
            var d = point - transform.position;
            d.y = 0f;
            return d.sqrMagnitude > 0.0001f ? d.normalized : transform.forward;
        }

        public float DistanceToPlayer
        {
            get
            {
                if (!Player) return float.MaxValue;
                var d = Player.position - transform.position;
                d.y = 0f;
                return d.magnitude;
            }
        }

        /// <summary>Middle of the player's body (the course player's pivot is at its centre, not its feet).</summary>
        public Vector3 PlayerChest => playerController ? playerController.bounds.center + Vector3.up * 0.2f
                                    : Player ? Player.position : transform.position;

        /// <summary>World height of the player's feet (used to tell if they jumped over a shockwave).</summary>
        public float PlayerFeetY => playerController ? playerController.bounds.min.y
                                  : Player ? Player.position.y : 0f;

        public void FacePlayer(float degreesPerSecond)
        {
            if (!Player) return;
            var target = Quaternion.LookRotation(FlatDirectionTo(Player.position));
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, degreesPerSecond * Time.deltaTime);
        }

        // ------------------------------------------------------------ damage

        /// <summary>
        /// Hurts the course player through its own Damageable (so its hearts, i-frames, dash invincibility,
        /// hit flash, sounds and knockback all work exactly as the course intended).
        /// amount is in hearts (the player has 8). knockback = push direction * speed.
        /// </summary>
        public void DamagePlayer(int amount, Vector3 knockback)
        {
            if (!Player || !playerDamageable) return;

            Vector3 flat = new Vector3(knockback.x, 0f, knockback.z);
            var damage = new Damage
            {
                amount = amount,
                direction = flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector3.zero,
                knockbackForce = flat.magnitude,
            };
            playerDamageable.Hit(damage);
        }

        // ------------------------------------------------------------ visuals (telegraphs)

        /// <summary>Glows the boss toward a colour. t = 0 is normal, 1 is full glow.</summary>
        public void SetGlow(Color color, float t)
        {
            if (glowMats == null) return;
            for (int i = 0; i < glowMats.Length; i++)
            {
                glowMats[i].SetColor("_BaseColor", Color.Lerp(baseColors[i], color, t * 0.6f));
                glowMats[i].SetColor("_EmissionColor", color * (t * 2.5f));
            }
        }

        public void SetHammerAngle(float angle)
        {
            if (hammerPivot) hammerPivot.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }

        public void SetBellLift(float height)
        {
            if (bellVisual) bellVisual.localPosition = bellRestPosition + Vector3.up * height;
        }

        public void SetTilt(float degrees)
        {
            if (visualRoot) visualRoot.localRotation = Quaternion.Euler(degrees, 0f, 0f);
        }

        public void ApplyPhaseLook()
        {
            if (bellMats == null) return;
            foreach (var mat in bellMats)
            {
                mat.SetColor("_BaseColor", Settings.bellColor);
                mat.SetColor("_EmissionColor", Settings.bellColor * 0.6f);
            }
        }

        /// <summary>Bell goes dark (death).</summary>
        public void DimBell()
        {
            if (bellMats == null) return;
            foreach (var mat in bellMats)
            {
                mat.SetColor("_BaseColor", Color.gray * 0.5f);
                mat.SetColor("_EmissionColor", Color.black);
            }
        }

        /// <summary>Puts every pose and glow back to rest (called when a state exits).</summary>
        public void ResetVisuals()
        {
            SetGlow(Color.black, 0f);
            SetHammerAngle(0f);
            SetBellLift(0f);
            SetTilt(0f);
        }
    }
}
