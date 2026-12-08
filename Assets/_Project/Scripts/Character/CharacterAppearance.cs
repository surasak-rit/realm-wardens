using System.Collections.Generic;
using RealmWardens.Core.Character;
using UnityEngine;

namespace RealmWardens.Character
{
    /// <summary>
    /// Builds a character's look from a <see cref="CharacterProfile"/> (GDD 3.1):
    /// a rig (primitive placeholder or the race's Humanoid prefab), the chosen parts, race features
    /// and the class weapon. Colors use one shared material + MaterialPropertyBlock (no material per character).
    /// Rebuilding creates objects, so call it from menus/loading only — never during combat.
    /// </summary>
    public sealed class CharacterAppearance : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        // Placeholder rig layout (metres, chibi ~1:3 head-to-body before race scale).
        private static readonly Vector3 TorsoPos = new Vector3(0f, 0.62f, 0f);
        private static readonly Vector3 HeadPos = new Vector3(0f, 1.2f, 0f);
        private static readonly Vector3 ArmRightPos = new Vector3(0.3f, 0.84f, 0f);
        private static readonly Vector3 ArmLeftPos = new Vector3(-0.3f, 0.84f, 0f);
        private static readonly Vector3 HandOffset = new Vector3(0f, -0.34f, 0.06f);
        private static readonly Vector3 BackPos = new Vector3(0f, 0.72f, -0.22f);
        private static readonly Vector3 LegRightPos = new Vector3(0.12f, 0.34f, 0f);
        private static readonly Vector3 LegLeftPos = new Vector3(-0.12f, 0.34f, 0f);
        private const float OutfitDarken = 0.65f;

        [Tooltip("Shared material for primitive pieces (URP Simple Lit). Tinted per renderer.")]
        [SerializeField] private Material _placeholderMaterial;

        private readonly Dictionary<PartAnchor, Transform> _anchors = new Dictionary<PartAnchor, Transform>();
        private readonly List<TintedRenderer> _tinted = new List<TintedRenderer>();
        private readonly List<GameObject> _weaponObjects = new List<GameObject>();
        private readonly Color[] _colors = { Color.white, Color.white, Color.white, Color.white };
        private MaterialPropertyBlock _mpb;
        private Transform _visualRoot;
        private Transform _rigRoot;
        private Dictionary<string, Transform> _bonesByName;
        private Animator _rigAnimator;
        private ChibiRig _chibi;
        private bool _usesPlaceholderRig;

        private struct TintedRenderer
        {
            public Renderer Renderer;
            public PieceTint Tint;
            public Color Fixed;
            public bool IsWeapon;
        }

        /// <summary>Scaled root of everything visible. Animate this for bobbing / turning.</summary>
        public Transform VisualRoot => _visualRoot;

        public bool IsBuilt => _visualRoot != null;

        /// <summary>Animator of the race's Humanoid rig; null for the primitive placeholder rig.</summary>
        public Animator RigAnimator => _rigAnimator;

        /// <summary>True when the primitive placeholder rig is used (animate it with <see cref="PlaceholderRigAnimator"/>).</summary>
        public bool IsPlaceholderRig => _visualRoot != null && _usesPlaceholderRig;

        /// <summary>The generated chibi rig (CharacterArt-Chibi), or null for other rigs.</summary>
        public ChibiRig Chibi => _chibi;

        /// <summary>Raised after every <see cref="Build"/>.</summary>
        public event System.Action Built;

        public Material PlaceholderMaterial
        {
            get => _placeholderMaterial;
            set => _placeholderMaterial = value;
        }

        public Transform GetAnchor(PartAnchor anchor)
        {
            if (_anchors.TryGetValue(anchor, out var t) && t != null) return t;
            return _visualRoot != null ? _visualRoot : transform;
        }

        /// <summary>Rebuilds the whole character. <paramref name="parts"/> resolves part ids.</summary>
        public void Build(CharacterProfile profile, RaceDefinition race, IAppearancePartSource parts)
        {
            Clear();
            if (profile == null || race == null)
            {
                Debug.LogWarning("[Appearance] Missing profile or race; nothing to build.", this);
                return;
            }

            _visualRoot = new GameObject("Visual").transform;
            _visualRoot.SetParent(transform, false);
            _visualRoot.localScale = race.CharacterScale;

            if (race.RigPrefab != null) BuildHumanoidRig(race.RigPrefab);
            else BuildPlaceholderRig();

            if (_chibi != null)
            {
                // Race proportions and the base hair are baked into the chibi meshes; primitive race features and
                // appearance parts would not fit it (chibi part swapping arrives in Phase C2).
                _visualRoot.localScale = Vector3.one;
                ApplyColors(profile);
                Built?.Invoke();
                return;
            }

            AddPieces(race.FeaturePieces);
            foreach (var slot in AppearanceSlots.All)
            {
                var id = profile.GetPart(slot);
                if (string.IsNullOrEmpty(id)) continue;
                var part = parts?.GetPart(id);
                if (part == null)
                {
                    Debug.LogWarning($"[Appearance] Part '{id}' ({slot}) not found.", this);
                    continue;
                }
                AddPart(part);
            }

            ApplyColors(profile);
            Built?.Invoke();
        }

