using UnityEngine;

namespace Stardust
{
    // trigger = punch, grip = tap
    public class DestroyerButtonAssist : MonoBehaviour
    {
        public Hand hand = Hand.Right;
        public float assistReach = 0.6f;
        public float punchSpeed = 3f;
        public float tapSpeed = 0.8f;   // counts as a gentle tap

        void Update()
        {
            bool punch = XRHandInput.TriggerDown(hand);
            bool tap = XRHandInput.GripDown(hand);
            if (!punch && !tap) return;

            Asteroid best = null;
            float bestGap = assistReach * transform.lossyScale.x;
            foreach (var a in FindObjectsByType<Asteroid>(FindObjectsSortMode.None))
            {
                if (a.IsOpen) continue;
                var col = a.GetComponent<SphereCollider>();
                float radius = col ? col.radius * a.transform.lossyScale.x : 0f;
                float gap = Vector3.Distance(a.transform.position, transform.position) - radius;
                if (gap < bestGap) { bestGap = gap; best = a; }
            }
            if (best == null) return;

            Vector3 dir = best.transform.position - transform.position;
            best.ReceiveHit(punch ? punchSpeed : tapSpeed, dir, hand);
        }
    }
}
