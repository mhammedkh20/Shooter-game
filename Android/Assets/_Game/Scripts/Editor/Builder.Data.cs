using UnityEditor;
using UnityEngine;

namespace BoneClan.EditorTools
{
    public static partial class Builder
    {
        /// Creates the tuning assets once. Later changes made by hand in the Inspector are kept; "Reset Data" goes back to these numbers.
        [MenuItem("BoneClan/Steps/4 Data")] public static void BuildData() => Data(false);
        [MenuItem("BoneClan/Reset Data To Defaults")] public static void ResetData() => Data(true);

        static void Data(bool reset)
        {
            T New<T>(string n, System.Action<T> init = null) where T : ScriptableObject
            {
                string p = DataDir + "/" + n + ".asset"; var a = Load<T>(p); bool fresh = a == null; if (!fresh && !reset) return a; var d = ScriptableObject.CreateInstance<T>(); init?.Invoke(d);
                if (fresh) { AssetDatabase.CreateAsset(d, p); a = d; } else { d.name = a.name; EditorUtility.CopySerialized(d, a); EditorUtility.SetDirty(a); Object.DestroyImmediate(d); } return a;
            }
            var cd = New<CameraData>("Camera"); cd.defaultView.fov = 33f; EditorUtility.SetDirty(cd); New<PlayerData>("PlayerData"); New<WeaponData>("WeaponData_BC17"); New<GrenadeData>("GrenadeData"); New<WaveConfig>("WaveConfig");
            New<EnemyData>("EnemyData_Soldier");
            New<EnemyData>("EnemyData_Robot", d => { d.kind = EnemyKind.Robot; d.health = 260f; d.speed = 1.9f; d.turnSpeed = 75f; d.score = 300; d.ammoDrop = 60; d.ammoChance = 0.75f; d.pickupChance = 0.35f; d.barColor = new Color(0.55f, 0.68f, 0.82f); d.chestHeight = 1.05f; d.barHeight = 2.25f; d.range = 16f; d.burst = 3; d.damage = 14f; d.burstInterval = 0.28f; d.pause = 2.2f; d.warning = 0.9f; d.propImpulse = 4f; d.bulletMultiplier = 0.8f; d.behindMultiplier = 1.5f; d.explosionMultiplier = 1.4f; d.knockback = 0f; });
            New<EnemyData>("EnemyData_Creature", d => { d.kind = EnemyKind.Creature; d.health = 55f; d.speed = 6.2f; d.turnSpeed = 620f; d.score = 150; d.ammoDrop = 15; d.ammoChance = 0.20f; d.pickupChance = 0.10f; d.barColor = new Color(0.35f, 0.88f, 0.95f); d.chestHeight = 0.62f; d.barHeight = 1.35f; d.range = 0f; d.damage = 14f; d.litMultiplier = 1.5f; d.knockback = 1.6f; });
            AssetDatabase.SaveAssets(); Debug.Log("[BoneClan] data ready");
        }
        static T DataAsset<T>(string n) where T : ScriptableObject => Load<T>(DataDir + "/" + n + ".asset");
    }
}
