using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BoneClan.EditorTools
{
    public static partial class Builder
    {
        [MenuItem("BoneClan/Steps/5 Animators")]
        public static void BuildAnimators()
        {
            var mask = Load<AvatarMask>(Anim + "/UpperBody.mask"); if (!mask) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, Anim + "/UpperBody.mask"); }
            for (var p = AvatarMaskBodyPart.Root; p < AvatarMaskBodyPart.LastBodyPart; p++) mask.SetHumanoidBodyPartActive(p, p == AvatarMaskBodyPart.Body || p == AvatarMaskBodyPart.Head || p == AvatarMaskBodyPart.LeftArm || p == AvatarMaskBodyPart.RightArm || p == AvatarMaskBodyPart.LeftFingers || p == AvatarMaskBodyPart.RightFingers);
            EditorUtility.SetDirty(mask);
            Humanoid("Player", mask, DataAsset<WeaponData>("WeaponData_BC17").reloadTime); Humanoid("Soldier", mask, DataAsset<EnemyData>("EnemyData_Soldier").reloadTime);

            var r = Controller("Robot", "Speed", "Rate"); Tree(r, "Move", "Robot", ("Idle", 0f), ("Robot_Trot", 1f)); State(r, 0, "Death", Clip("Robot", "Robot_Death"));
            var c = Controller("Creature", "Speed", "Rate"); Tree(c, "Move", "Creature", ("Creature_Idle", 0f), ("Creature_Run", 1f)); var at = State(c, 0, "Attack", Clip("Creature", "Creature_Attack")); at.speed = 1.25f; State(c, 0, "Flinch", Clip("Creature", "Creature_Flinch")); State(c, 0, "Death", Clip("Creature", "Creature_Death"));
            AssetDatabase.SaveAssets(); Debug.Log("[BoneClan] animators ready");
        }

        static AnimatorController Controller(string name, params string[] floats)
        {
            string p = Anim + "/" + name + ".controller"; AssetDatabase.DeleteAsset(p); var a = AnimatorController.CreateAnimatorControllerAtPath(p); foreach (var f in floats) a.AddParameter(new AnimatorControllerParameter { name = f, type = AnimatorControllerParameterType.Float, defaultFloat = f == "Rate" ? 1f : 0f }); return a;
        }
        static AnimatorState State(AnimatorController a, int layer, string n, Motion m) { if (m == null && n != "Low") Debug.LogError("[BoneClan] missing clip for " + a.name + "/" + n); var s = a.layers[layer].stateMachine.AddState(n); s.motion = m; s.writeDefaultValues = true; return s; }
        static void Tree(AnimatorController a, string n, string model, params (string clip, float at)[] clips)
        {
            var s = a.CreateBlendTreeInController(n, out var t, 0); t.blendType = BlendTreeType.Simple1D; t.blendParameter = "Speed"; t.useAutomaticThresholds = false; foreach (var c in clips) t.AddChild(Clip(model, c.clip), c.at); s.speedParameterActive = true; s.speedParameter = "Rate"; a.layers[0].stateMachine.defaultState = s;
        }

        static void Humanoid(string name, AvatarMask mask, float reload)
        {
            const string F = "Humanoid_Anims"; var a = Controller(name, "X", "Y", "Rate"); var s = a.CreateBlendTreeInController("Move", out var t, 0); t.blendType = BlendTreeType.FreeformCartesian2D; t.blendParameter = "X"; t.blendParameterY = "Y"; s.speedParameterActive = true; s.speedParameter = "Rate"; a.layers[0].stateMachine.defaultState = s;
            // positions = the natural speed of every clip in m/s, measured from the feet
            t.AddChild(Clip(F, "Idle_Aim"), Vector2.zero); t.AddChild(Clip(F, "Walk_Aim"), new Vector2(0, 1.13f)); t.AddChild(Clip(F, "Walk_Back_Aim"), new Vector2(0, -0.93f)); t.AddChild(Clip(F, "Strafe_L_Aim"), new Vector2(-0.86f, 0)); t.AddChild(Clip(F, "Strafe_R_Aim"), new Vector2(0.86f, 0)); t.AddChild(Clip(F, "Run_Aim"), new Vector2(0, 3.5f)); t.AddChild(Clip(F, "Run_Aim"), new Vector2(0, -3.5f));
            var ch = t.children; ch[6].timeScale = -1f;
            // the run clip starts on another foot than the walk clip: shift it, so blended steps land together
            ch[5].cycleOffset = RunOffset; ch[6].cycleOffset = RunBackOffset; t.children = ch; State(a, 0, "Death", Clip(F, "Death"));
            a.AddLayer(new AnimatorControllerLayer { name = "Upper body", avatarMask = mask, defaultWeight = 1f, blendingMode = AnimatorLayerBlendingMode.Override, stateMachine = SubMachine(a, "Upper body") });
            var aim = State(a, 1, "Aim", Clip(F, "Idle_Aim")); State(a, 1, "Low", null); var rl = State(a, 1, "Reload", Clip(F, "Reload")); rl.speed = Clip(F, "Reload").length / reload; State(a, 1, "Hold", Clip(F, "Grenade_Hold")).speed = 1.6f; State(a, 1, "Release", Clip(F, "Grenade_Release")); State(a, 1, "Hit", Clip(F, "Hit_React")).speed = 1.5f; State(a, 1, "Fire", Clip(F, "Fire_Recoil")); a.layers[1].stateMachine.defaultState = aim;
        }
        const float RunOffset = 0.626f, RunBackOffset = 0.174f;
        static AnimatorStateMachine SubMachine(AnimatorController a, string n) { var m = new AnimatorStateMachine { name = n, hideFlags = HideFlags.HideInHierarchy }; AssetDatabase.AddObjectToAsset(m, a); return m; }
    }
}
