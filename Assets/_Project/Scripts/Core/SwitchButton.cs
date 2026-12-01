using UnityEngine;

namespace Stardust
{
    // A/B/X/Y = touch the cube
    public class SwitchButton : MonoBehaviour
    {
        public GameFlowManager flow;

        void Update()
        {
            if (flow == null) return;
            bool right = XRHandInput.FaceButtonDown(Hand.Right), left = XRHandInput.FaceButtonDown(Hand.Left);
            if (!right && !left) return;
            Debug.Log($"[SwitchButton] {(right ? "right" : "left")} face button pressed");
            flow.RequestSwitch();
        }
    }
}
