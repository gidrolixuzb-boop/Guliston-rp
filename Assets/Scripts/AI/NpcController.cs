using UnityEngine;
using Guliston.Combat;
using Guliston.Player;

namespace Guliston.AI
{
    /// <summary>NPC roli (fuqaro, politsiya/YPX, dushman).</summary>
    public enum NpcRole
    {
        Civilian = 0,
        Police = 1,
        Hostile = 2
    }

    /// <summary>NPC xulq-atvor holati.</summary>
    public enum NpcBehaviorState
    {
        Wander = 0,
        Flee = 1,
        ChaseAndAttack = 2,
        Dead = 3
    }

    /// <summary>
    /// GTA uslubidagi NPC AI: ko'chada sayr qilish, o'q eshitilganda qochish (fuqaro),
    /// yoki qidiruv/zarar bo'lganda o'yinchini quvib otish (politsiya/dushman).
    /// Mixamo/Humanoid rigged FBX Animator ("Speed" float) bilan mos ishlaydi.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NpcHealth))]
    [AddComponentMenu("Guliston/AI/NPC Controller")]
    public sealed class NpcController : MonoBehaviour
    {
        [Header("Rol va harakat")]
        [SerializeField] private NpcRole role = NpcRole.Civilian;
        [SerializeField, Min(0.5f)] private float walkSpeed = 2.0f;
        [SerializeField, Min(1f)] private float runSpeed = 5.2f;
        [SerializeField, Min(1f)] private float wanderRadius = 28f;
        [SerializeField, Min(1f)] private float turnSpeedDegrees = 260f;
        [SerializeField, Min(0.5f)] private float waypointTolerance = 1.6f;

        [Header("Jang (politsiya / dushman)")]
        [SerializeField, Min(1f)] private float sightRange = 42f;
        [SerializeField, Min(1f)] private float attackRange = 22f;
        [SerializeField, Min(0.2f)] private float fireIntervalSeconds = 1.1f;
        [SerializeField, Min(1f)] private float attackDamage = 8f;

        [Header("Ixtiyoriy Animator")]
        [SerializeField] private Animator animator;

        private NpcHealth _health;
        private Transform _target;
        private Vector3 _origin;
        private Vector3 _waypoint;
        private NpcBehaviorState _state = NpcBehaviorState.Wander;
        private float _stateTimer;
        private float _nextAttackTime;
        private float _nextDecisionTime;
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        public NpcRole Role
        {
            get { return role; }
            set
            {
                role = value;
                if (_health != null)
                {
                    _health.IsPolice = (role == NpcRole.Police);
                }
            }
        }

        public NpcBehaviorState State
        {
            get { return _state; }
        }

        private void Awake()
        {
            _health = GetComponent<NpcHealth>();
            _health.IsPolice = (role == NpcRole.Police);
            _origin = transform.position;
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            PickNewWaypoint();
        }

        private void OnEnable()
        {
            if (_health != null)
            {
                _health.Damaged += OnDamaged;
                _health.Died += OnDied;
            }

            WeaponController.ShotReported += OnShotHeard;
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.Damaged -= OnDamaged;
                _health.Died -= OnDied;
            }

            WeaponController.ShotReported -= OnShotHeard;
        }

        private void Update()
        {
            if (_state == NpcBehaviorState.Dead || (_health != null && !_health.IsAlive))
            {
                UpdateAnimator(0f);
                return;
            }

            EnsurePlayerTarget();

            if (Time.time >= _nextDecisionTime)
            {
                _nextDecisionTime = Time.time + 0.35f;
                EvaluateState();
            }

            float dt = Time.deltaTime;
            switch (_state)
            {
                case NpcBehaviorState.Wander:
                    MoveToward(_waypoint, walkSpeed, dt);
                    if (FlatDistance(transform.position, _waypoint) <= waypointTolerance)
                    {
                        PickNewWaypoint();
                    }
                    break;

                case NpcBehaviorState.Flee:
                    _stateTimer -= dt;
                    if (_target != null)
                    {
                        Vector3 away = transform.position - _target.position;
                        away.y = 0f;
                        if (away.sqrMagnitude < 0.01f)
                        {
                            away = transform.forward;
                        }

                        MoveToward(transform.position + away.normalized * 12f, runSpeed, dt);
                    }

                    if (_stateTimer <= 0f)
                    {
                        _state = NpcBehaviorState.Wander;
                        PickNewWaypoint();
                    }
                    break;

                case NpcBehaviorState.ChaseAndAttack:
                    UpdateCombat(dt);
                    break;
            }
        }