        /// <summary>Updates colors only (cheap; no objects created).</summary>
        public void ApplyColors(CharacterProfile profile)
        {
            if (profile == null) return;
            for (int i = 0; i < AppearanceSlots.AllColors.Length; i++)
            {
                var channel = AppearanceSlots.AllColors[i];
                _colors[(int)channel] = ColorConvert.FromHex(profile.GetColor(channel), Color.white);
            }

            ApplyCachedColors();
        }

        /// <summary>Shows the class weapon: a real prefab if given, otherwise primitive pieces.</summary>
        public void SetWeapon(IReadOnlyList<PrimitivePiece> pieces, GameObject prefab)
        {
            foreach (var go in _weaponObjects) DestroySafe(go);
            _weaponObjects.Clear();
            for (int i = _tinted.Count - 1; i >= 0; i--)
                if (_tinted[i].IsWeapon || _tinted[i].Renderer == null) _tinted.RemoveAt(i);
            if (_visualRoot == null) return;

            if (prefab != null)
            {
                var weapon = Instantiate(prefab, GetAnchor(PartAnchor.HandRight), false);
                _weaponObjects.Add(weapon);
                return;
            }
            if (pieces == null) return;
            for (int i = 0; i < pieces.Count; i++)
                _weaponObjects.Add(CreatePiece(pieces[i], isWeapon: true));
            ApplyCachedColors();
        }

        public void Clear()
        {
            if (_visualRoot != null) DestroySafe(_visualRoot.gameObject);
            _visualRoot = null;
            _rigRoot = null;
            _bonesByName = null;
            _rigAnimator = null;
            _chibi = null;
            _anchors.Clear();
            _tinted.Clear();
            _weaponObjects.Clear();
        }

        private void BuildPlaceholderRig()
        {
            _usesPlaceholderRig = true;
            _rigRoot = _visualRoot;
            _anchors[PartAnchor.Root] = _visualRoot;
            _anchors[PartAnchor.Torso] = NewAnchor("Torso", _visualRoot, TorsoPos);
            _anchors[PartAnchor.Head] = NewAnchor("Head", _visualRoot, HeadPos);
            _anchors[PartAnchor.Back] = NewAnchor("Back", _visualRoot, BackPos);
            var armR = NewAnchor("ArmR", _visualRoot, ArmRightPos);
            var armL = NewAnchor("ArmL", _visualRoot, ArmLeftPos);
            _anchors[PartAnchor.ArmRight] = armR;
            _anchors[PartAnchor.ArmLeft] = armL;
            _anchors[PartAnchor.HandRight] = NewAnchor("HandR", armR, HandOffset);
            _anchors[PartAnchor.HandLeft] = NewAnchor("HandL", armL, HandOffset);
            _anchors[PartAnchor.LegRight] = NewAnchor("LegR", _visualRoot, LegRightPos);
            _anchors[PartAnchor.LegLeft] = NewAnchor("LegL", _visualRoot, LegLeftPos);
        }

