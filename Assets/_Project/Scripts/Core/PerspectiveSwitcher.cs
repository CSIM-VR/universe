using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Stardust
{
    /// <summary>
    /// Switches the single XR rig between the two Virtual Subjectivenesses:
    ///  - Destroyer (VS1): rig scaled up (asteroids feel fist-sized), blue hands, x-ray layer visible
    ///  - Builder   (VS2): normal scale, golden hands, no x-ray, among the islands
    ///
    /// One world, two VSs: both roles see the same world, only at a different size (the giant looks down at tiny
    /// islands, the Builder looks up at huge asteroids). The one switch is a clear TRANSITION (cardTransition, the
    /// default): fade to black, a title card ("VS2 · THE BUILDER"), you arrive as the Builder, fade back in. The game
    /// also opens on a VS1 title card. Untick cardTransition for the old grow / shrink in place (growTransition).
    /// hideOtherWorld (off) would hide the other role's world (islands while Destroyer, asteroids while Builder)
    /// until the reveal.
    /// </summary>
    public class PerspectiveSwitcher : MonoBehaviour
    {
        public Transform xrOrigin;            // the OVRCameraRig root
        public Camera xrCamera;

        [Header("Anchors (where the user appears)")]
        public Transform builderAnchor;
        public Transform destroyerAnchor;

        [Header("Scale")]
        public float destroyerScale = 20f;

        [Header("Hands and abilities (enable per role)")]
        public GameObject[] builderOnly;      // golden hands, FragmentAttractor, builder locomotion
        public GameObject[] destroyerOnly;    // blue hands with "DestroyerHand" colliders, push-off locomotion

        [Header("X-ray")]
        [Tooltip("Layer holding the glowing veins inside asteroids; only the Destroyer sees it.")]
        public string xrayLayerName = "XRay";

        [Header("Fade")]
        public CanvasGroup fadeOverlay;       // a black full-screen canvas in front of the camera
        public float fadeTime = 0.6f;

        [Header("Size change you can see")]
        public bool growTransition = true;
        [Tooltip("Seconds to grow from 1x to the Destroyer scale (and to shrink back).")]
        public float growTime = 3f;

        [Header("One transition VS1 -> VS2")]
        [Tooltip("The switch is a fade to black with a title card (instead of growing / shrinking in place).")]
        public bool cardTransition = true;
        [Tooltip("Each VS only sees its own world until the reveal. Off: one world, seen from two sizes.")]
        public bool hideOtherWorld = false;
        [Tooltip("Root object of the Destroyer's world (hidden while you are the Builder).")]
        public string destroyerWorldName = "Asteroids";
        [Tooltip("Root object of the Builder's world (hidden while you are the Destroyer).")]
        public string builderWorldName = "Islands";
        [Tooltip("Seconds the black title card stays up between the two VSs.")]
        public float cardTime = 2.5f;
        [Tooltip("Also open the game on a black VS1 title card.")]
        public bool introCard = true;

        [Tooltip("The role the game starts in (the flow starts as the Destroyer).")]
        public Role startRole = Role.Destroyer;

        public UnityEvent<Role> onSwitched;
        /// <summary>Raised at the very start of a switch, while the role you are leaving is still fully shown.</summary>
        public event System.Action<Role> BeforeSwitch;
        public Role Current { get; private set; } = Role.Builder;
        public bool IsSwitching { get; private set; }

        /// <summary>Move where the Destroyer appears (e.g. next to the islands). Takes effect on the next switch.</summary>
        public void SetDestroyerAnchor(Transform anchor) => destroyerAnchor = anchor;

        readonly HiddenWorld _destroyerWorld = new(), _builderWorld = new();
        TextMesh _card;

        void Awake() => Current = startRole;

        void Start()
        {
            Apply(startRole);
            if (cardTransition && introCard) StartCoroutine(Intro());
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
            // the glowing deer lives on the islands but is created at runtime at the scene root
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

        /// <summary>The reveal: both worlds at once, so the Builder can look up at the asteroids again.</summary>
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
            if (cardTransition || !growTransition || !xrOrigin)
            {
                yield return Fade(0f, 1f);
                Apply(next);                        // move + resize while the screen is black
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
                // become the other role first (hands, x-ray), then grow / shrink on the spot
                ApplyRole(next);
                bool destroyer = next == Role.Destroyer;
                yield return ScaleMove(destroyer ? destroyerScale : 1f, destroyer ? destroyerAnchor : builderAnchor);
            }
            IsSwitching = false;
            onSwitched?.Invoke(next);
        }

        void Place(Transform anchor) => xrOrigin.SetPositionAndRotation(anchor.position, anchor.rotation);

        /// <summary>Scales the rig around its own origin (your feet) while gliding it to the anchor, if you moved.</summary>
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

        /// <summary>Hands, abilities and x-ray for a role (no movement or scale).</summary>
        void ApplyRole(Role role)
        {
            Current = role;
            bool destroyer = role == Role.Destroyer;

            if (builderOnly != null) foreach (var g in builderOnly) if (g) g.SetActive(!destroyer);
            if (destroyerOnly != null) foreach (var g in destroyerOnly) if (g) g.SetActive(destroyer);

            int xray = LayerMask.NameToLayer(xrayLayerName);
            if (xray >= 0 && xrCamera)
            {
                if (destroyer) xrCamera.cullingMask |= 1 << xray;
                else xrCamera.cullingMask &= ~(1 << xray);
            }
        }

        // ------------------------------------------------------------------ title card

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

        /// <summary>Centred 3D text 1.5 m in front of the eyes, drawn over the black fade.</summary>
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
            // one line = 4 cm at 1.5 m, whatever the font size
            t.text = "Hg";
            t.characterSize = 1f;
            float h = mr.localBounds.size.y;
            if (h > 1e-5f) t.characterSize = 0.04f / h;
            return t;
        }

        // ------------------------------------------------------------------ hiding a world

        /// <summary>
        /// Hides a world by switching off its renderers and lights (never the objects themselves, so every script,
        /// collider and event keeps running). Re-checked every frame, so things that appear later are hidden too.
        /// </summary>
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