        private void EvaluateState()
        {
            if (_target == null)
            {
                return;
            }

            float dist = FlatDistance(transform.position, _target.position);
            if (role == NpcRole.Hostile && dist <= sightRange)
            {
                _state = NpcBehaviorState.ChaseAndAttack;
                return;
            }

            if (role == NpcRole.Police)
            {
                int wanted = WantedSystem.Instance != null ? WantedSystem.Instance.Stars : 0;
                if (wanted > 0 && dist <= sightRange * 1.3f)
                {
                    _state = NpcBehaviorState.ChaseAndAttack;
                }
                else if (wanted == 0 && _state == NpcBehaviorState.ChaseAndAttack)
                {
                    _state = NpcBehaviorState.Wander;
                }
            }
        }

        private void UpdateCombat(float dt)
        {
            if (_target == null)
            {
                _state = NpcBehaviorState.Wander;
                return;
            }

            float dist = FlatDistance(transform.position, _target.position);
            if (dist > attackRange * 0.8f)
            {
                MoveToward(_target.position, runSpeed, dt);
            }
            else
            {
                RotateToward(_target.position, dt);
                UpdateAnimator(0f);
            }

            if (dist <= attackRange && Time.time >= _nextAttackTime)
            {
                _nextAttackTime = Time.time + fireIntervalSeconds;
                IDamageable targetDamageable = _target.GetComponentInParent<IDamageable>();
                if (targetDamageable != null && targetDamageable.IsAlive)
                {
                    Vector3 dir = (_target.position - transform.position).normalized;
                    targetDamageable.ApplyDamage(attackDamage, _target.position, dir, gameObject);
                }
            }
        }

        private void MoveToward(Vector3 destination, float speed, float dt)
        {
            Vector3 toTarget = destination - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.001f)
            {
                UpdateAnimator(0f);
                return;
            }

            Vector3 dir = toTarget.normalized;
            RotateToward(destination, dt);
            transform.position += dir * (speed * dt);
            UpdateAnimator(speed);
        }

        private void RotateToward(Vector3 destination, float dt)
        {
            Vector3 dir = destination - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
            {
                return;
            }

            Quaternion desired = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, turnSpeedDegrees * dt);
        }

        private void PickNewWaypoint()
        {
            Vector2 offset = Random.insideUnitCircle * wanderRadius;
            _waypoint = new Vector3(_origin.x + offset.x, transform.position.y, _origin.z + offset.y);
        }

        private void EnsurePlayerTarget()
        {
            if (_target != null)
            {
                return;
            }

            PlayerController pc = FindObjectOfType<PlayerController>();
            if (pc != null)
            {
                _target = pc.transform;
            }
        }

        private void OnDamaged(float amount)
        {
            if (_state == NpcBehaviorState.Dead)
            {
                return;
            }

            if (role == NpcRole.Civilian)
            {
                _state = NpcBehaviorState.Flee;
                _stateTimer = 8f;
            }
            else
            {
                _state = NpcBehaviorState.ChaseAndAttack;
            }
        }

        private void OnShotHeard(int weight, Vector3 shotPosition)
        {
            if (_state == NpcBehaviorState.Dead || role != NpcRole.Civilian)
            {
                return;
            }

            if (FlatDistance(transform.position, shotPosition) <= 32f)
            {
                _state = NpcBehaviorState.Flee;
                _stateTimer = 6f;
            }
        }

        private void OnDied(NpcHealth health, GameObject attacker)
        {
            _state = NpcBehaviorState.Dead;
            UpdateAnimator(0f);
        }

        private void UpdateAnimator(float speed)
        {
            if (animator != null)
            {
                animator.SetFloat(SpeedHash, speed);
            }
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
