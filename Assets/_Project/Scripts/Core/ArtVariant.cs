using UnityEngine;

namespace Stardust
{
    // variant from the name number (Island_2 -> 1)
    public class ArtVariant : MonoBehaviour
    {
        public Transform nameSource;
        public GameObject[] variants;

        void Awake()
        {
            if (variants == null || variants.Length == 0) return;
            string n = (nameSource ? nameSource : transform.root).name;
            int end = n.Length, start = end;
            while (start > 0 && char.IsDigit(n[start - 1])) start--;
            int idx = start < end && int.TryParse(n.Substring(start), out int num)
                ? Mathf.Max(0, num - 1)
                : StableHash(n);
            idx %= variants.Length;
            // the same object may be listed twice
            foreach (var v in variants) if (v) v.SetActive(false);
            if (variants[idx]) variants[idx].SetActive(true);
        }

        static int StableHash(string s)
        {
            int h = 0;
            foreach (char c in s) h = (h * 31 + c) & 0x7fffffff;
            return h;
        }
    }
}
