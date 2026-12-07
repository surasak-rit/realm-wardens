using RealmWardens.Bootstrap;
using RealmWardens.Combat;
using RealmWardens.Core.Combat;
using UnityEngine;

namespace RealmWardens.Skills
{
    /// <summary>
    /// Pooled projectile. Homing projectiles chase their target's aim point; straight ones hit the first hostile
    /// they pass (checked against <see cref="TargetRegistry"/>, no physics). Returns to the pool on impact.
    /// </summary>
    public sealed class Projectile : MonoBehaviour
    {
        private ProjectileEffect _effect;
        private SkillContext _ctx;
        private ITargetable _target;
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

            if (_target != null && _target.IsAlive)
            {
                var to = _target.AimPoint - pos;
                float dist = to.magnitude;
                if (dist <= step + _effect.HitRadius)
                {
                    Impact(_target, _target.AimPoint);
                    return;
                }
                _direction = to / dist;
            }
            else
            {
                _target = null; // target died mid-flight: keep flying straight
            }

            pos += _direction * step;
            _travelled += step;
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(_direction));

            if (_target == null)
            {
                var hit = FindHit(pos);
                if (hit != null)
                {
                    Impact(hit, pos);
                    return;
                }
            }

            if (_travelled >= _maxDistance)
            {
                if (_effect.ExplodeAtEnd) Impact(null, new Vector3(pos.x, 0f, pos.z));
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
            _ctx = default;
            if (_pooled == null) _pooled = GetComponent<PooledObject>(); // added by the pool after Awake
            if (_pooled != null) _pooled.Despawn();
            else gameObject.SetActive(false);
        }
    }
}
