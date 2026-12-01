using UnityEditor;
using UnityEngine;

namespace BrickbreakerBase.EditorTools
{
    // Creates Resources/PowerConfig with the design's numbers if it does not exist yet. An
    // existing asset is left alone so tuning is not overwritten.
    public static class PowerAssetBuilder
    {
        private const string Folder = "Assets/BrickbreakerBase/Resources";
        private const string AssetPath = Folder + "/PowerConfig.asset";

        public static PowerConfig EnsureAsset()
        {
            PowerConfig config = AssetDatabase.LoadAssetAtPath<PowerConfig>(AssetPath);
            if (config != null) return config;

            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/BrickbreakerBase", "Resources");

            config = ScriptableObject.CreateInstance<PowerConfig>();
            AssetDatabase.CreateAsset(config, AssetPath);
            AssetDatabase.SaveAssets();
            return config;
        }
    }
}
