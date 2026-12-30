using UnityEngine;

namespace BoneClan
{
    [CreateAssetMenu(menuName = "BoneClan/Wave Config")]
    public class WaveConfig : ScriptableObject
    {
        public float firstDelay = 3f, breakTime = 6f;
        public int baseCount = 4, addPerWave = 2, maxAlive = 40, eliteEvery = 5;
        [Header("Mix")] public float robotShare = 0.12f, robotPerWave = 0.02f, robotMax = 0.30f, creatureShare = 0.30f;
        [Header("Growth per wave")] public float healthPerWave = 0.06f, speedPerWave = 0.03f, speedMax = 0.35f, accuracyPerWave = 0.04f;
        [Header("Elite")] public float eliteScale = 1.3f, eliteHealth = 3f; public int eliteScore = 3;
        [Header("Spawning")] public float gateWarning = 1f, groupPause = 1.6f;
        [Header("Shooters allowed to fire at the same moment")] public int shootersBase = 2; public float shootersPerWave = 0.5f; public int shootersMax = 6;
        [Header("Rewards")] public int scorePerWave = 250; public float healPerWave = 25f, pickupHeal = 25f;
        [Header("Combo")] public float comboTime = 2.5f, comboStep = 0.25f;
        public int Count(int wave) => baseCount + addPerWave * (wave - 1);
    }
}
