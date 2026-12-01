using UnityEngine;
using UnityEngine.Events;

namespace Stardust
{
    // rock: drop in, ice: pour, crystal: hold still
    public class IslandSlot : MonoBehaviour
    {
        public enum Mode { Place, Pour, HoldStill }

        public MaterialType accepts = MaterialType.Rock;
        public Mode mode = Mode.Place;

        [Header("Place (rock)")]
        public float magnetRadius = 0.35f;   // metres (scaled with the island)
        public float magnetStrength = 1.5f;  // metres per second (scaled)

        [Header("Pour (ice)")]
        public float pourAngle = 45f;
        public float pourTime = 3f;
        public ParticleSystem pourEffect;

        [Header("Let go inside the slot")]
        public float settleTime = 4.5f;

        [Header("Hold still (crystal)")]
        public float holdTime = 2f;
        public float stillSpeed = 0.1f;   // metres per second

        [Header("Feedback")]
        public GameObject glowWhileEmpty;
        public UnityEvent<float> onProgress;   // 0..1
        public UnityEvent onFilled;

        public bool IsFilled { get; private set; }
        float _progress;
        Vector3 _lastPos;
        MaterialFragment _tracked, _settling;
        Vector3 _settleScale;

        public float Progress => _progress;

        void OnTriggerStay(Collider other)
        {
            if (IsFilled || mode != Mode.Place) return;
            var frag = other.GetComponentInParent<MaterialFragment>();
            if (frag != null && frag.type == accepts && !frag.IsHeld && frag.WasGrabbed) Fill(frag);
        }

        void PullReleased()
        {
            float scale = transform.lossyScale.x;
            int n = Physics.OverlapSphereNonAlloc(transform.position, magnetRadius * scale, _hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var frag = _hits[i].GetComponentInParent<MaterialFragment>();
                if (frag != null && frag.type == accepts && !frag.IsHeld && frag.WasGrabbed)
                    frag.Attract(transform.position, magnetStrength * scale, 0f);
            }
        }

        // pour / hold still: check held fragments every step
        readonly Collider[] _hits = new Collider[64];
        int _dbgSteps, _dbgSeenHeld, _dbgHits;
        float _dbgMaxTilt;
        BoxCollider _box;

        void FixedUpdate()
        {
            if (IsFilled) return;
            PullReleased();
            if (mode == Mode.Place) return;
            if (_box == null) _box = GetComponent<BoxCollider>();
            if (_box == null) return;

            MaterialFragment held = null, settling = null;
            Vector3 half = Vector3.Scale(_box.size * 0.5f, transform.lossyScale);
            int n = Physics.OverlapBoxNonAlloc(transform.TransformPoint(_box.center), half, _hits, transform.rotation,
                ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n && held == null; i++)
            {
                var f = _hits[i].GetComponentInParent<MaterialFragment>();
                if (f == null || f.type != accepts) continue;
                if (f.IsHeld) held = f;
                else if (f.WasGrabbed && settling == null) settling = f;
            }

            if (held == null && settling != null)
            {
                settling.Attract(transform.TransformPoint(_box.center), magnetStrength * transform.lossyScale.x, 0.02f * transform.lossyScale.x);
                if (settling != _settling) { _settling = settling; _settleScale = settling.transform.localScale; }
                SetPourEffect(mode == Mode.Pour, settling.transform.position);
                Advance(Time.fixedDeltaTime / settleTime, settling);
                if (!IsFilled) settling.transform.localScale = _settleScale * Mathf.Lerp(1f, 0.35f, _progress);
                return;
            }
            if (_settling != null && _settling != settling)
            {
                _settling.transform.localScale = _settleScale;
                _settling = null;
            }

            float dt = Time.fixedDeltaTime;
            _dbgSteps++;
            if (held != null)
            {
                _dbgSeenHeld++;
                _dbgMaxTilt = Mathf.Max(_dbgMaxTilt, Vector3.Angle(held.transform.up, Vector3.up));
            }
            _dbgHits = n;
            if (mode == Mode.Pour)
            {
                bool pouring = held != null && Vector3.Angle(held.transform.up, Vector3.up) > pourAngle;
                SetPourEffect(pouring, pouring ? held.transform.position : Vector3.zero);
                if (pouring) Advance(dt / pourTime, held);
                return;
            }

            if (held == null || held != _tracked)
            {
                _tracked = held;
                if (held != null) _lastPos = held.transform.position;
                if (_progress > 0f) { _progress = 0f; onProgress?.Invoke(0f); }
                return;
            }
            float moved = (held.transform.position - _lastPos).magnitude / dt;
            _lastPos = held.transform.position;
            if (moved < stillSpeed * transform.lossyScale.x) Advance(dt / holdTime, held);
            else if (_progress > 0f) { _progress = 0f; onProgress?.Invoke(0f); }
        }

        public string DescribeState(MaterialFragment frag)
        {
            if (_box == null) _box = GetComponent<BoxCollider>();
            Vector3 local = frag ? transform.InverseTransformPoint(frag.transform.position) - (_box ? _box.center : Vector3.zero) : Vector3.zero;
            bool inside = _box && Mathf.Abs(local.x) <= _box.size.x / 2 && Mathf.Abs(local.y) <= _box.size.y / 2 && Mathf.Abs(local.z) <= _box.size.z / 2;
            return $"active={gameObject.activeInHierarchy} progress={_progress:F2} fragAlive={(bool)frag} " +
                   (frag ? $"held={frag.IsHeld} insideBox={inside} tilt={Vector3.Angle(frag.transform.up, Vector3.up):F0} " : "") +
                   $"physicsSteps={_dbgSteps} sawHeld={_dbgSeenHeld} maxTilt={_dbgMaxTilt:F0} overlaps={_dbgHits}";
        }

        void Advance(float amount, MaterialFragment frag)
        {
            _progress = Mathf.Clamp01(_progress + amount);
            onProgress?.Invoke(_progress);
            if (_progress >= 1f) Fill(frag);
        }

        void Fill(MaterialFragment frag)
        {
            IsFilled = true;
            SetPourEffect(false, Vector3.zero);
            if (glowWhileEmpty) glowWhileEmpty.SetActive(false);
            frag.Consume();
            onFilled?.Invoke();
        }

        public void ResetSlot()
        {
            IsFilled = false;
            _progress = 0f;
            _tracked = null;
            if (_settling) _settling.transform.localScale = _settleScale;
            _settling = null;
            SetPourEffect(false, Vector3.zero);
            if (glowWhileEmpty) glowWhileEmpty.SetActive(true);
            onProgress?.Invoke(0f);
        }

        void SetPourEffect(bool on, Vector3 pos)
        {
            if (pourEffect == null) return;
            if (on) { pourEffect.transform.position = pos; if (!pourEffect.isPlaying) pourEffect.Play(); }
            else if (pourEffect.isPlaying) pourEffect.Stop();
        }
    }
}
