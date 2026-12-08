namespace RealmWardens.Core.Chibi
{
    /// <summary>At most two bone influences per vertex (mobile budget, CharacterArt-Chibi 6.1), heaviest first.</summary>
    public readonly struct BoneWeight2
    {
        public readonly int Bone0;
        public readonly int Bone1;
        public readonly float Weight0;
        public readonly float Weight1;

        public BoneWeight2(int bone0, float weight0, int bone1, float weight1)
        {
            if (bone0 == bone1 || weight1 <= 0f)
            {
                Bone0 = bone0;
                Weight0 = 1f;
                Bone1 = bone0;
                Weight1 = 0f;
                return;
            }
            float sum = weight0 + weight1;
            weight0 /= sum;
            weight1 /= sum;
            if (weight1 > weight0)
            {
                (bone0, bone1) = (bone1, bone0);
                (weight0, weight1) = (weight1, weight0);
            }
            Bone0 = bone0;
            Bone1 = bone1;
            Weight0 = weight0;
            Weight1 = weight1;
        }

        public static BoneWeight2 Rigid(int bone) => new BoneWeight2(bone, 1f, bone, 0f);
    }
}
