using UnityEngine;

namespace Stardust
{
    // gold cube: touch to switch role
    public class CentralArtifact : MonoBehaviour
    {
        public GameFlowManager flow;
        public Renderer glowRenderer;
        public Color readyColor = new Color(1f, 0.85f, 0.4f);
        public Color lockedColor = new Color(0.3f, 0.3f, 0.4f);
        public float cooldown = 2f;
        public float spinSpeed = 40f;

        float _last = float.NegativeInfinity;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        void Update()
        {
            // only needed in VS1: gone once the Builder starts (the switch is one way)
            if (flow && flow.Step >= 2) { gameObject.SetActive(false); return; }
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
            if (glowRenderer == null || flow == null) return;
            glowRenderer.material.SetColor(EmissionColor, flow.GoalDone ? readyColor : lockedColor);
        }

        // grab the cube (grip while a hand is inside it) to switch
        readonly System.Collections.Generic.List<Collider> _inside = new();
        readonly bool[] _grip = new bool[2];

        static bool IsHand(Collider c) => c.CompareTag("PlayerHand") || c.CompareTag("DestroyerHand");

        void OnTriggerEnter(Collider other)
        {
            if (!IsHand(other)) return;
            if (XRHandInput.SimulationActive) { Request(Hand.Right); return; }   // desktop: Tab still works
            if (!_inside.Contains(other)) _inside.Add(other);
        }

        void OnTriggerExit(Collider other) => _inside.Remove(other);

        void LateUpdate()
        {
            for (int i = 0; i < 2; i++)
            {
                var hand = (Hand)i;
                bool g = XRHandInput.Grip(hand);
                bool down = g && !_grip[i];
                _grip[i] = g;
                if (down && Inside(hand)) Request(hand);
            }
        }

        bool Inside(Hand hand)
        {
            _inside.RemoveAll(c => !c || !c.enabled || !c.gameObject.activeInHierarchy);
            foreach (var c in _inside)
            {
                bool left = c.name.ToLowerInvariant().Contains("left");   // DestroyerHand_Left / BuilderHand_Left
                if (left == (hand == Hand.Left)) return true;
            }
            return false;
        }

        void Request(Hand hand)
        {
            if (Time.time - _last < cooldown) return;
            _last = Time.time;
            if (!flow) return;
            if (flow.GoalDone) XRHandInput.Haptic(hand, 0.6f, 0.12f);
            flow.RequestSwitch();
        }
    }
}
