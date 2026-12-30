using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BoneClan.EditorTools
{
    public static partial class Builder
    {
        [MenuItem("BoneClan/Build Everything", priority = 0)]
        public static void BuildEverything()
        {
            if (!System.IO.Directory.Exists("Assets/TextMesh Pro")) { ImportTextEssentials(); Debug.LogWarning("[BoneClan] text package is being imported: run Build Everything once more when it is finished"); return; }
            SetupProject(); SetupImports(); PhoneTextures(); BuildMaterials(); BuildData(); BuildAnimators(); BuildPrefabs(); BuildArena();
        }
        /// TextMesh Pro needs its own small resource package once per project.
        static void ImportTextEssentials() => AssetDatabase.ImportPackage(System.IO.Directory.GetDirectories("Library/PackageCache", "com.unity.ugui@*").First() + "/Package Resources/TMP Essential Resources.unitypackage", false);
    }
}
