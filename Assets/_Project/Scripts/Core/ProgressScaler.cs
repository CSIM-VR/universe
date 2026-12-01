using UnityEngine;

namespace Stardust
{
    // scale 0..1 from a progress value
    public class ProgressScaler : MonoBehaviour
    {
        public bool hideAtZero = true;
        Vector3 _full;
        bool _init;

        void Awake() => Init();

        void Init()
        {
            if (_init) return;
            _init = true;
            _full = transform.localScale;
            SetProgress(0f);
        }

        public void SetProgress(float p)
        {
            Init();
            p = Mathf.Clamp01(p);
            transform.localScale = _full * p;
            if (hideAtZero) gameObject.SetActive(p > 0.001f);
        }
    }
}
