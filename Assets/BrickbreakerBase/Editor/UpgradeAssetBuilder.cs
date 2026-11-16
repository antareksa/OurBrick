using System.IO;
using UnityEditor;
using UnityEngine;

namespace BrickbreakerBase.EditorTools
{
    // Creates the run-upgrade ScriptableObject assets if they are missing, so the game works
    // after "GameObject > Brickbreaker Base > Game". Existing assets are never overwritten, so
    // tuning edits survive. Every number below is a PLACEHOLDER for playtest tuning
    // (design/run-upgrades.md: "All numbers are tuning values for playtest, not decisions").
    public static class UpgradeAssetBuilder
    {
        public const string ConfigPath = "Assets/BrickbreakerBase/Resources/RunUpgradeConfig.asset";
        private const string UpgradeFolder = "Assets/BrickbreakerBase/Upgrades";

        // Creates anything missing and returns the config (null if the asset database is busy, or
        // the config exists on disk but isn't imported yet).
        public static RunUpgradeConfig EnsureAssets()
        {
            // Mid-import or mid-compile the database can't be trusted to report what exists.
            if (EditorApplication.isUpdating || EditorApplication.isCompiling)
            {
                EditorApplication.delayCall += () => EnsureAssets();
                return null;
            }

            EnsureFolder("Assets/BrickbreakerBase/Resources");
            EnsureFolder(UpgradeFolder);

            UpgradeDefinition chain = LoadOrCreate<UpgradeDefinition>(UpgradeFolder + "/ChainLightning.asset", out bool chainNew);
            if (chainNew)
            {
                chain.Id = "chain_lightning";
                chain.DisplayName = "Chain Lightning";
                chain.Kind = UpgradeKind.Skill;
                chain.Levels = new[]
                {
                    Level(1, 0.5f, 1.5f),
                    Level(1, 0.6f, 1.5f),
                    Level(2, 0.6f, 1.5f),
                    Level(2, 0.7f, 1.5f),
                    Level(3, 0.8f, 1.5f),
                };
                EditorUtility.SetDirty(chain);
            }

            UpgradeDefinition area = LoadOrCreate<UpgradeDefinition>(UpgradeFolder + "/Area.asset", out bool areaNew);
            if (areaNew)
            {
                area.Id = "area";
                area.DisplayName = "Area";
                area.Kind = UpgradeKind.Passive;
                area.Levels = new[]
                {
                    Level(0, 0f, 0.4f),
                    Level(0, 0f, 0.8f),
                    Level(1, 0f, 1.2f),
                    Level(1, 0f, 1.6f),
                    Level(1, 0f, 2.0f),
                };
                EditorUtility.SetDirty(area);
            }

            RunUpgradeConfig config = LoadOrCreate<RunUpgradeConfig>(ConfigPath, out bool configNew);
            if (configNew)
            {
                config.XpPerBrick = 1;
                config.XpToNextLevel = new[] { 8, 12, 16, 20, 24 };
                config.MaxSkills = 4;
                config.MaxPassives = 3;
                config.OfferCount = 3;
            }

            // A definition that was just (re)created must be re-linked into an existing config.
            if (config != null && (configNew || chainNew || areaNew))
            {
                if (chain != null)
                {
                    config.ChainLightning = chain;
                    if (!config.Pool.Contains(chain)) config.Pool.Add(chain);
                }

                if (area != null)
                {
                    config.Area = area;
                    if (!config.Pool.Contains(area)) config.Pool.Add(area);
                }

                config.Pool.RemoveAll(definition => definition == null);
                EditorUtility.SetDirty(config);
            }

            if (configNew || chainNew || areaNew) AssetDatabase.SaveAssets();
            return config;
        }

        private static UpgradeLevelValues Level(int jumps, float damagePercent, float radius)
        {
            return new UpgradeLevelValues { Jumps = jumps, DamagePercent = damagePercent, Radius = radius };
        }

        // Returns null (and creates nothing) when the file is on disk but not imported yet --
        // creating it then would overwrite the tuned asset and change its GUID.
        private static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            created = false;

            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            string fullPath = Path.Combine(Path.GetDirectoryName(Application.dataPath), path);
            if (File.Exists(fullPath))
            {
                Debug.LogWarning("[Brickbreaker Base] " + path + " exists but isn't imported yet; leaving it alone. " +
                    "Run Tools > Brickbreaker Base > Run Setup once the import finishes.");
                return null;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            created = true;
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            // On disk but not imported yet: CreateFolder would make a "Name 1" duplicate.
            if (Directory.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), path))) return;

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
