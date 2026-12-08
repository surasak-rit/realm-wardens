namespace RealmWardens.Core.Chibi
{
    /// <summary>
    /// Standard bone and socket names (CharacterArt-Chibi 3.1, 4) — Mixamo names without the "mixamorig:" prefix.
    /// Every race uses the same names and hierarchy so animations and parts are shared.
    /// </summary>
    public static class ChibiBones
    {
        public const string Rig = "Rig";
        public const string Hips = "Hips";
        public const string Spine = "Spine";
        public const string Spine1 = "Spine1";
        public const string Spine2 = "Spine2";
        public const string Neck = "Neck";
        public const string Head = "Head";
        public const string HeadTopEnd = "HeadTop_End";
        /// <summary>Not a humanoid bone: eyes are bound to it (blink = scale Y).</summary>
        public const string FaceRig = "FaceRig";

        public static string Shoulder(Side s) => s.Prefix() + "Shoulder";
        public static string Arm(Side s) => s.Prefix() + "Arm";
        public static string ForeArm(Side s) => s.Prefix() + "ForeArm";
        public static string Hand(Side s) => s.Prefix() + "Hand";
        public static string Thumb1(Side s) => s.Prefix() + "HandThumb1";
        public static string HandEnd(Side s) => s.Prefix() + "Hand_End";
        public static string UpLeg(Side s) => s.Prefix() + "UpLeg";
        public static string Leg(Side s) => s.Prefix() + "Leg";
        public static string Foot(Side s) => s.Prefix() + "Foot";
        public static string ToeBase(Side s) => s.Prefix() + "ToeBase";
        public static string ToeEnd(Side s) => s.Prefix() + "Toe_End";

        // Sockets (not in the Avatar).
        public const string SocketRightHand = "Socket_RightHand";
        public const string SocketLeftHand = "Socket_LeftHand";
        public const string SocketBack = "Socket_Back";
        public const string SocketShoulderL = "Socket_ShoulderL";
        public const string SocketShoulderR = "Socket_ShoulderR";
        public const string SocketHead = "Socket_Head";
        public const string SocketOverhead = "Socket_Overhead";
        public const string SocketFamiliarOrbit = "Socket_FamiliarOrbit";

        public static readonly string[] AllSockets =
        {
            SocketRightHand, SocketLeftHand, SocketBack, SocketShoulderL, SocketShoulderR, SocketHead, SocketOverhead,
            SocketFamiliarOrbit,
        };

        /// <summary>
        /// Extra hand anchors for the existing primitive weapons (built for the old placeholder rig: arm hanging,
        /// weapon pointing +Z). Removed once weapons follow the socket pivot standard (Phase C3).
        /// </summary>
        public const string WeaponAnchorRight = "Anchor_WeaponRight";
        public const string WeaponAnchorLeft = "Anchor_WeaponLeft";
    }

    public enum Side
    {
        Left = -1,
        Right = 1,
    }

    public static class SideExtensions
    {
        public static string Prefix(this Side s) => s == Side.Left ? "Left" : "Right";
        /// <summary>−1 for left (−X), +1 for right.</summary>
        public static float Sign(this Side s) => s == Side.Left ? -1f : 1f;
    }
}
