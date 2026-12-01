using UnityEngine;
using UnityEngine.Events;

namespace Stardust
{
    // 3 layers: rock -> ice -> crystal, one per hit
    public class Asteroid : MonoBehaviour
    {
        [Header("Visuals per layer")]
        public GameObject shellVisual;
        public GameObject insideVisual;
        public GameObject coreVisual;
        public GameObject brokenVisual;

        [Header("Fragments")]
        public MaterialFragment rockPrefab;
        public MaterialFragment icePrefab;
        public MaterialFragment crystalPrefab;
        public int fragmentsPerLayer = 3;
        public Transform islandsDriftTarget;
        [Tooltip("Float the freed materials above this asteroid's island.")]
        public bool floatAboveIsland = true;
        [Tooltip("Spawn radius.")]
        public float spawnSpread = 0.6f;

        [Header("Punch")]
        public float minBreakSpeed = 1.5f;
        public float fragmentSpeedPerHandSpeed = 1.2f;
        public float hitCooldown = 0.4f;

        [Header("Careful mode")]
        public bool carefulMode;
        [Tooltip("Gentle taps needed; a hard punch ruins the islands.")]
        public bool requireGentle;
        public float minTapSpeed = 0.3f;
        public float maxSafeSpeed = 2.0f;
        public int tapsNeeded = 3;
        [Tooltip("Targets of a violent break.")]
        public Transform[] violentTargets;
        public float violentFragmentSpeed = 12f;

        public UnityEvent onOpened;          // all layers released
        public UnityEvent<int> onLayerOpened = new();   // layer 0 / 1 / 2
        public UnityEvent onViolentBreak;    // careful mode failed
        public UnityEvent<int> onTap;

        public int LayerIndex => _layer;
        public int Taps => _taps;
        public bool OpenedGently { get; private set; }

        int _layer;        // 0 shell, 1 inside, 2 core, 3 broken
        int _taps;
        float _lastHit;

        Island _island;

        void Start()
        {
            ShowLayer(0);
            if (floatAboveIsland) _island = MatchingIsland();
        }

        // asteroid i -> island i
        Island MatchingIsland()
        {
            var threads = FindAnyObjectByType<RevealThreads>();
            if (threads && threads.asteroids != null && threads.islands != null)
                for (int i = 0; i < threads.asteroids.Length && i < threads.islands.Length; i++)
                {
                    var a = threads.asteroids[i];
                    if (a && threads.islands[i] && (a == transform || transform.IsChildOf(a) || a.IsChildOf(transform)))
                    {
                        var isl = threads.islands[i].GetComponentInParent<Island>();
                        if (!isl) isl = threads.islands[i].GetComponentInChildren<Island>();
                        if (isl) return isl;
                    }
                }
            var asteroids = FindObjectsByType<Asteroid>(FindObjectsSortMode.None);
            var islands = FindObjectsByType<Island>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            System.Array.Sort(asteroids, (x, y) => string.CompareOrdinal(x.name, y.name));
            System.Array.Sort(islands, (x, y) => string.CompareOrdinal(x.name, y.name));
            int k = System.Array.IndexOf(asteroids, this);
            return k >= 0 && k < islands.Length ? islands[k] : null;
        }

        public bool IsOpen => _layer >= 3;

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("DestroyerHand")) return;
            var hand = other.GetComponentInParent<HandVelocityTracker>();
            if (hand == null) return;
            bool left = hand.name.ToLowerInvariant().Contains("left");
            ReceiveHit(hand.Speed, hand.Velocity, left ? Hand.Left : Hand.Right);
        }

        public bool ReceiveHit(float speed, Vector3 direction, Hand hand)
        {
            if (Time.time - _lastHit < hitCooldown || _layer >= 3) return false;
            _lastHit = Time.time;

            if (carefulMode) HandleCareful(speed, direction);
            else if (speed >= minBreakSpeed) OpenNextLayer(speed, direction);
            else return false;

            XRHandInput.Haptic(hand, speed > maxSafeSpeed && (!carefulMode || requireGentle) ? 1f : 0.5f, 0.12f);
            return true;
        }

        void HandleCareful(float speed, Vector3 dir)
        {
            if (!requireGentle)
            {
                if (speed < minTapSpeed) return;
                _taps++;
                onTap?.Invoke(_taps);
                StartCoroutine(Wobble());
                Release(MaterialType.Crystal, 0.3f, dir);
                _layer = 3;
                ShowLayer(3);
                OpenedGently = true;
                onOpened?.Invoke();
                return;
            }
            if (speed > maxSafeSpeed)
            {
                // too hard
                for (int l = _layer; l < 3; l++) Release(LayerMaterial(l), violentFragmentSpeed, dir, true);
                _layer = 3;
                ShowLayer(3);
                onViolentBreak?.Invoke();
                onOpened?.Invoke();
                return;
            }
            if (speed < minTapSpeed) return;

            _taps++;
            onTap?.Invoke(_taps);
            StartCoroutine(Wobble());
            if (_taps >= tapsNeeded)
            {
                // gentle
                Release(MaterialType.Crystal, 0.3f, dir);
                _layer = 3;
                ShowLayer(3);
                OpenedGently = true;
                onOpened?.Invoke();
            }
        }

        void OpenNextLayer(float speed, Vector3 dir)
        {
            Release(LayerMaterial(_layer), speed * fragmentSpeedPerHandSpeed, dir);
            onLayerOpened?.Invoke(_layer);
            _layer++;
            ShowLayer(_layer);
            if (_layer >= 3) onOpened?.Invoke();
        }

        System.Collections.IEnumerator Wobble()
        {
            Vector3 s = transform.localScale;
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                transform.localScale = s * (1f + 0.06f * Mathf.Sin(t / 0.3f * Mathf.PI * 3f));
                yield return null;
            }
            transform.localScale = s;
        }

        void Release(MaterialType type, float speed, Vector3 dir, bool aimAtIslands = false)
        {
            var prefab = type switch
            {
                MaterialType.Rock => rockPrefab,
                MaterialType.Ice => icePrefab,
                _ => crystalPrefab
            };
            if (prefab == null) return;

            int count = type == MaterialType.Crystal ? 1 : fragmentsPerLayer;
            for (int i = 0; i < count; i++)
            {
                var f = Instantiate(prefab, transform.position + Random.insideUnitSphere * spawnSpread, Random.rotation);
                Vector3 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : Random.onUnitSphere;
                if (aimAtIslands && violentTargets != null && violentTargets.Length > 0)
                {
                    var target = violentTargets[Random.Range(0, violentTargets.Length)];
                    if (target) d = (target.position - f.transform.position).normalized;
                    f.Launch(d * speed, islandsDriftTarget);
                    continue;
                }
                Vector3 v = (d + Random.insideUnitSphere * 0.6f).normalized * speed;
                if (_island) _island.SendToHover(f, v);
                else f.Launch(v, islandsDriftTarget);
            }
        }

        static MaterialType LayerMaterial(int layer) =>
            layer == 0 ? MaterialType.Rock : layer == 1 ? MaterialType.Ice : MaterialType.Crystal;

        void ShowLayer(int layer)
        {
            if (shellVisual) shellVisual.SetActive(layer == 0);
            if (insideVisual) insideVisual.SetActive(layer == 1);
            if (coreVisual) coreVisual.SetActive(layer == 2);
            if (brokenVisual) brokenVisual.SetActive(layer == 3);
        }
    }
}
