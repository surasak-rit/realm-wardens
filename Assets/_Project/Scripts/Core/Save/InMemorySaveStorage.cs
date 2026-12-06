using System.Collections.Generic;

namespace RealmWardens.Core.Save
{
    /// <summary>Storage kept in memory — for tests and editor tools.</summary>
    public sealed class InMemorySaveStorage : ISaveStorage
    {
        private readonly Dictionary<string, string> _main = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _backup = new Dictionary<string, string>();

        public bool Exists(string key)
        {
            SaveKeys.Validate(key);
            return _main.ContainsKey(key);
        }

        public string Read(string key)
        {
            SaveKeys.Validate(key);
            return _main.TryGetValue(key, out var v) ? v : null;
        }

        public string ReadBackup(string key)
        {
            SaveKeys.Validate(key);
            return _backup.TryGetValue(key, out var v) ? v : null;
        }

        public void Write(string key, string data)
        {
            SaveKeys.Validate(key);
            if (_main.TryGetValue(key, out var previous)) _backup[key] = previous;
            _main[key] = data;
        }

        public void Delete(string key)
        {
            SaveKeys.Validate(key);
            _main.Remove(key);
            _backup.Remove(key);
        }

        /// <summary>Test helper: overwrite the main copy without touching the backup.</summary>
        public void Corrupt(string key, string garbage) => _main[key] = garbage;
    }
}
