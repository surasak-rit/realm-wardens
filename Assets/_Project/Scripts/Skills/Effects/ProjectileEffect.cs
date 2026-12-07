using RealmWardens.Combat;
using RealmWardens.Core.Services;
using UnityEngine;

namespace RealmWardens.Skills
{
    /// <summary>
    /// Fires a pooled <see cref="Projectile"/> from the caster's muzzle. When it hits (or reaches its range and
    /// <c>explodeAtEnd</c> is set) it runs <c>onHit</c> at the impact: Damage for single hits, AreaDamage (Point) for blasts.
    /// </summary>
    [CreateAssetMenu(menuName = "RealmWardens/Skills/Effects/Projectile", fileName = "Fx_Projectile")]
    public sealed class ProjectileEffect : SkillEffect
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField, Min(0.1f)] private float _speed = 18f;
        [Tooltip("Follows the target while it lives (arrows, bolts). Off = flies straight and hits the first hostile.")]
        [SerializeField] private bool _homing = true;
        [SerializeField, Min(0.05f)] private float _hitRadius = 0.35f;
        [Tooltip("Flight distance = range × this (no target: stops there).")]
        [SerializeField, Min(1f)] private float _rangeMultiplier = 1.3f;
        [Tooltip("Run onHit where the projectile stops even if it hit nothing (blasts).")]
        [SerializeField] private bool _explodeAtEnd;
        [Tooltip("Random sideways spread in degrees (bursts).")]
        [SerializeField, Range(0f, 30f)] private float _spread;
        [SerializeField] private SkillEffect[] _onHit = new SkillEffect[0];

        public GameObject Prefab => _prefab;
        public float Speed => _speed;
        public bool Homing => _homing;
        public float HitRadius => _hitRadius;
        public bool ExplodeAtEnd => _explodeAtEnd;

        public override void Apply(in SkillContext ctx, ITargetable target, Vector3 point)
        {
            if (_prefab == null || !ServiceLocator.Global.TryGet<PrefabPools>(out var pools)) return;

            Vector3 from = ctx.CasterAlive ? ctx.Caster.MuzzlePosition : ctx.Origin;
            Vector3 aim = target != null ? target.AimPoint : point + Vector3.up * (from.y - point.y);
            Vector3 dir = aim - from;
            if (dir.sqrMagnitude < 1e-4f) dir = ctx.Forward;
            dir.Normalize();
            if (_spread > 0f)
                dir = Quaternion.AngleAxis((CombatRandom.Value01() * 2f - 1f) * _spread, Vector3.up) * dir;

            float maxDistance = Mathf.Max(1f, ctx.Stats.AttackRange) * _rangeMultiplier;
            var go = pools.Spawn(_prefab, from, Quaternion.LookRotation(dir));
            if (go != null && go.TryGetComponent(out Projectile p))
                p.Launch(this, ctx, _homing ? target : null, dir, maxDistance);
        }

        /// <summary>Called by the projectile on impact.</summary>
        public void OnImpact(in SkillContext ctx, ITargetable hit, Vector3 point) => ApplyAll(_onHit, ctx, hit, point);

        public override void Prewarm(PrefabPools pools, int count)
        {
            if (_prefab != null) pools.Prewarm(_prefab, count);
            if (_onHit == null) return;
            for (int i = 0; i < _onHit.Length; i++)
                if (_onHit[i] != null) _onHit[i].Prewarm(pools, count);
        }

#if UNITY_EDITOR
        public void EditorInit(GameObject prefab, float speed, bool homing, float hitRadius, float rangeMultiplier,
            bool explodeAtEnd, float spread, params SkillEffect[] onHit)
        {
            _prefab = prefab;
            _speed = speed;
            _homing = homing;
            _hitRadius = hitRadius;
            _rangeMultiplier = rangeMultiplier;
            _explodeAtEnd = explodeAtEnd;
            _spread = spread;
            _onHit = onHit ?? new SkillEffect[0];
        }
#endif
    }
}
