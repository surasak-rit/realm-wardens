namespace RealmWardens.Core.Chibi
{
    /// <summary>One skinned mesh of a character (body, head, hair…), keyed by a stable part id.</summary>
    public sealed class ChibiPart
    {
        public readonly string Id;
        public readonly MeshData Mesh;
        public readonly int TriangleBudget;

        public ChibiPart(string id, MeshData mesh, int triangleBudget)
        {
            Id = id;
            Mesh = mesh;
            TriangleBudget = triangleBudget;
        }
    }
}
