using UnityEngine;

namespace Stardust
{
    [RequireComponent(typeof(Rigidbody))]
    public class MaterialFragment : MonoBehaviour
    {
        public MaterialType type;

        [Header("Drift")]
        public float driftDelay = 2f;
        public float driftSpeed = 4f;
        [Tooltip("Random spread around the drift target.")]
        public float driftSpread = 0.3f;

        [Header("Damage")]
        [Tooltip("Above this speed the fragment damages an island it hits.")]
        public float damageSpeed = 6f;

        Rigidbody _rb;
        Transform _driftTarget;
        Vector3 _driftOffset;
        float _launchTime;
        float _attractUntil;
        RigidbodyInterpolation _interpolation;
        Transform _holder;

        public bool IsHeld { get; private set; }
        public bool WasGrabbed { get; private set; }
        public float CurrentSpeed => _rb.linearVelocity.magnitude;

        public void OnGrabbed() { IsHeld = true; WasGrabbed = true; }
        public void OnReleased() { IsHeld = false; _launchTime = Time.time; }

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            // never sleep, or OnTriggerStay stops
            _rb.sleepThreshold = 0f;
        }

        public Transform DriftTarget => _driftTarget;
        public Vector3 DriftPoint => _driftTarget ? _driftTarget.position + _driftOffset : transform.position;

        public void Launch(Vector3 velocity, Transform driftTarget) =>
            Launch(velocity, driftTarget, Random.insideUnitSphere * driftSpread);

        public void Launch(Vector3 velocity, Transform driftTarget, Vector3 offset)
        {
            _rb.linearVelocity = velocity;
            _rb.angularVelocity = Random.insideUnitSphere * 2f;
            _driftTarget = driftTarget;
            _driftOffset = offset;
            _launchTime = Time.time;
        }

        public void Grab(Transform hand)
        {
            OnGrabbed();
            // no interpolation while held, or it lags behind the hand
            _interpolation = _rb.interpolation;
            _rb.interpolation = RigidbodyInterpolation.None;
            _rb.isKinematic = true;
            _holder = hand;
            transform.SetParent(hand, true);
            SnapToHolder();
        }

        public void Release(Vector3 handVelocity)
        {
            if (!IsHeld) return;
            transform.SetParent(null, true);
            _holder = null;
            _rb.isKinematic = false;
            _rb.interpolation = _interpolation;
            _rb.linearVelocity = handVelocity;
            _rb.angularVelocity = Vector3.zero;
            OnReleased();
        }

        void SnapToHolder()
        {
            if (_holder == null) return;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            _rb.position = _holder.position;
            _rb.rotation = _holder.rotation;
        }

        void LateUpdate()
        {
            if (IsHeld) SnapToHolder();
        }

        public void Attract(Vector3 point, float strength, float stopDistance)
        {
            if (IsHeld || _rb.isKinematic) return;
            _attractUntil = Time.time + 0.1f;
            Vector3 to = point - transform.position;
            if (to.magnitude < stopDistance) { _rb.linearVelocity *= 0.8f; return; }
            _rb.linearVelocity = Vector3.Lerp(_rb.linearVelocity, to.normalized * strength, 0.15f);
        }

        void FixedUpdate()
        {
            if (IsHeld) { SnapToHolder(); _rb.WakeUp(); return; }
            if (_rb.isKinematic || _driftTarget == null) return;
            if (Time.time < _attractUntil) return;               // the Builder is pulling it
            if (Time.time - _launchTime < driftDelay) return;

            Vector3 toTarget = _driftTarget.position + _driftOffset - transform.position;
            Vector3 desired = toTarget.normalized * Mathf.Min(driftSpeed, toTarget.magnitude);
            _rb.linearVelocity = Vector3.Lerp(_rb.linearVelocity, desired, 0.03f);
            _rb.angularVelocity *= 0.98f;
        }

        void OnCollisionEnter(Collision c)
        {
            if (c.relativeVelocity.magnitude < damageSpeed) return;
            var island = c.collider.GetComponentInParent<Island>();
            if (island != null) island.TakeDamage(c.GetContact(0).point);
        }

        public void Consume() => Destroy(gameObject);
    }
}
