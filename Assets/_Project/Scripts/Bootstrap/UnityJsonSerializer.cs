using RealmWardens.Core.Save;
using UnityEngine;

namespace RealmWardens.Bootstrap
{
    /// <summary>
    /// JsonUtility-based serializer. Only public fields / [SerializeField] fields of
    /// [Serializable] types are saved — no dictionaries or properties.
    /// </summary>
    public sealed class UnityJsonSerializer : ISerializer
    {
        public string Serialize<T>(T value) => JsonUtility.ToJson(value, Debug.isDebugBuild);

        public T Deserialize<T>(string data) => JsonUtility.FromJson<T>(data);
    }
}
