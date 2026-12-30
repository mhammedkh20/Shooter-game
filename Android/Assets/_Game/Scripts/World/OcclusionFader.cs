using UnityEngine;

namespace BoneClan
{
    /// When a prop stands between the camera and the player, only that prop fades to 35 %.
    [DefaultExecutionOrder(300)]
    public class OcclusionFader : MonoBehaviour
    {
        public Transform player;
        [Range(0, 1)] public float fadedAlpha = 0.35f;
        public float time = 0.15f;
        static readonly float[] Heights = { 0.25f, 0.7f, 1.15f, 1.6f };
        readonly RaycastHit[] hits = new RaycastHit[16];

        void LateUpdate()
        {
            if (!player) return;
            var all = CoverProp.All;
            for (int i = 0; i < all.Count; i++) all[i].hides = false;
            Vector3 cam = transform.position; Vector3 side = transform.right * 0.22f;
            for (int h = 0; h < Heights.Length; h++)
                for (int s = -1; s <= 1; s++)
                {
                    Vector3 to = player.position + Vector3.up * Heights[h] + side * s, d = to - cam;
                    int n = Physics.RaycastNonAlloc(cam, d.normalized, hits, d.magnitude - 0.1f, Layers.Props, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++) { var c = hits[i].collider.GetComponentInParent<CoverProp>(); if (c) c.hides = true; }
                }
            for (int i = 0; i < all.Count; i++) all[i].Step(Time.unscaledDeltaTime, fadedAlpha, time);
        }
    }
}
