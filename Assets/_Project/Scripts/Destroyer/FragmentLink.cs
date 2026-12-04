using UnityEngine;

namespace Stardust
{
    // trail while a piece flies; for the Builder, a thread to its asteroid until grabbed
    public class FragmentLink : MonoBehaviour
    {
        public Transform source;
        public float trailTime = 2f;
        public float trailWidth = 0.35f;
        [Range(0f, 1f)] public float threadAlpha = 0.35f;
        public float threadWidth = 0.2f;   // at the asteroid end

        static Material _material;
        static PerspectiveSwitcher _switcher;
        static GameFlowManager _flow;

        MaterialFragment _f;
        TrailRenderer _trail;
        LineRenderer _line;

        public static void Attach(MaterialFragment f, Transform source)
        {
            if (f) f.gameObject.AddComponent<FragmentLink>().source = source;
        }

        static Color Colour(MaterialType t) => t switch
        {
            MaterialType.Rock => new Color(1f, 0.79f, 0.29f),
            MaterialType.Ice => new Color(0.44f, 0.85f, 1f),
            _ => new Color(0.75f, 0.55f, 1f)
        };

        void Start()
        {
            _f = GetComponent<MaterialFragment>();
            if (!_material)
            {
                var rt = FindAnyObjectByType<RevealThreads>(FindObjectsInactive.Include);
                if (rt) _material = rt.threadMaterial;
            }
            if (!_f || !_material) { enabled = false; return; }
            if (!_switcher) _switcher = FindAnyObjectByType<PerspectiveSwitcher>();
            if (!_flow) _flow = FindAnyObjectByType<GameFlowManager>();
            Color c = Colour(_f.type);

            _trail = Child<TrailRenderer>("Trail");
            _trail.time = trailTime;
            _trail.minVertexDistance = 0.15f;
            _trail.widthMultiplier = trailWidth;
            _trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            _trail.colorGradient = Fade(c, 1f, 0f);
            _trail.numCapVertices = 2;

            _line = Child<LineRenderer>("Thread");
            _line.positionCount = 2;
            _line.textureMode = LineTextureMode.Stretch;
            _line.widthMultiplier = threadWidth;
            _line.widthCurve = AnimationCurve.Linear(0f, 0.03f, 1f, 1f);   // wider far away
            _line.colorGradient = Fade(c, threadAlpha, threadAlpha * 0.5f);
            _line.enabled = false;
        }

        // one renderer per GameObject, so each gets a child
        T Child<T>(string name) where T : Renderer
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<T>();
            r.sharedMaterial = _material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        static Gradient Fade(Color c, float a0, float a1)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(a0, 0f), new GradientAlphaKey(a1, 1f) });
            return g;
        }

        void LateUpdate()
        {
            _trail.emitting = !_f.IsHeld && _f.CurrentSpeed > 0.6f;

            bool show = source && !_f.WasGrabbed
                        && _switcher && _switcher.Current == Role.Builder && !_switcher.IsSwitching
                        && !(_flow && _flow.Revealed);
            _line.enabled = show;
            if (!show) return;
            _line.SetPosition(0, transform.position);
            _line.SetPosition(1, source.position);
        }
    }
}
