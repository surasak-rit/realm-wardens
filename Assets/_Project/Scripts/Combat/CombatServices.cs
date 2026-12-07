using RealmWardens.Core.Services;
using UnityEngine;

namespace RealmWardens.Combat
{
    /// <summary>
    /// Scene object that registers combat services (tuning, prefab pools) before anything else wakes up.
    /// Put exactly one in every fighting scene (the Sandbox builder adds it).
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class CombatServices : MonoBehaviour
    {
        [SerializeField] private CombatTuning _tuning;

        public PrefabPools Pools { get; private set; }
        public CombatTuning Tuning => _tuning;

        private void Awake()
        {
            if (_tuning == null)
            {
                Debug.LogWarning("[Combat] CombatTuning is not assigned; using built-in defaults.", this);
                _tuning = ScriptableObject.CreateInstance<CombatTuning>();
            }
            Pools = new PrefabPools(transform);
            var services = ServiceLocator.Global;
            services.Replace(_tuning);
            services.Replace(Pools);
        }

        private void OnDestroy()
        {
            var services = ServiceLocator.Global;
            if (services.TryGet<PrefabPools>(out var p) && p == Pools) services.Unregister<PrefabPools>();
            if (services.TryGet<CombatTuning>(out var t) && t == _tuning) services.Unregister<CombatTuning>();
        }
    }
}
