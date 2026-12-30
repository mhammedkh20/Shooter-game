using System.Collections.Generic;
using UnityEngine;

namespace BoneClan
{
    /// Reuses every object that repeats, so a fight never allocates.
    public class Pool : MonoBehaviour
    {
        static Pool i;
        readonly Dictionary<GameObject, Stack<GameObject>> free = new Dictionary<GameObject, Stack<GameObject>>();
        readonly Dictionary<GameObject, GameObject> source = new Dictionary<GameObject, GameObject>();

        static Pool I { get { if (!i) i = new GameObject("Pool").AddComponent<Pool>(); return i; } }
        void OnDestroy() { if (i == this) i = null; }

        public static void Warm(GameObject prefab, int n)
        {
            if (!prefab) return;
            for (int k = 0; k < n; k++) { var g = I.Make(prefab); g.SetActive(false); I.Stack(prefab).Push(g); }
        }

        public static GameObject Get(GameObject prefab, Vector3 pos, Quaternion rot)
        {
            var s = I.Stack(prefab); GameObject g = null;
            while (s.Count > 0 && !g) g = s.Pop();
            if (!g) g = I.Make(prefab);
            g.transform.SetPositionAndRotation(pos, rot); g.SetActive(true); return g;
        }

        public static void Release(GameObject g)
        {
            if (!g || !i) return;
            if (!g.activeSelf) return;
            g.SetActive(false);
            if (I.source.TryGetValue(g, out var p)) { g.transform.SetParent(I.transform, false); I.Stack(p).Push(g); } else Destroy(g);
        }

        Stack<GameObject> Stack(GameObject p) { if (!free.TryGetValue(p, out var s)) free[p] = s = new Stack<GameObject>(); return s; }
        GameObject Make(GameObject p) { var g = Instantiate(p, transform); source[g] = p; return g; }
    }
}
