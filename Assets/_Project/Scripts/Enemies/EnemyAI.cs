using RealmWardens.Classes;
using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace RealmWardens.Enemies
{
    /// <summary>
    /// Walks towards the nearest player inside aggro range and stops at attack range (GDD 3.6) once its
    /// <see cref="BasicAttack"/> has a target (ranged units keep moving while a wall blocks their shot). Uses the
    /// NavMeshAgent when the scene has a NavMesh (baked at runtime by <see cref="NavMeshRuntimeBaker"/>);
    /// otherwise moves straight at the target. Turns itself (agent rotation is off). No allocation per frame.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    public sealed class EnemyAI : MonoBehaviour, IDisplaceable
    {
        [SerializeField] private float _turnSpeed = 540f;
        [Tooltip("Stop at this fraction of attack range so the target stays in reach.")]
        [SerializeField, Range(0.3f, 1f)] private float _stopFraction = 0.8f;
        [Tooltip("Seconds between path updates (path finding is not done every frame).")]
        [SerializeField, Min(0.05f)] private float _repathInterval = 0.25f;

        private HealthComponent _health;
        private BasicAttack _attack;
        private NavMeshAgent _agent;
        private float _moveSpeed = 3f;
        private float _attackRange = 1.5f;
        private float _aggroRange = 14f;
        private float _nextRepath;
        private bool _stopped;
        private float _speed01;

        public float Speed01 => _speed01;
        public ITargetable Target { get; private set; }

        private bool UsesAgent => _agent != null && _agent.enabled && _agent.isOnNavMesh;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            _attack = GetComponent<BasicAttack>();
            _agent = GetComponent<NavMeshAgent>();
            if (_agent != null)
            {
                _agent.updateRotation = false;
                _agent.autoBraking = true;
            }
        }

        public void Setup(float moveSpeed, float attackRange, float aggroRange)
        {
            _moveSpeed = Mathf.Max(0f, moveSpeed);
            _attackRange = Mathf.Max(0.5f, attackRange);
            _aggroRange = Mathf.Max(_attackRange, aggroRange);
            if (_agent != null) _agent.stoppingDistance = 0f;
        }

        private void OnEnable()
        {
            _stopped = false;
            _nextRepath = 0f;
            Target = null;
            // Pooled spawn: put the agent where the spawner placed us.
            if (_agent != null && _agent.enabled && NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas))
                _agent.Warp(hit.position);
        }

        /// <summary>Stop moving (death). Re-enabled on the next spawn.</summary>
        public void Halt()
        {
            _stopped = true;
            StopMoving();
        }

        public void Displace(Vector3 worldDelta)
        {
            if (UsesAgent) _agent.Move(worldDelta);
            else transform.position += worldDelta;
        }

        private void Update()
        {
            if (_stopped || !_health.IsAlive)
            {
                _speed01 = 0f;
                return;
            }

            float speed = _moveSpeed * _health.MoveSpeedMultiplier;
            Target = TargetRegistry.FindNearest(Team.Enemy, transform.position, _aggroRange);
            if (Target == null || speed <= 0f)
            {
                StopMoving();
                return;
            }

            Vector3 to = Target.Position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            float stopAt = _attackRange * _stopFraction + Target.Radius;

            // In range but the attack has nothing to shoot at (a wall / building blocks a ranged attack's line of
            // sight): keep following the path, which leads around the obstacle, until the shot is clear.
            bool canAttack = _attack == null || !_attack.enabled || _attack.CurrentTarget != null;
            if (dist <= stopAt && canAttack)
            {
                StopMoving();
                Face(to);
                return;
            }

            if (UsesAgent)
            {
                _agent.speed = speed;
                _agent.isStopped = false;
                if (Time.time >= _nextRepath)
                {
                    _nextRepath = Time.time + _repathInterval;
                    _agent.SetDestination(Target.Position);
                }
                var v = _agent.velocity;
                v.y = 0f;
                _speed01 = _moveSpeed > 0f ? Mathf.Clamp01(v.magnitude / _moveSpeed) : 0f;
                Face(v.sqrMagnitude > 0.01f ? v : to);
            }
            else
            {
                Vector3 dir = to / dist;
                transform.position += dir * (speed * Time.deltaTime);
                _speed01 = _moveSpeed > 0f ? Mathf.Clamp01(speed / _moveSpeed) : 0f;
                Face(dir);
            }
        }

        private void StopMoving()
        {
            _speed01 = 0f;
            if (UsesAgent)
            {
                _agent.isStopped = true;
                _agent.velocity = Vector3.zero;
            }
        }

        private void Face(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f) return;
            var target = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, _turnSpeed * Time.deltaTime);
        }
    }
}
