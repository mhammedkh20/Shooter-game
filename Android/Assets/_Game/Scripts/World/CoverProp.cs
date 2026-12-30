using System.Collections.Generic;
using UnityEngine;

namespace BoneClan
{
    /// A prop that protects whoever stands behind it, and fades when it hides the player from the camera.
    public class CoverProp : MonoBehaviour
    {
        public static readonly List<CoverProp> All = new List<CoverProp>();
        [Tooltip("False for the outer walls: they block shots, but do not count as personal cover")] public bool protects = true;

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static MaterialPropertyBlock block;
        Renderer[] renderers; Collider col; float fade = 1f; bool dirty;

        public Collider Collider => col;
        public Bounds Bounds => col.bounds;
        public float Fade => fade;
        [System.NonSerialized] public bool hides;

        void Awake() { renderers = GetComponentsInChildren<Renderer>(); col = GetComponentInChildren<Collider>(); }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); hides = false; SetFade(1f); }

        /// Called by OcclusionFader: 0.15 s from solid to 35 % and back.
        public void Step(float dt, float target, float time)
        {
            float goal = hides ? target : 1f;
            if (fade == goal) return;
            SetFade(Mathf.MoveTowards(fade, goal, dt * (1f - target) / Mathf.Max(0.01f, time)));
        }

        void SetFade(float f)
        {
            fade = f; if (renderers == null) return;
            if (f >= 1f) { if (dirty) foreach (var r in renderers) if (r) r.SetPropertyBlock(null); dirty = false; return; }
            if (block == null) block = new MaterialPropertyBlock();
            block.SetFloat(FadeId, f); dirty = true;
            foreach (var r in renderers) if (r) r.SetPropertyBlock(block);
        }
    }
}
