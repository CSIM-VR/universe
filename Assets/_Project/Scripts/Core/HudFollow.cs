using UnityEngine;
using UnityEngine.UI;

namespace Stardust
{
    // hint panel: fixed in the world (default), pinned to the view, or following the head
    public class HudFollow : MonoBehaviour
    {
        public Transform head;
        [Tooltip("Degrees the player can look away before the panel follows.")]
        public float deadZone = 22f;
        public float followTime = 0.35f;
        public bool drawOnTop = true;
        [Tooltip("Recentre after settleDelay if off by more than this.")]
        public float settleAngle = 10f;
        public float settleDelay = 1.2f;

        [Header("Fixed in the world")]
        [Tooltip("Place the hints once, up and to the left of where the player looks, and leave them there. Placed again after a role switch.")]
        public bool fixedInWorld = true;
        [Tooltip("Seconds after start (or after a switch) before the panel is placed.")]
        public float placeDelay = 0.6f;

        [Header("Top-left")]
        [Tooltip("Pin the hints to the top-left of the view (used when fixedInWorld is off).")]
        public bool pinTopLeft = true;
        [Tooltip("Degrees from the view centre.")]
        public float cornerLeft = 30f, cornerUp = 18f;
        [Tooltip("Keep the text this many degrees clear of asteroids and islands.")]
        public float clearMargin = 4f;
        [Tooltip("Text size when pinned.")]
        public float pinnedScale = 0.8f;

        Vector3 _offset;
        Vector3 _scale;       // panel scale at rig scale 1
        float _baseRig = 1f;
        Vector3 _vel;
        bool _following;
        float _offCentreFor;
        Vector3 _lastHead;
        float _lastRig;

        float Rig => head ? head.lossyScale.x / _baseRig : 1f;

        // read in Awake, before the rig is scaled
        void Awake()
        {
            if (!head) head = transform.parent;
            if (!head) return;
            _offset = transform.localPosition;
            _baseRig = head.lossyScale.x;
            _scale = transform.lossyScale;
        }

        void Start()
        {
            if (!head) { enabled = false; return; }
            if (drawOnTop) DrawOnTop();
            if (fixedInWorld) { StartCoroutine(KeepFixed()); return; }
            if (pinTopLeft) { Pin(); return; }
            transform.SetParent(null, true);
            _lastHead = head.position;
            _lastRig = 1f;
            Snap();
        }

        void Pin()
        {
            enabled = false;
            if (transform.parent != head) transform.SetParent(head, false);
            var rot = Quaternion.Euler(-cornerUp, -cornerLeft, 0f);
            float dist = _offset.z > 0.05f ? _offset.z : 0.8f;
            transform.localRotation = rot;
            transform.localPosition = rot * new Vector3(0f, 0f, dist);
            transform.localScale *= pinnedScale;
            LeftAlign();
        }

        // place once, then again whenever the rig is rescaled or moved (role switch)
        System.Collections.IEnumerator KeepFixed()
        {
            LeftAlign();
            transform.SetParent(null, true);
            yield return new WaitForSeconds(placeDelay);
            PlaceFixed();
            float rig = Rig;
            Transform root = head.root;
            Vector3 rootPos = root.position;
            while (true)
            {
                yield return null;
                if (Mathf.Abs(Rig - rig) < 0.01f && (root.position - rootPos).sqrMagnitude < 0.01f) continue;
                transform.localScale = Vector3.zero;   // hidden until placed again
                // wait until the switch has settled
                do
                {
                    rig = Rig;
                    rootPos = root.position;
                    yield return new WaitForSeconds(0.15f);
                } while (Mathf.Abs(Rig - rig) > 0.001f || (root.position - rootPos).sqrMagnitude > 1e-4f);
                PlaceFixed();
                rig = Rig;
                rootPos = root.position;
            }
        }

        void PlaceFixed()
        {
            var yaw = Quaternion.LookRotation(Vector3.ProjectOnPlane(head.forward, Vector3.up).sqrMagnitude > 1e-4f
                ? Vector3.ProjectOnPlane(head.forward, Vector3.up) : Vector3.forward, Vector3.up);
            float dist = _offset.z > 0.05f ? _offset.z : 0.8f;
            transform.localScale = _scale * Rig * pinnedScale;
            FreeSpot(yaw, dist * Rig, out float left, out float up);
            var rot = yaw * Quaternion.Euler(-up, -left, 0f);
            transform.position = head.position + rot * new Vector3(0f, 0f, dist * Rig);
            transform.rotation = rot;
        }

