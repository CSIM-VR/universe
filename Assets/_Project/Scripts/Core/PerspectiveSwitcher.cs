using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Stardust
{
    // switches between Destroyer (x20) and Builder (x1)
    public class PerspectiveSwitcher : MonoBehaviour
    {
        public Transform xrOrigin;            // the OVRCameraRig root
        public Camera xrCamera;

        [Header("Anchors")]
        public Transform builderAnchor;
        public Transform destroyerAnchor;

        [Header("Scale")]
        public float destroyerScale = 20f;

        [Header("Per role")]
        public GameObject[] builderOnly;
        public GameObject[] destroyerOnly;

        [Header("Fade")]
        public CanvasGroup fadeOverlay;
        public float fadeTime = 0.6f;

        [Header("Grow / shrink")]
        [Tooltip("Show the size change (off: instant switch).")]
        public bool growTransition = true;
        public float growTime = 3f;
        [Tooltip("Jump to the new spot first, then scale in place (less dizzy).")]
        public bool scaleInPlace = true;

        [Header("Worlds")]
        [Tooltip("Hide the other role's world until the reveal.")]
        public bool hideOtherWorld = false;
        [Tooltip("Destroyer world root.")]
        public string destroyerWorldName = "Asteroids";
        [Tooltip("Builder world root.")]
        public string builderWorldName = "Islands";

        [Tooltip("Starting role.")]
        public Role startRole = Role.Destroyer;
        [Tooltip("Start as the Builder (overrides startRole).")]
        public bool builderFirst = true;

        public UnityEvent<Role> onSwitched;
        public event System.Action<Role> BeforeSwitch;
        public Role Current { get; private set; } = Role.Builder;
        public bool IsSwitching { get; private set; }

        [Header("VS1 view")]
        [Tooltip("Move the giant behind the asteroids so the islands are in view.")]
        public bool islandsInView = true;
        public Vector3 giantStandPoint = new Vector3(0f, 0f, 20f);
        public float giantYaw = 180f;

        public void SetDestroyerAnchor(Transform anchor) => destroyerAnchor = anchor;

        readonly HiddenWorld _destroyerWorld = new(), _builderWorld = new();

        void Awake()
        {
            if (builderFirst) startRole = Role.Builder;
            Current = startRole;
            if (islandsInView && destroyerAnchor)
                destroyerAnchor.SetPositionAndRotation(giantStandPoint, Quaternion.Euler(0f, giantYaw, 0f));
        }

        void Start()
        {
            Apply(startRole);
            if (!hideOtherWorld) return;
            var d = GameObject.Find(destroyerWorldName);
            var b = GameObject.Find(builderWorldName);
            if (d) _destroyerWorld.Add(d.transform);
            if (b) _builderWorld.Add(b.transform);
            ShowWorldOf(startRole);
        }

        void LateUpdate()
        {
            if (!hideOtherWorld) return;
            // the deer is created at runtime
            if (!_builderWorld.HasDeer && Time.frameCount % 30 == 0)
            {
                var deer = FindAnyObjectByType<GlowDeer>();
                if (deer) _builderWorld.AddDeer(deer.transform);
            }
            _destroyerWorld.Enforce();
            _builderWorld.Enforce();
        }

        void ShowWorldOf(Role role)
        {
            _destroyerWorld.SetHidden(role != Role.Destroyer);
            _builderWorld.SetHidden(role != Role.Builder);
        }

        public void ShowBothWorlds()
        {
            if (!hideOtherWorld) return;
            StartCoroutine(ShowBoth());
        }

        System.Collections.IEnumerator ShowBoth()
        {
            while (IsSwitching) yield return null;
            yield return Fade(0f, 1f);
            _destroyerWorld.SetHidden(false);
            _builderWorld.SetHidden(false);
            yield return Fade(1f, 0f);
        }

        public void Switch()
        {
            if (IsSwitching) return;
            StartCoroutine(SwitchRoutine(Current == Role.Builder ? Role.Destroyer : Role.Builder));
        }

        System.Collections.IEnumerator SwitchRoutine(Role next)
        {
            IsSwitching = true;
            BeforeSwitch?.Invoke(Current);
            if (hideOtherWorld) ShowWorldOf(next);
            if (growTransition && xrOrigin)
            {
                ApplyRole(next);
                bool destroyer = next == Role.Destroyer;
                yield return ScaleMove(destroyer ? destroyerScale : 1f, destroyer ? destroyerAnchor : builderAnchor);
            }
            else
            {
                Apply(next);
                yield return null;   // one frame, so the switch sound still plays
            }
            IsSwitching = false;
            onSwitched?.Invoke(next);
        }

        void Place(Transform anchor) => xrOrigin.SetPositionAndRotation(anchor.position, anchor.rotation);

        System.Collections.IEnumerator ScaleMove(float target, Transform anchor)
        {
            float from = Mathf.Max(0.001f, xrOrigin.localScale.x);
            if (scaleInPlace && anchor) xrOrigin.SetPositionAndRotation(anchor.position, anchor.rotation);
            Vector3 p0 = xrOrigin.position, p1 = anchor ? anchor.position : p0;
            Quaternion r0 = xrOrigin.rotation, r1 = anchor ? anchor.rotation : r0;
            float a = Mathf.Log(from), b = Mathf.Log(Mathf.Max(0.001f, target));
            for (float t = 0f; t < growTime; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / growTime);
                xrOrigin.localScale = Vector3.one * Mathf.Exp(Mathf.Lerp(a, b, k));
                xrOrigin.SetPositionAndRotation(Vector3.Lerp(p0, p1, k), Quaternion.Slerp(r0, r1, k));
                yield return null;
            }
            xrOrigin.localScale = Vector3.one * target;
            xrOrigin.SetPositionAndRotation(p1, r1);
        }

        void Apply(Role role)
        {
            bool destroyer = role == Role.Destroyer;
            Transform anchor = destroyer ? destroyerAnchor : builderAnchor;
            if (anchor) Place(anchor);
            xrOrigin.localScale = Vector3.one * (destroyer ? destroyerScale : 1f);
            ApplyRole(role);
        }

        void ApplyRole(Role role)
        {
            Current = role;
            bool destroyer = role == Role.Destroyer;

            if (builderOnly != null) foreach (var g in builderOnly) if (g) g.SetActive(!destroyer);
            if (destroyerOnly != null) foreach (var g in destroyerOnly) if (g) g.SetActive(destroyer);
        }

        // hiding a world

        // turns off renderers and lights only
        class HiddenWorld
        {
            readonly List<Transform> _roots = new();
            readonly HashSet<Renderer> _renderers = new();
            readonly HashSet<Light> _lights = new();
            static readonly List<Renderer> TmpR = new();
            static readonly List<Light> TmpL = new();
            bool _hidden;
            public bool HasDeer { get; private set; }

            public void Add(Transform root) { if (root) _roots.Add(root); }
            public void AddDeer(Transform deer) { Add(deer); HasDeer = true; }

            public void SetHidden(bool hidden)
            {
                if (hidden == _hidden) return;
                _hidden = hidden;
                if (hidden) { Enforce(); return; }
                foreach (var r in _renderers) if (r) r.enabled = true;
                foreach (var l in _lights) if (l) l.enabled = true;
                _renderers.Clear();
                _lights.Clear();
            }

            public void Enforce()
            {
                if (!_hidden) return;
                foreach (var root in _roots)
                {
                    if (!root) continue;
                    root.GetComponentsInChildren(true, TmpR);
                    foreach (var r in TmpR) if (r.enabled) { r.enabled = false; _renderers.Add(r); }
                    root.GetComponentsInChildren(true, TmpL);
                    foreach (var l in TmpL) if (l.enabled) { l.enabled = false; _lights.Add(l); }
                }
            }
        }

        System.Collections.IEnumerator Fade(float from, float to)
        {
            if (fadeOverlay == null) yield break;
            for (float t = 0f; t < fadeTime; t += Time.deltaTime)
            {
                fadeOverlay.alpha = Mathf.Lerp(from, to, t / fadeTime);
                yield return null;
            }
            fadeOverlay.alpha = to;
        }
    }
}
