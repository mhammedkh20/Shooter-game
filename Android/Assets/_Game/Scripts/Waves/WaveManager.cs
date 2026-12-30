using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BoneClan
{
    /// Builds each wave, sends groups through the three gates and hands out the rewards.
    public class WaveManager : MonoBehaviour
    {
        public WaveConfig config; public Gate[] gates; public Enemy soldier, robot, creature; public GameObject pickup, ammo; [Tooltip("Fewer rounds than this (magazine + reserve): ammo drops more often")] public int lowAmmo = 45;
        public int Wave { get; private set; }
        public float NextIn { get; private set; }
        public bool Break { get; private set; } = true;
        public int Hostiles => queue.Count + alive;
        public event System.Action<int, string> Announced; public event System.Action<int> Cleared;
        struct Order { public Enemy prefab; public bool elite; }
        readonly Queue<Order> queue = new Queue<Order>(); int alive;
        /// Debug option: the next wave to start with (Editor tests).
        public static int StartAt = 1;

        void Awake() { Pool.Warm(soldier.gameObject, 10); Pool.Warm(creature.gameObject, 8); Pool.Warm(robot.gameObject, 3); Pool.Warm(ammo, 10); }
        public void Begin() { Wave = Mathf.Max(1, StartAt) - 1; StopAllCoroutines(); StartCoroutine(Run()); }

        IEnumerator Run()
        {
            Break = true; for (NextIn = config.firstDelay; NextIn > 0f; NextIn -= Time.deltaTime) yield return null;
            while (true)
            {
                Wave++; Break = false; NextIn = 0f; Compose(Wave); EnemySoldier.ShootersMax = Mathf.Min(config.shootersMax, config.shootersBase + Mathf.FloorToInt((Wave - 1) * config.shootersPerWave)); Announced?.Invoke(Wave, Line(Wave)); AudioManager.Play("WaveStart", Vector3.zero); AudioManager.Intensity = Mathf.Clamp01(0.45f + Wave * 0.07f);
                yield return new WaitForSeconds(0.8f); int g = Random.Range(0, gates.Length);
                while (queue.Count > 0)
                {
                    while (alive >= config.maxAlive) yield return null;
                    var gate = gates[g++ % gates.Length]; int n = Mathf.Min(queue.Count, Random.Range(2, 4), config.maxAlive - alive); StartCoroutine(Group(gate, n)); if (queue.Count > 0) yield return new WaitForSeconds(config.groupPause);
                }
                while (alive > 0) yield return null;
                AudioManager.Intensity = 0f; int reward = config.scorePerWave * Wave; GameManager.I.AddScore(reward); PlayerController.I.health.Heal(config.healPerWave); PlayerController.I.rifle.AddAmmo(PlayerController.I.rifle.data.ammoPerWave); Cleared?.Invoke(reward);
                Break = true; for (NextIn = config.breakTime; NextIn > 0f; NextIn -= Time.deltaTime) yield return null;
            }
        }

        string Line(int w) => w % config.eliteEvery == 0 ? "Elite unit inbound, stay behind cover" : w == 1 ? "Soldiers at the gates, use your cover" : w == 2 ? "Creatures incoming, keep your light on them" : w == 3 ? "Armored robots, shoot them from behind" : w % 3 == 1 ? "They are getting faster" : w % 3 == 2 ? "Watch your sides" : "Hold the arena";

        void Compose(int w)
        {
            queue.Clear(); int n = config.Count(w); var list = new List<Order>(n);
            if (w % config.eliteEvery == 0)
            {
                list.Add(new Order { prefab = robot }); list.Add(new Order { prefab = robot }); int pack = Random.Range(3, 5); for (int k = 0; k < pack; k++) list.Add(new Order { prefab = creature });
                int pick = (w / config.eliteEvery) % 3; list.Add(new Order { prefab = pick == 1 ? soldier : pick == 2 ? robot : creature, elite = true });
            }
            else if (w == 2) { list.Add(new Order { prefab = creature }); list.Add(new Order { prefab = creature }); }
            else if (w > 2)
            {
                int r = Mathf.Max(1, Mathf.RoundToInt(n * Mathf.Min(config.robotMax, config.robotShare + config.robotPerWave * (w - 3)))), c = Mathf.Max(2, Mathf.RoundToInt(n * config.creatureShare)); for (int k = 0; k < c; k++) list.Add(new Order { prefab = creature }); for (int k = 0; k < r; k++) list.Add(new Order { prefab = robot });
            }
            int soldiers = Mathf.Max(0, n - list.Count);
            // soldiers first, then the pack stays together, robots spread out
            for (int k = 0; k < soldiers; k++) list.Insert(k < 2 ? 0 : Random.Range(0, 3), new Order { prefab = soldier }); foreach (var o in list) queue.Enqueue(o);
        }

        IEnumerator Group(Gate gate, int n)
        {
            alive += n; var orders = new Order[n]; for (int k = 0; k < n; k++) orders[k] = queue.Dequeue(); gate.Warn(config.gateWarning); yield return new WaitForSeconds(config.gateWarning);
            for (int k = 0; k < n; k++) { Spawn(orders[k].prefab, gate.spawn.position + gate.spawn.right * ((k - (n - 1) * 0.5f) * 1.3f) + gate.spawn.forward * Random.Range(-1f, 0f), gate.spawn.rotation, orders[k].elite); yield return new WaitForSeconds(0.25f); }
        }

        public Enemy Spawn(Enemy prefab, Vector3 p, Quaternion r, bool elite)
        {
            int w = Mathf.Max(1, Wave); var e = Pool.Get(prefab.gameObject, p, r).GetComponent<Enemy>(); e.Spawn(p, r, 1f + config.healthPerWave * (w - 1), 1f + Mathf.Min(config.speedMax, config.speedPerWave * (w - 1)), Mathf.Max(0.5f, 1f - config.accuracyPerWave * (w - 1)), config, elite); return e;
        }
        /// For tests: an extra enemy that is counted like the others.
        public Enemy Extra(Enemy prefab, Vector3 p, bool elite = false) { alive++; return Spawn(prefab, p, Quaternion.LookRotation(PlayerController.I.transform.position - p), elite); }

        public void Killed(Enemy e)
        {
            alive = Mathf.Max(0, alive - 1); Vector3 p = e.transform.position, me = PlayerController.I.transform.position - p; me.y = 0f; me = me.sqrMagnitude > 0.01f ? me.normalized : Vector3.back; Vector3 side = Vector3.Cross(Vector3.up, me);
            // ammo is luck, not every enemy has some; when he is nearly out, the luck is better
            var gun = PlayerController.I.rifle; float luck = e.Elite ? Mathf.Max(0.8f, e.data.ammoChance) : e.data.ammoChance; if (gun.Ammo + gun.Reserve < lowAmmo) luck = Mathf.Min(1f, luck * 1.8f);
            if (Random.value < luck) Pool.Get(ammo, Free(p + me * 0.85f + side * Random.Range(-0.25f, 0.25f)), Quaternion.identity).GetComponent<AmmoPickup>().Fill(e.data.ammoDrop * (e.Elite ? 2 : 1));
            if (e.Elite || Random.value < e.data.pickupChance) Pool.Get(pickup, Free(p - side * 0.9f), Quaternion.identity);
            if (alive == 0 && queue.Count == 0 && !Break) GameTime.SlowMotion(0.28f, 0.8f);
        }
        /// A place on the floor he can really walk to.
        static Vector3 Free(Vector3 p) { p.y = 0f; if (UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 2.5f, UnityEngine.AI.NavMesh.AllAreas)) p = h.position; return new Vector3(Mathf.Clamp(p.x, -18.8f, 18.8f), 0f, Mathf.Clamp(p.z, -18.8f, 18.8f)); }
        public void StopSpawning() { StopAllCoroutines(); queue.Clear(); }
    }
}