        private void BuildHumanoidRig(GameObject rigPrefab)
        {
            _usesPlaceholderRig = false;
            var rig = Instantiate(rigPrefab, _visualRoot, false);
            _rigRoot = rig.transform;
            _bonesByName = new Dictionary<string, Transform>();
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
                if (!_bonesByName.ContainsKey(t.name)) _bonesByName.Add(t.name, t);

            var animator = rig.GetComponentInChildren<Animator>();
            Transform Bone(HumanBodyBones b) =>
                animator != null && animator.isHuman ? animator.GetBoneTransform(b) : null;

            _anchors[PartAnchor.Root] = _rigRoot;
            _anchors[PartAnchor.Torso] = Bone(HumanBodyBones.Chest) ?? _rigRoot;
            _anchors[PartAnchor.Head] = Bone(HumanBodyBones.Head) ?? _rigRoot;
            _anchors[PartAnchor.Back] = Bone(HumanBodyBones.UpperChest) ?? Bone(HumanBodyBones.Chest) ?? _rigRoot;
            _anchors[PartAnchor.ArmRight] = Bone(HumanBodyBones.RightUpperArm) ?? _rigRoot;
            _anchors[PartAnchor.ArmLeft] = Bone(HumanBodyBones.LeftUpperArm) ?? _rigRoot;
            _anchors[PartAnchor.HandRight] = Bone(HumanBodyBones.RightHand) ?? _rigRoot;
            _anchors[PartAnchor.HandLeft] = Bone(HumanBodyBones.LeftHand) ?? _rigRoot;
            _anchors[PartAnchor.LegRight] = Bone(HumanBodyBones.RightUpperLeg) ?? _rigRoot;
            _anchors[PartAnchor.LegLeft] = Bone(HumanBodyBones.LeftUpperLeg) ?? _rigRoot;
            _rigAnimator = animator != null && animator.isHuman ? animator : null;

            _chibi = rig.GetComponent<ChibiRig>();
            if (_chibi != null)
            {
                // Old primitive weapons expect the placeholder hand frame; the chibi rig provides matching anchors.
                if (_chibi.WeaponAnchorRight != null) _anchors[PartAnchor.HandRight] = _chibi.WeaponAnchorRight;
                if (_chibi.WeaponAnchorLeft != null) _anchors[PartAnchor.HandLeft] = _chibi.WeaponAnchorLeft;
                var back = _chibi.GetSocket(Core.Chibi.ChibiBones.SocketBack);
                if (back != null) _anchors[PartAnchor.Back] = back;
            }
            if (_rigAnimator == null)
                Debug.LogWarning($"[Appearance] Rig '{rigPrefab.name}' has no Humanoid Animator; parts attach to its root.", this);
        }

        private void AddPart(AppearancePartDefinition part)
        {
            if (part.MeshPrefab != null)
            {
                if (_bonesByName != null) AddSkinnedPart(part);
                else Debug.LogWarning($"[Appearance] Part '{part.Id}' has a mesh but the race has no rig prefab; using its placeholder pieces.", this);
            }
            AddPieces(part.Pieces);
        }

        private void AddSkinnedPart(AppearancePartDefinition part)
        {
            var instance = Instantiate(part.MeshPrefab, _rigRoot, false);
            foreach (var smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var bones = smr.bones;
                for (int i = 0; i < bones.Length; i++)
                    if (bones[i] != null && _bonesByName.TryGetValue(bones[i].name, out var match)) bones[i] = match;
                smr.bones = bones;
                if (smr.rootBone != null && _bonesByName.TryGetValue(smr.rootBone.name, out var root)) smr.rootBone = root;
                _tinted.Add(new TintedRenderer { Renderer = smr, Tint = part.MeshTint });
            }
        }

        private void AddPieces(PrimitivePiece[] pieces)
        {
            if (pieces == null) return;
            for (int i = 0; i < pieces.Length; i++) CreatePiece(pieces[i]);
        }

        private GameObject CreatePiece(in PrimitivePiece piece, bool isWeapon = false)
        {
            var go = new GameObject(piece.shape.ToString());
            go.transform.SetParent(GetAnchor(piece.anchor), false);
            go.transform.localPosition = piece.position;
            go.transform.localRotation = Quaternion.Euler(piece.rotation);
            go.transform.localScale = piece.scale == Vector3.zero ? Vector3.one : piece.scale;
            go.AddComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Get(piece.shape);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _placeholderMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            _tinted.Add(new TintedRenderer { Renderer = r, Tint = piece.tint, Fixed = piece.fixedColor, IsWeapon = isWeapon });
            return go;
        }

        private void ApplyCachedColors()
        {
            if (_chibi != null)
                _chibi.ApplyColors(_colors[(int)ColorChannel.Skin], _colors[(int)ColorChannel.Hair],
                    _colors[(int)ColorChannel.Eyes], _colors[(int)ColorChannel.Outfit]);
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            for (int i = 0; i < _tinted.Count; i++)
            {
                var t = _tinted[i];
                if (t.Renderer == null) continue;
                var color = ColorFor(t.Tint, t.Fixed);
                t.Renderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, color);
                _mpb.SetColor(ColorId, color);
                t.Renderer.SetPropertyBlock(_mpb);
            }
        }

        private Color ColorFor(PieceTint tint, Color fixedColor)
        {
            switch (tint)
            {
                case PieceTint.Skin: return _colors[(int)ColorChannel.Skin];
                case PieceTint.Hair: return _colors[(int)ColorChannel.Hair];
                case PieceTint.Eyes: return _colors[(int)ColorChannel.Eyes];
                case PieceTint.Outfit: return _colors[(int)ColorChannel.Outfit];
                case PieceTint.OutfitDark:
                    var o = _colors[(int)ColorChannel.Outfit];
                    return new Color(o.r * OutfitDarken, o.g * OutfitDarken, o.b * OutfitDarken, 1f);
                default: return fixedColor;
            }
        }

        private static Transform NewAnchor(string name, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        private static void DestroySafe(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }
    }
}
