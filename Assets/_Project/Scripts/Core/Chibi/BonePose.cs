using System.Numerics;

namespace RealmWardens.Core.Chibi
{
    /// <summary>One transform of the chibi skeleton in T-pose: world position (root at origin), rotation identity.</summary>
    public readonly struct BonePose
    {
        public readonly string Name;
        /// <summary>Parent bone name; null for the top <see cref="ChibiBones.Rig"/>.</summary>
        public readonly string Parent;
        public readonly Vector3 Position;

        public BonePose(string name, string parent, Vector3 position)
        {
            Name = name;
            Parent = parent;
            Position = position;
        }
    }
}
