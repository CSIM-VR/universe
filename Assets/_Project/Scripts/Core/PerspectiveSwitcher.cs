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
        public bool growTransition = true;
        [Tooltip("Seconds to grow / shrink.")]
        public float growTime = 3f;

        [Header("Transition")]
        [Tooltip("Switch instantly: no fade, no title cards. Overrides the options below.")]
        public bool instantSwitch = true;
        [Tooltip("Fade with a title card (off: grow / shrink).")]
        public bool cardTransition = true;
        [Tooltip("Hide the other role's world until the reveal.")]
        public bool hideOtherWorld = false;
        [Tooltip("Destroyer world root.")]
        public string destroyerWorldName = "Asteroids";
        [Tooltip("Builder world root.")]
        public string builderWorldName = "Islands";
        [Tooltip("Seconds the black title card stays up between the two VSs.")]
        public float cardTime = 2.5f;
        [Tooltip("Also open the game on a black VS1 title card.")]
        public bool introCard = true;

        [Tooltip("Starting role.")]
        public Role startRole = Role.Destroyer;

        public UnityEvent<Role> onSwitched;
        public event System.Action<Role> BeforeSwitch;
        public Role Current { get; private set; } = Role.Builder;
        public bool IsSwitching { get; private set; }

        public void SetDestroyerAnchor(Transform anchor) => destroyerAnchor = anchor;

        readonly HiddenWorld _destroyerWorld = new(), _builderWorld = new();
        TextMesh _card;

        void Awake() => Current = startRole;

        void Start()
        {
            Apply(startRole);
            if (!instantSwitch && cardTransition && introCard) StartCoroutine(Intro());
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

        System.Collections.IEnumerator Intro()
        {
            IsSwitching = true;
            if (fadeOverlay) fadeOverlay.alpha = 1f;
            ShowCard(Current);
            yield return new WaitForSeconds(cardTime);
            yield return Fade(1f, 0f);
            HideCard();
            IsSwitching = false;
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
            if (instantSwitch)
            {
                Apply(next);
                if (hideOtherWorld) ShowWorldOf(next);
                yield return null;   // one frame, so the switch sound still plays
            }
            else if (cardTransition || !growTransition || !xrOrigin)
            {
                yield return Fade(0f, 1f);
                Apply(next);                        // while black
                if (hideOtherWorld) ShowWorldOf(next);
                if (cardTransition)
                {
                    ShowCard(next);
                    yield return new WaitForSeconds(cardTime);
                }
                yield return Fade(1f, 0f);
                HideCard();
            }
            else
            {
                ApplyRole(next);
                bool destroyer = next == Role.Destroyer;
                yield return ScaleMove(destroyer ? destroyerScale : 1f, destroyer ? destroyerAnchor : builderAnchor);
            }
            IsSwitching = false;
            onSwitched?.Invoke(next);
        }

        void Place(Transform anchor) => xrOrigin.SetPositionAndRotation(anchor.position, anchor.rotation);

        System.Collections.IEnumerator ScaleMove(float target, Transform anchor)
        {
            float from = Mathf.Max(0.001f, xrOrigin.localScale.x);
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

        // title card

        void ShowCard(Role role)
        {
            if (!xrCamera) return;
            if (!_card) _card = MakeCard();
            const string grey = "#8A8F99";
            _card.text = role == Role.Destroyer
                ? $"<color={grey}>VS1</color>\n<size={_card.fontSize * 2}><b><color=#5AA0FF>THE DESTROYER</color></b></size>\n\n" +
                  "You are a giant among the asteroids.\nFar below your feet, three tiny islands wait for their materials."
                : $"<color={grey}>TRANSITION  \u00B7  VS2</color>\n<size={_card.fontSize * 2}><b><color=#FFC94A>THE BUILDER</color></b></size>\n\n" +
                  "The giant is gone. You are small now, on the islands.\nLook up: the asteroids you broke tower above you.\nThe materials you freed are drifting down to you.";
            if (_card.font) _card.GetComponent<MeshRenderer>().material.mainTexture = _card.font.material.mainTexture;
            _card.gameObject.SetActive(true);
        }

        void HideCard() { if (_card) _card.gameObject.SetActive(false); }

        TextMesh MakeCard()
        {
            var go = new GameObject("TransitionCard");
            go.transform.SetParent(xrCamera.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 1.5f);
            var t = go.AddComponent<TextMesh>();
            var hints = FindAnyObjectByType<FlowHints>();
            t.font = hints && hints.mesh && hints.mesh.font ? hints.mesh.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 48;
            t.richText = true;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.color = new Color(0.92f, 0.92f, 0.95f);
            var mr = go.GetComponent<MeshRenderer>();
            var mat = new Material(t.font.material);
            mat.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
            mat.renderQueue = 4500;   // after the fade overlay
            mr.material = mat;
            // line height 4 cm
            t.text = "Hg";
            t.characterSize = 1f;
            float h = mr.localBounds.size.y;
            if (h > 1e-5f) t.characterSize = 0.04f / h;
            return t;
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
