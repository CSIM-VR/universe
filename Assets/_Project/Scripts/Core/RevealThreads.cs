using System.Collections;
using UnityEngine;

namespace Stardust
{
    // step 3: light threads from island i to asteroid i
    public class RevealThreads : MonoBehaviour
    {
        public Transform[] islands;
        public Transform[] asteroids;
        [Tooltip("Stardust/LightThread material.")]
        public Material threadMaterial;
        public float width = 0.02f;
        public float growTime = 4f;
        [Tooltip("Curve height (fraction of the distance).")]
        public float arc = 0.18f;
        public int segments = 40;
        public Gradient colour;
        public GameObject[] enableOnReveal;   // e.g. the glowing deer

        [Header("Stillness")]
        [Tooltip("At the reveal everything stops: loose fragments freeze where they are and the asteroids stay put, " +
                 "so only the threads of light move.")]
        public bool freezeFragments = true;

        [Header("Move asteroids at the reveal")]
        [Tooltip("Move the asteroids above their islands at the reveal.")]
        public bool gatherAsteroids;
        [Tooltip("Distance from the player (metres, at Builder scale).")]
        public float gatherDistance = 22f;
        [Tooltip("Height above the horizon, in degrees.")]
        public float gatherElevation = 26f;
        public float gatherTime = 5f;

        static readonly Color Gold = new(1f, 0.82f, 0.45f), Violet = new(0.72f, 0.55f, 1f);

        void Reset() => colour = DefaultGradient();

        public void Play() => StartCoroutine(Grow());

        static Gradient DefaultGradient()
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Gold, 0f), new GradientColorKey(Color.Lerp(Gold, Violet, 0.5f), 0.5f), new GradientColorKey(Violet, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }

        IEnumerator Grow()
        {
            foreach (var g in enableOnReveal) if (g) g.SetActive(true);
            if (colour == null || colour.colorKeys.Length < 2) colour = DefaultGradient();

            int n = Mathf.Min(islands.Length, asteroids.Length);
            if (freezeFragments) FreezeFragments();
            if (gatherAsteroids) StartCoroutine(Gather(n));
            var lines = new LineRenderer[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject($"Thread_{i}");
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = threadMaterial;
                lr.positionCount = 0;
                lr.useWorldSpace = true;
                lr.textureMode = LineTextureMode.Stretch;
                lr.numCapVertices = 4;
                lr.alignment = LineAlignment.View;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.colorGradient = colour;
                // wider far away so it stays visible
                lr.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.4f, 4f), new Keyframe(1f, 22f));
                lr.widthMultiplier = width;
                lines[i] = lr;
            }

            var pts = new Vector3[segments + 1];
            for (float t = 0f; ; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / growTime));
                for (int i = 0; i < n; i++)
                {
                    if (!islands[i] || !asteroids[i]) continue;
                    Vector3 a = islands[i].position, b = asteroids[i].position;
                    // arc from island to asteroid
                    Vector3 c = (a + b) * 0.5f + Vector3.up * (Vector3.Distance(a, b) * arc);
                    int count = Mathf.Max(2, Mathf.CeilToInt(segments * k) + 1);
                    for (int s = 0; s < count; s++)
                    {
                        float u = k * s / (count - 1);
                        pts[s] = (1 - u) * (1 - u) * a + 2 * (1 - u) * u * c + u * u * b;
                    }
                    lines[i].positionCount = count;
                    lines[i].SetPositions(pts);
                }
                if (t > growTime && (!gatherAsteroids || t > gatherTime + 0.2f)) break;
                yield return null;
            }
        }

        static void FreezeFragments()
        {
            foreach (var f in FindObjectsByType<MaterialFragment>(FindObjectsSortMode.None))
            {
                if (!f.TryGetComponent<Rigidbody>(out var rb)) continue;
                if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                rb.isKinematic = true;
            }
        }

        IEnumerator Gather(int n)
        {
            var cam = Camera.main;
            if (!cam) yield break;
            Vector3 eye = cam.transform.position;
            float scale = Mathf.Max(0.01f, cam.transform.lossyScale.x);
            var from = new Vector3[n];
            var to = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                if (!islands[i] || !asteroids[i]) continue;
                asteroids[i].gameObject.SetActive(true);
                var flat = islands[i].position - eye;
                flat.y = 0f;
                if (flat.sqrMagnitude < 1e-6f) flat = cam.transform.forward;
                flat.y = 0f;
                flat.Normalize();
                float el = gatherElevation * Mathf.Deg2Rad;
                from[i] = asteroids[i].position;
                to[i] = eye + (flat * Mathf.Cos(el) + Vector3.up * Mathf.Sin(el)) * gatherDistance * scale;
            }
            for (float t = 0f; ; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / gatherTime));
                for (int i = 0; i < n; i++)
                {
                    if (!islands[i] || !asteroids[i]) continue;
                    asteroids[i].position = Vector3.Lerp(from[i], to[i], k);
                }
                if (t > gatherTime) break;
                yield return null;
            }
            for (int i = 0; i < n; i++)
                if (islands[i] && asteroids[i]) asteroids[i].position = to[i];
        }
    }
}