        // closest spot to (cornerLeft, cornerUp) where the text covers no asteroid or island
        void FreeSpot(Quaternion yaw, float dist, out float left, out float up)
        {
            left = cornerLeft;
            up = cornerUp;
            var inv = Quaternion.Inverse(yaw);

            // text size in degrees (the text grows right and down from its top-left corner)
            float w = 40f, h = 18f;
            var tm = GetComponentInChildren<TextMesh>();
            var mr = tm ? tm.GetComponent<Renderer>() : null;
            if (mr)
            {
                // measured with the panel facing forward; the steps add a line or two, so leave room
                var lb = mr.localBounds;
                Vector3 size = Vector3.Scale(lb.size, mr.transform.lossyScale);
                if (size.x > 1e-4f) w = 2f * Mathf.Atan(size.x * 0.55f / dist) * Mathf.Rad2Deg;
                if (size.y > 1e-4f) h = 2f * Mathf.Atan(size.y * 0.75f / dist) * Mathf.Rad2Deg;
            }

            // things to keep clear, as circles in (yaw, pitch) degrees
            var circles = new System.Collections.Generic.List<Vector3>();
            void Add(Vector3 centre, float radius)
            {
                Vector3 d = inv * (centre - head.position);
                float r = d.magnitude;
                if (r < 1e-3f) return;
                float az = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(az) > 110f) return;   // behind the player
                float el = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                float half = r <= radius ? 90f : Mathf.Asin(radius / r) * Mathf.Rad2Deg;
                circles.Add(new Vector3(az, el, half + clearMargin));
            }
            foreach (var a in FindObjectsByType<Asteroid>(FindObjectsSortMode.None))
            {
                var col = a.GetComponent<SphereCollider>();
                Add(a.transform.position, col ? col.radius * a.transform.lossyScale.x : 0f);
            }
            foreach (var isl in FindObjectsByType<Island>(FindObjectsSortMode.None))
            {
                var rs = isl.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                var b = rs[0].bounds;
                foreach (var r in rs) if (r.enabled && r.gameObject.activeInHierarchy) b.Encapsulate(r.bounds);
                Add(b.center, b.extents.magnitude * 0.8f);
            }

            bool Free(float l, float u)
            {
                float x0 = -l, x1 = -l + w, y0 = u - h, y1 = u;
                foreach (var c in circles)
                {
                    float dx = c.x - Mathf.Clamp(c.x, x0, x1), dy = c.y - Mathf.Clamp(c.y, y0, y1);
                    if (dx * dx + dy * dy < c.z * c.z) return false;
                }
                return true;
            }

            float best = float.MaxValue;
            for (float l = 10f; l <= 85f; l += 5f)
                for (float u = 45f; u >= -5f; u -= 5f)
                {
                    if (!Free(l, u)) continue;
                    float cost = Mathf.Abs(l - cornerLeft) + 1.5f * Mathf.Abs(u - cornerUp);
                    if (cost < best) { best = cost; left = l; up = u; }
                }
        }

        void LeftAlign(TextAnchor anchor = TextAnchor.UpperLeft)
        {
            foreach (var t in GetComponentsInChildren<TextMesh>(true))
            {
                t.anchor = anchor;
                t.alignment = TextAlignment.Left;
                t.transform.localPosition = new Vector3(0f, 0f, t.transform.localPosition.z);
            }
        }

        void OnEnable() { if (head && transform.parent == null && !fixedInWorld) Snap(); }

        Vector3 Target()
        {
            // ignore roll
            var fwd = head.forward;
            var rot = Quaternion.LookRotation(fwd, Vector3.up);
            return head.position + rot * (_offset * Rig);
        }

        void Snap()
        {
            transform.localScale = _scale * Rig;
            transform.position = Target();
            _vel = Vector3.zero;
            _following = false;
            Face();
        }

        void Face()
        {
            var dir = transform.position - head.position;
            if (dir.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }

        void LateUpdate()
        {
            if (!head || fixedInWorld) return;
            // rig moved or rescaled: snap
            float rig = Rig;
            if (Mathf.Abs(rig - _lastRig) > 0.01f || (head.position - _lastHead).magnitude > 0.5f * rig)
                Snap();
            _lastRig = rig;
            _lastHead = head.position;

            Vector3 target = Target();
            float angle = Vector3.Angle(target - head.position, transform.position - head.position);
            _offCentreFor = angle > settleAngle ? _offCentreFor + Time.deltaTime : 0f;
            if (angle > deadZone || _offCentreFor > settleDelay) _following = true;
            if (_following)
            {
                transform.position = Vector3.SmoothDamp(transform.position, target, ref _vel, followTime);
                if ((transform.position - target).sqrMagnitude < 0.0004f * rig * rig) { _following = false; _offCentreFor = 0f; }
            }
            else
            {
                var d = transform.position - head.position;
                transform.position = head.position + d.normalized * (_offset.magnitude * rig);
            }
            Face();
        }

        void DrawOnTop()
        {
            var canvas = GetComponent<Canvas>();
            if (canvas) canvas.sortingOrder = 100;
            foreach (var g in GetComponentsInChildren<Graphic>(true))
            {
                var mat = new Material(g.materialForRendering ? g.materialForRendering : Canvas.GetDefaultCanvasMaterial());
                mat.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
                mat.renderQueue = 4000;
                g.material = mat;
            }
        }
    }
}
