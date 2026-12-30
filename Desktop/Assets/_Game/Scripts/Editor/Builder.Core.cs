using System.IO;
using UnityEditor;
using UnityEngine;

namespace BoneClan.EditorTools
{
    /// The whole game is generated from here. Menu: BoneClan > Build Everything, or any single step.
    public static partial class Builder
    {
        public const string Root = "Assets/_Game";
        public const string Models = Root + "/Art/Models";
        public const string ModelTex = Models + "/Textures";
        public const string Gen = Root + "/Art/Generated";
        public const string Mats = Root + "/Art/Materials";
        public const string Meshes = Root + "/Art/Meshes";
        public const string Anim = Root + "/Animation";
        public const string DataDir = Root + "/Data";
        public const string Prefabs = Root + "/Prefabs";
        public const string Scenes = Root + "/Scenes";
        public const string SettingsDir = Root + "/Settings";

        static void Folders()
        {
            foreach (var f in new[] { Gen, Mats, Meshes, Anim, DataDir, Prefabs, Scenes, SettingsDir }) Directory.CreateDirectory(f);
            AssetDatabase.Refresh();
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = Load<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        static void SaveMesh(Mesh m, string path)
        {
            var old = Load<Mesh>(path);
            if (old != null) { EditorUtility.CopySerialized(m, old); EditorUtility.SetDirty(old); }
            else AssetDatabase.CreateAsset(m, path);
        }

        static void Set(SerializedObject so, string prop, object value)
        {
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogWarning("[BoneClan] missing property " + prop + " on " + so.targetObject.name); return; }
            switch (value)
            {
                case bool b: p.boolValue = b; break;
                case int i: if (p.propertyType == SerializedPropertyType.Enum) p.intValue = i; else p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case Object o: p.objectReferenceValue = o; break;
            }
        }
    }
}
