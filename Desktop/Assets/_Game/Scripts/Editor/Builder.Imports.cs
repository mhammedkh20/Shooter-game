using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BoneClan.EditorTools
{
    public static partial class Builder
    {
        static readonly HashSet<string> Loops = new HashSet<string> { "Idle_Aim", "Walk_Aim", "Walk_Back_Aim", "Strafe_L_Aim", "Strafe_R_Aim", "Run_Aim",
            "Idle", "Walk_Cycle_InPlace", "Robot_Trot", "Turret_Scan_Stop", "Creature_Run", "Creature_Idle" };

        /// Short sounds are ready in memory (no delay on the first shot), the long loops stay compressed.
        static void SetupSound(string p)
        {
            var a = (AudioImporter)AssetImporter.GetAtPath(p); bool loop = p.Contains("/Music") || p.Contains("/Ambience"); var d = a.defaultSampleSettings; var load = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; var format = loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            if (d.loadType == load && d.compressionFormat == format && d.preloadAudioData) return; d.loadType = load; d.compressionFormat = format; d.preloadAudioData = true; d.quality = 0.75f; a.defaultSampleSettings = d; a.SaveAndReimport();
        }

        [MenuItem("BoneClan/Steps/2 Import Settings")]
        public static void SetupImports()
        {
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { ModelTex, Gen })) SetupTexture(AssetDatabase.GUIDToAssetPath(g));

            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Game/Resources/SFX" })) SetupSound(AssetDatabase.GUIDToAssetPath(g));
            foreach (var n in new[] { "Player_White", "Enemy_Brown" }) SetupModel(n, ModelImporterAnimationType.Human, false);
            SetupModel("Humanoid_Anims", ModelImporterAnimationType.Human, true);      // own avatar: the root paths differ
            SetupModel("Robot", ModelImporterAnimationType.Generic, true);
            SetupModel("Creature", ModelImporterAnimationType.Generic, true);
            foreach (var n in new[] { "Grenade", "Prop_Barrel_Blue", "Prop_Barrel_Green", "Prop_Barrel_Brown", "Prop_Sandbags", "Prop_Stone_Wall", "Prop_Wood_Barrier", "Prop_Wood_Barrier_Broken", "Dressing", "Environment", "Ammo" })
                SetupModel(n, ModelImporterAnimationType.None, false);
            Debug.Log("[BoneClan] import settings ready");
        }

        const string ImportTag = "boneclan-import-4";                       // raise it when a setting below changes

        /// Raise the number of one model after exporting it again with another rest pose or clip list.
        static readonly Dictionary<string, string> Revision = new Dictionary<string, string> { { "Humanoid_Anims", "3" }, { "Robot", "3" }, { "Creature", "2" }, { "Prop_Wood_Barrier_Broken", "2" } };

        static void SetupTexture(string p)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            string n = Path.GetFileNameWithoutExtension(p), tag = ImportTag + (n.StartsWith("UI_") ? "/sprite2" : "");
            if (ti.userData == tag) return;                                    // unchanged: skip the slow re-import
            ti.userData = tag;
            bool normal = n.EndsWith("_Normal"), linear = n.EndsWith("_MetallicSmoothness") || n.StartsWith("Ground_");
            bool cutout = n == "Weeds" || n == "Fence", soft = n.StartsWith("FX_") || n.StartsWith("UI_");
            ti.textureType = normal ? TextureImporterType.NormalMap : n.StartsWith("UI_") ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (ti.textureType == TextureImporterType.Sprite) { ti.spriteImportMode = SpriteImportMode.Single; ti.spritePixelsPerUnit = 100f; }
            if (!normal) { ti.sRGBTexture = !linear; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = cutout || soft; }
            ti.maxTextureSize = 2048;
            ti.mipmapEnabled = true;
            ti.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            ti.mipMapsPreserveCoverage = cutout; ti.alphaTestReferenceValue = 0.4f;
            ti.anisoLevel = 9;
            ti.filterMode = FilterMode.Trilinear;
            ti.mipMapBias = p.StartsWith(ModelTex) ? -0.6f : -0.25f;             // characters and rifles stay on the sharp mip
            ti.wrapMode = n == "Weeds" || soft ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        static void SetupModel(string name, ModelImporterAnimationType type, bool clips)
        {
            string path = Models + "/" + name + ".fbx";
            var mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) { Debug.LogError("[BoneClan] missing model " + path); return; }
            string tag = ImportTag + (Revision.TryGetValue(name, out var rev) ? "/" + rev : "");
            if (mi.userData == tag) return;
            if (type == ModelImporterAnimationType.Human && mi.userData != "")
            {
                // Unity keeps the skeleton pose of the first import: forget it, so the avatar is measured from the file again
                mi.animationType = ModelImporterAnimationType.None; mi.SaveAndReimport();
                var hd = mi.humanDescription; hd.human = new HumanBone[0]; hd.skeleton = new SkeletonBone[0]; mi.humanDescription = hd;
            }
            mi.userData = tag;
            mi.animationType = type;
            mi.importAnimation = clips;
            mi.importCameras = false; mi.importLights = false; mi.importBlendShapes = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.isReadable = name.StartsWith("Prop_") || name == "Dressing";
            if (type != ModelImporterAnimationType.None) mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.SaveAndReimport();
            if (name == "Humanoid_Anims") UseRestPoseOf(mi, "Player_White");
            if (!clips) return;

            var list = new List<ModelImporterClipAnimation>();
            foreach (var c in mi.defaultClipAnimations)
            {
                string clean = c.name.Substring(c.name.LastIndexOf('|') + 1);
                if (clean.EndsWith(".001")) clean = clean.Substring(0, clean.Length - 4);
                c.name = clean; c.loopTime = Loops.Contains(clean); c.loopPose = false;
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
                if (clean == "Grenade_Throw")
                {
                    list.Add(Part(c, "Grenade_Hold", 40, 60));
                    list.Add(Part(c, "Grenade_Release", 60, 80));
                    continue;
                }
                list.Add(c);
            }
            mi.clipAnimations = list.ToArray();
            mi.SaveAndReimport();
        }

        /// The clip file has no mesh, so Unity takes its "T-pose" from the first animation frame and every clip comes out slightly
        /// bent (hips 5 cm too high, rifle pointing up). Both rigs share the same 52 bones: use the real rest pose of the player.
        static void UseRestPoseOf(ModelImporter mi, string model)
        {
            var src = ((ModelImporter)AssetImporter.GetAtPath(Models + "/" + model + ".fbx")).humanDescription;
            var rest = src.skeleton.ToDictionary(b => b.name, b => b);
            var hd = mi.humanDescription;
            var sk = hd.skeleton; int n = 0;
            for (int i = 1; i < sk.Length; i++)
                if (rest.TryGetValue(sk[i].name, out var b)) { sk[i].position = b.position; sk[i].rotation = b.rotation; sk[i].scale = b.scale; n++; }
            hd.skeleton = sk; hd.human = src.human;
            mi.humanDescription = hd; mi.SaveAndReimport();
            Debug.Log("[BoneClan] rest pose copied for " + n + " bones");
        }

        static ModelImporterClipAnimation Part(ModelImporterClipAnimation src, string name, float a, float b) => new ModelImporterClipAnimation
        {
            name = name, takeName = src.takeName, firstFrame = a, lastFrame = b,
            lockRootRotation = true, lockRootHeightY = true, lockRootPositionXZ = true,
            keepOriginalOrientation = true, keepOriginalPositionY = true, keepOriginalPositionXZ = true
        };

        public static AnimationClip Clip(string model, string clip) =>
            AssetDatabase.LoadAllAssetsAtPath(Models + "/" + model + ".fbx").OfType<AnimationClip>().FirstOrDefault(c => c.name == clip);
    }
}
