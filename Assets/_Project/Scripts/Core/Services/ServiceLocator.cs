using System;
using System.Collections.Generic;

namespace RealmWardens.Core.Services
{
    /// <summary>
    /// Minimal service registry. Register services once at boot (GameBootstrap),
    /// resolve them in Awake/Start and cache the reference — never resolve in Update.
    /// </summary>
    public sealed class ServiceLocator
    {
        public static ServiceLocator Global { get; private set; } = new ServiceLocator();

        /// <summary>Replace the global locator (call on domain reload / in tests).</summary>
        public static void ResetGlobal() => Global = new ServiceLocator();

        private readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        public void Register<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (_services.ContainsKey(typeof(T)))
                throw new InvalidOperationException($"Service {typeof(T).Name} is already registered. Use Replace to swap it.");
            _services[typeof(T)] = service;
        }

        public void Replace<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            _services[typeof(T)] = service;
        }

        public bool Unregister<T>() where T : class => _services.Remove(typeof(T));

        public T Get<T>() where T : class
        {
            if (_services.TryGetValue(typeof(T), out var service)) return (T)service;
            throw new InvalidOperationException($"Service {typeof(T).Name} is not registered.");
        }

        public bool TryGet<T>(out T service) where T : class
        {
            if (_services.TryGetValue(typeof(T), out var obj))
            {
                service = (T)obj;
                return true;
            }
            service = null;
            return false;
        }

        public bool IsRegistered<T>() where T : class => _services.ContainsKey(typeof(T));

        public void Clear() => _services.Clear();
    }
}
