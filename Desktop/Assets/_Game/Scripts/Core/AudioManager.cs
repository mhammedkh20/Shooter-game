using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoneClan
{
    /// The whole mix lives in this one table. Sounds are loaded from Resources/SFX by name: Shot_0, Shot_1, ...
    public class AudioManager : MonoBehaviour
    {
        [Serializable] public class Entry { public string name; [Range(0, 1)] public float volume = 0.5f; public float pitchSpread = 0.05f; public int maxVoices = 3; public float minGap = 0.03f; [Tooltip("0 = flat, 1 = fully 3D")] public float spatial = 0.75f; [NonSerialized] public AudioClip[] clips; [NonSerialized] public float last; [NonSerialized] public int playing, lastIndex; }

        public Entry[] table =
        {
            E("Shot", 0.85f, 0.035f, 4, 0.05f, 0.1f), E("EnemyShot", 0.80f, 0.06f, 4, 0.04f, 0.85f), E("RobotShot", 0.75f, 0.05f, 3, 0.08f, 0.85f), E("Explosion", 1.00f, 0.05f, 3, 0.05f, 0.6f),
            E("MagOut", 0.70f, 0.03f, 1, 0.1f, 0f), E("MagIn", 0.70f, 0.03f, 1, 0.1f, 0f), E("Reload", 0.70f, 0.03f, 1, 0.1f, 0f), E("MagDrop", 0.62f, 0.06f, 3, 0.05f, 0.5f), E("DryFire", 0.60f, 0.02f, 1, 0.1f, 0f), E("Pin", 0.60f, 0.02f, 1, 0.1f, 0f),
            E("GrenadeBounce", 0.45f, 0.08f, 2, 0.05f, 0.8f), E("Tick", 0.30f, 0.02f, 2, 0.05f, 0.3f), E("WoodHit", 0.50f, 0.10f, 3, 0.04f, 0.85f), E("WoodBreak", 0.80f, 0.06f, 2, 0.05f, 0.8f), E("MetalPing", 0.40f, 0.12f, 3, 0.05f, 0.85f),
            E("StoneHit", 0.45f, 0.10f, 3, 0.05f, 0.85f), E("SandThud", 0.45f, 0.10f, 3, 0.05f, 0.85f), E("FleshHit", 0.55f, 0.08f, 3, 0.04f, 0.7f), E("Step", 0.50f, 0.07f, 4, 0.05f, 0.2f), E("PlayerHurt", 0.65f, 0.05f, 1, 0.35f, 0f), E("BodyFall", 0.60f, 0.06f, 2, 0.05f, 0.7f),
            E("Death", 0.70f, 0.07f, 3, 0.06f, 0.8f), E("RobotDeath", 0.70f, 0.04f, 2, 0.1f, 0.8f), E("RobotCharge", 0.50f, 0.04f, 2, 0.1f, 0.85f), E("RobotStep", 0.42f, 0.06f, 3, 0.1f, 0.9f), E("CreatureDeath", 0.70f, 0.06f, 3, 0.06f, 0.8f), E("CreatureHiss", 0.55f, 0.08f, 2, 0.35f, 0.85f), E("CreatureBite", 0.65f, 0.07f, 2, 0.1f, 0.8f),
            E("Cloth", 0.35f, 0.08f, 2, 0.15f, 0.9f), E("Spawn", 0.50f, 0.03f, 2, 0.3f, 0.5f), E("WaveStart", 0.55f, 0f, 1, 0.5f, 0f), E("Click", 0.35f, 0.02f, 1, 0.03f, 0f), E("Hit", 0.22f, 0.04f, 2, 0.03f, 0f), E("Kill", 0.32f, 0.02f, 2, 0.03f, 0f), E("Pickup", 0.50f, 0.02f, 1, 0.1f, 0f), E("AmmoPickup", 0.60f, 0.04f, 2, 0.06f, 0f), E("GateAlarm", 0.34f, 0.02f, 2, 0.4f, 0.55f), E("Servo", 0.28f, 0.06f, 2, 0.25f, 0.9f)
        };
        [Header("Music")] public float musicVolume = 0.32f, drumVolume = 0.22f, ambienceVolume = 0.30f, duckAmount = 0.55f, duckTime = 0.9f;
        [Header("Used when a file with the right name does not exist yet")] public string[] fallbacks = { "BodyFall>SandThud", "RobotStep>MetalPing", "Cloth>Reload", "Click>Tick", "Hit>Tick", "Kill>MetalPing", "Pickup>Pin", "AmmoPickup>MagIn" };

        static AudioManager i; static Entry E(string n, float v, float p, int voices, float gap, float spatial) => new Entry { name = n, volume = v, pitchSpread = p, maxVoices = voices, minGap = gap, spatial = spatial };
        readonly Dictionary<string, Entry> map = new Dictionary<string, Entry>(); AudioSource[] voices; Entry[] owner; AudioSource music, drums, ambience; float duck, fight;
        public static float Master { get => PlayerPrefs.GetFloat("bc_vol", 0.8f); set { PlayerPrefs.SetFloat("bc_vol", value); AudioListener.volume = value; } }
        /// Tests: every sound as it starts.
        public static Action<Entry, AudioSource> Log;
        /// 0-1: how hot the fight is, raises the drum layer.
        public static float Intensity;

        void Awake()
        {
            i = this; AudioListener.volume = Master; Intensity = 0f; var all = Resources.LoadAll<AudioClip>("SFX");
            foreach (var e in table) { e.clips = Find(all, e.name); map[e.name] = e; }
            foreach (var f in fallbacks) { int k = f.IndexOf('>'); if (k > 0 && map.TryGetValue(f.Substring(0, k), out var e) && e.clips.Length == 0) e.clips = Find(all, f.Substring(k + 1)); }
            voices = new AudioSource[30]; owner = new Entry[voices.Length]; for (int k = 0; k < voices.Length; k++) voices[k] = Source("Voice", false);
            music = Loop(all, "MusicDrone"); drums = Loop(all, "MusicPulse"); ambience = Loop(all, "Ambience");
        }
        void OnDestroy() { if (i == this) i = null; }
        static AudioClip[] Find(AudioClip[] all, string n) { var l = new List<AudioClip>(); foreach (var c in all) if (c.name.Length > n.Length && c.name[n.Length] == '_' && c.name.StartsWith(n, StringComparison.Ordinal)) l.Add(c); return l.ToArray(); }
        AudioSource Source(string n, bool loop) { var s = new GameObject(n).AddComponent<AudioSource>(); s.transform.SetParent(transform); s.playOnAwake = false; s.loop = loop; s.dopplerLevel = 0f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 6f; s.maxDistance = 46f; s.spread = 60f; return s; }
        AudioSource Loop(AudioClip[] all, string n) { var c = Find(all, n); if (c.Length == 0) return null; var s = Source(n, true); s.clip = c[0]; s.volume = 0f; s.ignoreListenerPause = true; s.Play(); return s; }

        public static void Play(string name, Vector3 at, float volume = 1f, float pitch = 1f)
        {
            if (!i || !i.map.TryGetValue(name, out var e) || e.clips.Length == 0) return; float now = Log != null ? Time.time : Time.unscaledTime; if (now - e.last < e.minGap && now >= e.last) return;
            int slot = -1; float oldest = -1f; e.playing = 0;
            for (int k = 0; k < i.voices.Length; k++)
            {
                if (!i.voices[k].isPlaying) { if (slot < 0 || oldest >= 0f) { slot = k; oldest = -1f; } continue; }
                if (i.owner[k] == e) e.playing++;
            }
            if (e.playing >= e.maxVoices)                                                   // take over the oldest voice of the same sound
                for (int k = 0; k < i.voices.Length; k++) if (i.voices[k].isPlaying && i.owner[k] == e && i.voices[k].time > oldest) { oldest = i.voices[k].time; slot = k; }
            if (slot < 0) return;
            int c = UnityEngine.Random.Range(0, e.clips.Length); if (e.clips.Length > 1 && c == e.lastIndex) c = (c + 1) % e.clips.Length; e.lastIndex = c; e.last = now;
            var s = i.voices[slot]; i.owner[slot] = e; s.Stop(); s.clip = e.clips[c]; s.transform.position = at; s.spatialBlend = e.spatial; s.pitch = pitch * UnityEngine.Random.Range(1f - e.pitchSpread, 1f + e.pitchSpread) * Mathf.Lerp(0.75f, 1f, Time.timeScale); s.volume = e.volume * volume * UnityEngine.Random.Range(0.92f, 1f); s.Play(); if (Log != null) Log(e, s);
        }

        public static void Impact(Surface s, Vector3 p) { switch (s) { case Surface.Wood: Play("WoodHit", p); break; case Surface.Metal: case Surface.Robot: Play("MetalPing", p); break; case Surface.Sand: Play("SandThud", p); break; case Surface.Stone: Play("StoneHit", p); break; default: Play("FleshHit", p); break; } }
        public static void Duck() { if (i) i.duck = 1f; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime; duck = Mathf.MoveTowards(duck, 0f, dt / duckTime); fight = Mathf.MoveTowards(fight, Intensity, dt * 0.35f); float d = 1f - duckAmount * duck, p = GameTime.Paused ? 0.45f : 1f;
            if (music) music.volume = Mathf.MoveTowards(music.volume, musicVolume * d * p, dt); if (drums) drums.volume = Mathf.MoveTowards(drums.volume, drumVolume * fight * d * p, dt); if (ambience) ambience.volume = Mathf.MoveTowards(ambience.volume, ambienceVolume * d * p, dt);
        }
    }
}
