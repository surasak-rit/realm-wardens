using RealmWardens.Bootstrap;
using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Skills
{
    /// <summary>
    /// Pooled projectile. Homing projectiles chase their target's aim point; straight ones hit the first hostile
    /// unit they pass (checked against <see cref="TargetRegistry"/>). Each frame the flight segment is ray-cast
    /// (<see cref="LineOfSight"/>) so shots never pass through walls, trees or buildings: a hostile building /
    /// obstacle in the way takes the hit, anything else stops the shot (blasts still explode there).
    /// Returns to the pool on impact. No allocation per frame.
    /// </summary>
    public sealed class Projectile : MonoBehaviour
    {
        private ProjectileEffect _effect;
        private SkillContext _ctx;
        private ITargetable _target;
        private HealthComponent _shooter;
        private Vector3 _direction;
        private float _travelled;
        private float _maxDistance;
        private bool _flying;
        private PooledObject _pooled;

        public void Launch(ProjectileEffect effect, in SkillContext ctx, ITargetable target, Vector3 direction, float maxDistance)
        {
            _effect = effect;
            _ctx = ctx;
            _target = target;
            _shooter = ctx.CasterAlive ? ctx.Caster.Health : null;
            _direction = direction;
            _travelled = 0f;
            _maxDistance = maxDistance;
            _flying = true;
        }

        private void Update()
        {
            if (!_flying) return;
            float step = _effect.Speed * Time.deltaTime;
            var pos = transform.position;
            bool reachesTarget = false;

            if (_target != null && _target.IsAlive)
            {
                var to = _target.AimPoint - pos;
                float dist = to.magnitude;
                if (dist <= step + _effect.HitRadius)
                {
                    reachesTarget = true;
                    step = dist;
                }
                if (dist > 1e-4f) _direction = to / dist;
            }
            else
            {
                _target = null; // target died mid-flight: keep flying straight
            }

            var next = pos + _direction * step;

            // Walls, trees and buildings stop the shot before it can reach anything behind them.
            if (step > 0f && LineOfSight.FindFirst(pos, next, _shooter, null, _ctx.Team, out var blockPoint, out var blocker, out var kind))
            {
                if (kind == SightHit.Impact) Impact(blocker, blockPoint);
                else if (_effect.ExplodeAtEnd) Impact(null, blockPoint);
                else Finish();
                return;
            }

            if (reachesTarget)
            {
                Impact(_target, _target.AimPoint);
                return;
            }

            _travelled += step;
            transform.SetPositionAndRotation(next, Quaternion.LookRotation(_direction));

            if (_target == null)
            {
                var hit = FindHit(next);
                if (hit != null)
                {
                    Impact(hit, next);
                    return;
                }
            }

            if (_travelled >= _maxDistance)
            {
                if (_effect.ExplodeAtEnd) Impact(null, new Vector3(next.x, 0f, next.z));
                else Finish();
            }
        }

        private ITargetable FindHit(Vector3 pos)
        {
            for (int i = 0; i < TargetRegistry.Count; i++)
            {
                var t = TargetRegistry.Get(i);
                if (!t.IsAlive || !TeamRules.IsHostile(_ctx.Team, t.Team)) continue;
                var p = t.Position;
                float dx = p.x - pos.x, dz = p.z - pos.z;
                float r = _effect.HitRadius + t.Radius;
                if (dx * dx + dz * dz <= r * r) return t;
            }
            return null;
        }

        private void Impact(ITargetable hit, Vector3 point)
        {
            _flying = false;
            _effect.OnImpact(_ctx, hit, point);
            Finish();
        }

        private void Finish()
        {
            _flying = false;
            _target = null;
            _shooter = null;
            _ctx = default;
            if (_pooled == null) _pooled = GetComponent<PooledObject>(); // added by the pool after Awake
            if (_pooled != null) _pooled.Despawn();
            else gameObject.SetActive(false);
        }
    }
}
