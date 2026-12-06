using System;
using System.IO;

namespace RealmWardens.Core.Save
{
    /// <summary>
    /// Stores each key as &lt;directory&gt;/&lt;key&gt;.json. Writes go to a temp file first and the
    /// previous file is kept as .bak, so a crash mid-write never destroys the last good save.
    /// </summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string _directory;

        public FileSaveStorage(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException("Directory is required.", nameof(directory));
            _directory = directory;
            Directory.CreateDirectory(_directory);
        }

        public string DirectoryPath => _directory;

        public bool Exists(string key) => File.Exists(PathFor(key));

        public string Read(string key)
        {
            var path = PathFor(key);
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        public string ReadBackup(string key)
        {
            var path = PathFor(key) + ".bak";
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        public void Write(string key, string data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            var path = PathFor(key);
            var tmp = path + ".tmp";
            var bak = path + ".bak";

            File.WriteAllText(tmp, data);
            if (File.Exists(path))
            {
                File.Copy(path, bak, overwrite: true);
                File.Delete(path);
            }
            File.Move(tmp, path);
        }

        public void Delete(string key)
        {
            var path = PathFor(key);
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
        }

        private string PathFor(string key)
        {
            SaveKeys.Validate(key);
            return Path.Combine(_directory, key + ".json");
        }
    }

    internal static class SaveKeys
    {
        public static void Validate(string key)
        {
            if (string.IsNullOrEmpty(key)) throw new ArgumentException("Save key is required.", nameof(key));
            foreach (char c in key)
            {
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-';
                if (!ok) throw new ArgumentException($"Save key '{key}' may only contain letters, digits, '_' and '-'.", nameof(key));
            }
        }
    }
}
