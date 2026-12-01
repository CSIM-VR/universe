using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Stardust
{
    // rock -> moss, ice -> plants, crystal -> lotus; all three = alive
    public class Island : MonoBehaviour
    {
        public IslandSlot groundSlot;
        public IslandSlot waterSlot;
        public IslandSlot lifeSlot;
        public LifeGrowth life;
        public float waterLifeDelay = 4f;

        [Header("Ruin (hit by a fast fragment)")]
        public ParticleSystem damageEffect;
        [Tooltip("Spawned back out when the island is ruined.")]
        public MaterialFragment rockPrefab, icePrefab, crystalPrefab;
        [Tooltip("Fallback drift target.")]
        public Transform driftTarget;
        public float scatterSpeed = 0.6f;
        [Tooltip("Ignore hits for this long after a ruin.")]
        public float ruinCooldown = 1.5f;

        [Header("Floating materials")]
        [Tooltip("Height above the island.")]
        public float hoverHeight = 0.24f;
        [Tooltip("Offset toward the Builder.")]
        public float hoverInset = 0.2f;
        [Tooltip("Gap between the three materials (island scale 1).")]
        public float hoverGap = 0.08f;

        public UnityEvent onAlive;
        [Tooltip("Was alive and got ruined -> GameFlowManager.IslandLost()")]
        public UnityEvent onLost;
        public bool IsAlive { get; private set; }
        public bool WasRuined { get; private set; }

        float _lastRuin = -99f;
        Transform _hover;

        // where its materials float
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
                _hover.SetPositionAndRotation(c + to * hoverInset * s + Vector3.up * hoverHeight * s, Quaternion.LookRotation(-to, Vector3.up));
                _hover.SetParent(transform, true);
                return _hover;
            }
        }

        // rock left, ice middle, crystal right
        public Vector3 HoverOffset(MaterialType type)
        {
            int i = type == MaterialType.Rock ? -1 : type == MaterialType.Ice ? 0 : 1;
            return HoverPoint.right * (i * hoverGap * transform.lossyScale.x);
        }

        public void SendToHover(MaterialFragment f, Vector3 velocity) => f.Launch(velocity, HoverPoint, HoverOffset(f.type));

        void OnEnable()
        {
            if (groundSlot) groundSlot.onFilled.AddListener(OnGround);
            if (waterSlot) waterSlot.onFilled.AddListener(OnWater);
            if (lifeSlot) lifeSlot.onFilled.AddListener(OnLife);
            if (lifeSlot && !(waterSlot && waterSlot.IsFilled))
                lifeSlot.gameObject.SetActive(false); // shown once there is water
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

            StopAllCoroutines();
            life?.Wither();
            if (groundSlot) groundSlot.ResetSlot();
            if (waterSlot) waterSlot.ResetSlot();
            if (lifeSlot) { lifeSlot.ResetSlot(); lifeSlot.gameObject.SetActive(false); }   // back once there is water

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

        public void PlayAll()
        {
            life?.PlayStageByName("Moss");
            life?.PlayStageByName("Plants");
            StartCoroutine(Delayed("WaterLife", waterLifeDelay));
        }
    }
}
