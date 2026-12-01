using UnityEngine;

namespace Stardust
{
    // hand speed in real m/s (ignores rig scale)
    public class HandVelocityTracker : MonoBehaviour
    {
        [Tooltip("Higher = smoother but slower to react.")]
        [Range(0f, 0.95f)] public float smoothing = 0.6f;

        public Vector3 Velocity { get; private set; }

        public float Speed => Velocity.magnitude / Mathf.Max(transform.lossyScale.x, 0.0001f);

        Vector3 _lastPosition;

        void OnEnable()
        {
            _lastPosition = transform.position;
            Velocity = Vector3.zero;
        }

        void Update()
        {
            if (Time.deltaTime <= 0f) return;
            Vector3 raw = (transform.position - _lastPosition) / Time.deltaTime;
            Velocity = Vector3.Lerp(raw, Velocity, smoothing);
            _lastPosition = transform.position;
        }
    }
}
