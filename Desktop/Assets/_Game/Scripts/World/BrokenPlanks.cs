using UnityEngine;

namespace BoneClan
{
    /// The eleven loose planks: thrown once, then dissolved.
    public class BrokenPlanks : MonoBehaviour
    {
        public Rigidbody[] planks; public Renderer[] renderers;
        static readonly int FadeId = Shader.PropertyToID("_Fade"); static MaterialPropertyBlock block; Vector3[] pos; Quaternion[] rot; float life;

        void Awake() { pos = new Vector3[planks.Length]; rot = new Quaternion[planks.Length]; for (int i = 0; i < planks.Length; i++) { pos[i] = planks[i].transform.localPosition; rot[i] = planks[i].transform.localRotation; } }

        public void Explode(Vector3 from, float force, float seconds)
        {
            life = seconds; Fade(1f);
            for (int i = 0; i < planks.Length; i++)
            {
                var p = planks[i]; p.transform.localPosition = pos[i]; p.transform.localRotation = rot[i]; p.isKinematic = false; p.position = p.transform.position; p.rotation = p.transform.rotation; p.linearVelocity = p.angularVelocity = Vector3.zero;
                Vector3 d = p.worldCenterOfMass - from; float dist = d.magnitude; d.y = Mathf.Abs(d.y) * 0.4f + 0.35f * dist;
                p.AddForce(d.normalized * force * Random.Range(0.55f, 1.15f) * Mathf.Clamp(1.6f / Mathf.Max(0.6f, dist), 0.45f, 1.3f), ForceMode.VelocityChange); p.AddTorque(Random.insideUnitSphere * force * 1.6f, ForceMode.VelocityChange);
            }
        }

        void Fade(float f) { if (block == null) block = new MaterialPropertyBlock(); block.SetFloat(FadeId, f); foreach (var r in renderers) r.SetPropertyBlock(f >= 1f ? null : block); }

        void Update()
        {
            life -= Time.deltaTime; if (life < 1f) Fade(Mathf.Clamp01(life));
            if (life <= 0f) { foreach (var p in planks) p.isKinematic = true; Pool.Release(gameObject); }
        }
    }
}
