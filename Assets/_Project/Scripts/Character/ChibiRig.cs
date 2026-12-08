using System;
using System.Collections.Generic;
using RealmWardens.Core.Chibi;
using UnityEngine;
using NVector3 = System.Numerics.Vector3;
using NVector4 = System.Numerics.Vector4;

namespace RealmWardens.Character
{
    /// <summary>
    /// Root of a generated chibi character prefab (CharacterArt-Chibi 10): its skinned parts, sockets and color baking.
    /// Colors are baked into per-instance copies of the part meshes (vertex color × region tint) so every character
    /// shares one material and stays SRP-Batcher friendly. Call <see cref="ApplyColors"/> from menus / spawning only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChibiRig : MonoBehaviour
    {
        [SerializeField] private string _raceId = "";
        [SerializeField] private BodyBuild _build = BodyBuild.A;
        [SerializeField] private SkinnedMeshRenderer[] _parts = Array.Empty<SkinnedMeshRenderer>();
        [SerializeField] private Transform[] _sockets = Array.Empty<Transform>();
        [SerializeField] private Transform _faceRig = null;
        [SerializeField] private Transform _weaponAnchorRight = null;
        [SerializeField] private Transform _weaponAnchorLeft = null;

        private Mesh[] _bakedMeshes;
        private Color[][] _baseColors;
        private Color[] _scratch;
        private NVector4[] _numSource;
        private NVector4[] _numDest;

        public string RaceId => _raceId;
        public BodyBuild Build => _build;
        public IReadOnlyList<SkinnedMeshRenderer> Parts => _parts;
        public Transform FaceRig => _faceRig;

        /// <summary>Hand anchors in the old placeholder weapon frame (arm-down, weapon +Z). Phase C3 replaces them.</summary>
        public Transform WeaponAnchorRight => _weaponAnchorRight;
        public Transform WeaponAnchorLeft => _weaponAnchorLeft;

        public Transform GetSocket(string socketName)
        {
            for (int i = 0; i < _sockets.Length; i++)
                if (_sockets[i] != null && _sockets[i].name == socketName) return _sockets[i];
            return null;
        }

        /// <summary>Bakes player colors into every part. Allocates on first call (mesh copies) — never per frame.</summary>
        public void ApplyColors(Color skin, Color hair, Color eyes, Color outfit, bool enemy = false)
        {
            var palette = RegionPalette.Create(ToNum(skin), ToNum(hair), ToNum(eyes), ToNum(outfit), null, enemy);
            EnsureBakeBuffers();
            for (int p = 0; p < _parts.Length; p++)
            {
                if (_parts[p] == null || _bakedMeshes[p] == null) continue;
                var src = _baseColors[p];
                if (_numSource == null || _numSource.Length < src.Length)
                {
                    _numSource = new NVector4[src.Length];
                    _numDest = new NVector4[src.Length];
                    _scratch = new Color[src.Length];
                }
                for (int i = 0; i < src.Length; i++) _numSource[i] = new NVector4(src[i].r, src[i].g, src[i].b, src[i].a);
                RegionColorBaker.Bake(new ArraySegment<NVector4>(_numSource, 0, src.Length), palette, _numDest);
                var colors = src.Length == _scratch.Length ? _scratch : new Color[src.Length];
                for (int i = 0; i < src.Length; i++)
                    colors[i] = new Color(_numDest[i].X, _numDest[i].Y, _numDest[i].Z, _numDest[i].W);
                _bakedMeshes[p].colors = colors;
            }
        }

        private void EnsureBakeBuffers()
        {
            if (_bakedMeshes != null && _bakedMeshes.Length == _parts.Length) return;
            _bakedMeshes = new Mesh[_parts.Length];
            _baseColors = new Color[_parts.Length][];
            for (int p = 0; p < _parts.Length; p++)
            {
                var smr = _parts[p];
                if (smr == null || smr.sharedMesh == null) continue;
                var shared = smr.sharedMesh;
                if (!shared.isReadable)
                {
                    Debug.LogWarning($"[ChibiRig] Mesh '{shared.name}' is not readable; colors stay default.", this);
                    continue;
                }
                _baseColors[p] = shared.colors;
                var copy = Instantiate(shared);
                copy.name = shared.name + " (baked)";
                copy.hideFlags = HideFlags.DontSave;
                smr.sharedMesh = copy;
                _bakedMeshes[p] = copy;
            }
        }

        private void OnDestroy()
        {
            if (_bakedMeshes == null) return;
            foreach (var m in _bakedMeshes)
            {
                if (m == null) continue;
                if (Application.isPlaying) Destroy(m);
                else DestroyImmediate(m);
            }
            _bakedMeshes = null;
        }

        private static NVector3 ToNum(Color c) => new NVector3(c.r, c.g, c.b);

#if UNITY_EDITOR
        public void EditorInit(string raceId, BodyBuild build, SkinnedMeshRenderer[] parts, Transform[] sockets,
            Transform faceRig, Transform weaponRight, Transform weaponLeft)
        {
            _raceId = raceId;
            _build = build;
            _parts = parts;
            _sockets = sockets;
            _faceRig = faceRig;
            _weaponAnchorRight = weaponRight;
            _weaponAnchorLeft = weaponLeft;
        }
#endif
    }
}
