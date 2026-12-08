using RealmWardens.Core.Randomness;
using UnityEngine;

namespace RealmWardens.Character
{
    /// <summary>
    /// Blinks by squashing the FaceRig bone (eyes are bound to it) on Y for a moment every few seconds
    /// (CharacterArt-Chibi 10.4). No allocations per frame.
    /// </summary>
    public sealed class FaceRigController : MonoBehaviour
    {
        [SerializeField] private Transform _faceRig;
        [SerializeField] private Vector2 _blinkInterval = new Vector2(3f, 5f);
        [SerializeField] private float _blinkDuration = 0.08f;
        [SerializeField, Range(0.01f, 1f)] private float _closedScale = 0.1f;

        // Each face gets its own blink rhythm. A counter avoids GetInstanceID (obsolete in Unity 6.x).
        private static int s_faceCount;

        private SeededRandom _random;
        private float _nextBlink;
        private float _blinkEnd;
        private bool _closed;

        public Transform FaceRig
        {
            get => _faceRig;
            set => _faceRig = value;
        }

        private void OnEnable()
        {
            _random ??= new SeededRandom(StableHash.Combine(StableHash.Fnv1a(name), ++s_faceCount));
            ScheduleNext(Time.time);
        }

        private void OnDisable() => SetClosed(false);

        private void LateUpdate()
        {
            if (_faceRig == null) return;
            float now = Time.time;
            if (_closed)
            {
                if (now >= _blinkEnd)
                {
                    SetClosed(false);
                    ScheduleNext(now);
                }
            }
            else if (now >= _nextBlink)
            {
                SetClosed(true);
                _blinkEnd = now + _blinkDuration;
            }
        }

        /// <summary>Closes the eyes for one blink right now (e.g. on hit).</summary>
        public void Blink()
        {
            SetClosed(true);
            _blinkEnd = Time.time + _blinkDuration;
        }

        private void ScheduleNext(float now) =>
            _nextBlink = now + _random.Range(_blinkInterval.x, Mathf.Max(_blinkInterval.x, _blinkInterval.y));

        private void SetClosed(bool closed)
        {
            _closed = closed;
            if (_faceRig != null) _faceRig.localScale = new Vector3(1f, closed ? _closedScale : 1f, 1f);
        }
    }
}
