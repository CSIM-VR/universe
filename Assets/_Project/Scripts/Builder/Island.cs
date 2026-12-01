using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Stardust
{
    /// <summary>
    /// One floating island. Listens to its three slots and runs the life succession:
    ///   ground filled  -> "Moss"
    ///   water filled   -> "Plants", then after waterLifeDelay -> "WaterLife"
    ///   crystal filled -> "Lotus"   (only after ground and water)
    /// When all three are filled the island is alive.
    ///
    /// A fast fragment (thrown hard, or the optional violent break) RUINS the island it hits: life withers, the three slots are empty
    /// again, and the island's rock / ice / crystal burst back out as fragments, so the Builder can rebuild it.
    /// </summary>
    public class Island : MonoBehaviour
    {
        public IslandSlot groundSlot;
        public IslandSlot waterSlot;
        public IslandSlot lifeSlot;
        public LifeGrowth life;
        public float waterLifeDelay = 4f;

        [Header("Ruin (hit by a fast fragment)")]
        public ParticleSystem damageEffect;
        [Tooltip("Spawned back out of a ruined island, one per filled slot (set by the scene builder).")]
        public MaterialFragment rockPrefab, icePrefab, crystalPrefab;
        [Tooltip("Where the scattered fragments drift to afterwards (the Builder's gathering point).")]
        public Transform driftTarget;
        public float scatterSpeed = 0.6f;
        [Tooltip("Ignore further hits for this long after a ruin (several fragments arrive together).")]
        public float ruinCooldown = 1.5f;

        [Header("Where its materials float (above the island, on the Builder's side)")]
        [Tooltip("Height of the floating materials above the island's centre (metres, at island scale 1).")]
        public float hoverHeight = 0.24f;
        [Tooltip("How far the floating materials sit from the island's centre toward the Builder (metres, island scale 1).")]
        public float hoverInset = 0.2f;
        [Tooltip("Gap between the rock, the ice and the crystal (metres, island scale 1).")]
        public float hoverGap = 0.08f;

        public UnityEvent onAlive;
        [Tooltip("Was alive and got ruined -> GameFlowManager.IslandLost()")]
        public UnityEvent onLost;
        public bool IsAlive { get; private set; }
        public bool WasRuined { get; private set; }

        float _lastRuin = -99f;
        Transform _hover;

        /// <summary>
        /// The spot this island's materials float at: above the island, slightly toward where the Builder stands, so
        /// they are within reach. Each material keeps its own place in a row: rock left, ice middle, crystal right.
        /// </summary>
        public Transform HoverPoint
        {
            get
            {
                if (_hover) return _hover;
                var sw = FindAnyObjectByType<PerspectiveSwitcher>();
                Vector3 me = sw && sw.builderAnchor ? sw.builderAnchor.position : Vector3.zero;
                Vector3 c = transform.position, to = me - c;
                to.y = 0f;
                to = to.sqrMagnitude > 1e-4f ? to.normalized : Vector3.back;
                float s = transform.lossyScale.x;
                _hover = new GameObject("HoverPoint").transform;
                // facing the Builder: its right is the Builder's right
                _hover.SetPositionAndRotation(c + to * hoverInset * s + Vector3.up * hoverHeight * s, Quaternion.LookRotation(-to, Vector3.up));
                _hover.SetParent(transform, true);
                return _hover;
            }
        }

        /// <summary>World offset from <see cref="HoverPoint"/> for one material (rock left, ice middle, crystal right).</summary>
        public Vector3 HoverOffset(MaterialType type)
        {
            int i = type == MaterialType.Rock ? -1 : type == MaterialType.Ice ? 0 : 1;
            return HoverPoint.right * (i * hoverGap * transform.lossyScale.x);
        }

        /// <summary>Send a fragment to float at its place above this island.</summary>
        public void SendToHover(MaterialFragment f, Vector3 velocity) => f.Launch(velocity, HoverPoint, HoverOffset(f.type));

        void OnEnable()
        {
            if (groundSlot) groundSlot.onFilled.AddListener(OnGround);
            if (waterSlot) waterSlot.onFilled.AddListener(OnWater);
            if (lifeSlot) lifeSlot.onFilled.AddListener(OnLife);
            if (lifeSlot && !(waterSlot && waterSlot.IsFilled))
                lifeSlot.gameObject.SetActive(false); // crystal slot appears once there is water
        }

        void OnDisable()
        {
            if (groundSlot) groundSlot.onFilled.RemoveListener(OnGround);
            if (waterSlot) waterSlot.onFilled.RemoveListener(OnWater);
            if (lifeSlot) lifeSlot.onFilled.RemoveListener(OnLife);
        }

        void OnGround() { life?.PlayStageByName("Moss"); CheckAlive(); }

        void OnWater()
        {
            life?.PlayStageByName("Plants");
            StartCoroutine(Delayed("WaterLife", waterLifeDelay));
            if (lifeSlot) lifeSlot.gameObject.SetActive(true);
            CheckAlive();
        }

        void OnLife() { life?.PlayStageByName("Lotus"); CheckAlive(); }

        IEnumerator Delayed(string stage, float delay)
        {
            yield return new WaitForSeconds(delay);
            life?.PlayStageByName(stage);
        }

        void CheckAlive()
        {
            if (IsAlive) return;
            if (groundSlot && groundSlot.IsFilled && waterSlot && waterSlot.IsFilled && lifeSlot && lifeSlot.IsFilled)
            {
                IsAlive = true;
                onAlive?.Invoke();
            }
        }

        /// <summary>Hit by a fast fragment (violent break). Ruins the island if anything was built on it.</summary>
        public void TakeDamage(Vector3 point)
        {
            Burst(point, 30);
            if (Time.time - _lastRuin < ruinCooldown) return;
            bool ground = groundSlot && groundSlot.IsFilled;
            bool water = waterSlot && waterSlot.IsFilled;
            bool lotus = lifeSlot && lifeSlot.IsFilled;
            if (!ground && !water && !lotus) return;   // nothing built yet: just dust
            _lastRuin = Time.time;
            WasRuined = true;

            StopAllCoroutines();                       // a pending "WaterLife" stage must not regrow
            life?.Wither();
            if (groundSlot) groundSlot.ResetSlot();
            if (waterSlot) waterSlot.ResetSlot();
            if (lifeSlot) { lifeSlot.ResetSlot(); lifeSlot.gameObject.SetActive(false); }   // back once there is water

            // what the island was made of bursts back out
            if (ground) Scatter(rockPrefab, point);
            if (water) Scatter(icePrefab, point);
            if (lotus) Scatter(crystalPrefab, point);
            Burst(point, 120);
            StartCoroutine(Shake());

            if (IsAlive) { IsAlive = false; onLost?.Invoke(); }
            Debug.Log($"[Island] {name} ruined by a violent break (ground={ground} water={water} lotus={lotus})");
        }

        void Scatter(MaterialFragment prefab, Vector3 point)
        {
            if (!prefab) return;
            float s = transform.lossyScale.x;
            var pos = transform.position + Vector3.up * 0.12f * s + Random.insideUnitSphere * 0.08f * s;
            var f = Instantiate(prefab, pos, Random.rotation);
            var dir = (pos - point + Vector3.up * 0.1f * s).normalized;
            SendToHover(f, (dir + Random.insideUnitSphere * 0.4f).normalized * scatterSpeed * s);
        }

        void Burst(Vector3 point, int count)
        {
            if (!damageEffect) return;
            damageEffect.transform.position = point;
            damageEffect.Emit(count);
        }

        IEnumerator Shake()
        {
            Vector3 home = transform.position;
            float amp = 0.03f * transform.lossyScale.x;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                transform.position = home + Random.insideUnitSphere * amp * (1f - t / 0.8f);
                yield return null;
            }
            transform.position = home;
        }

        /// <summary>Lets life grow on its own (used when seeds drift across a bridge to island 2).</summary>
        public void PlayAll()
        {
            life?.PlayStageByName("Moss");
            life?.PlayStageByName("Plants");
            StartCoroutine(Delayed("WaterLife", waterLifeDelay));
        }
    }
}
