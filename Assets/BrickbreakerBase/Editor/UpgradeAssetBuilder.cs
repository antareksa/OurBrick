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

            // Story 002 definitions. PLACEHOLDER playtest values, like everything here.
            UpgradeDefinition explode = LoadOrCreate<UpgradeDefinition>(UpgradeFolder + "/Explode.asset", out bool explodeNew);
            if (explodeNew)
            {
                explode.Id = "explode";
                explode.DisplayName = "Explode";
                explode.Kind = UpgradeKind.Skill;
                explode.Levels = new[]
                {
                    new UpgradeLevelValues { Damage = 2 },
                    new UpgradeLevelValues { Damage = 3 },
                    new UpgradeLevelValues { Damage = 4 },
                    new UpgradeLevelValues { Damage = 5 },
                    new UpgradeLevelValues { Damage = 6 },
                };
                EditorUtility.SetDirty(explode);
            }

            UpgradeDefinition rowBlast = LoadOrCreate<UpgradeDefinition>(UpgradeFolder + "/RowBlast.asset", out bool rowBlastNew);
            if (rowBlastNew)
            {
                rowBlast.Id = "row_blast";
                rowBlast.DisplayName = "Row Blast";
                rowBlast.Kind = UpgradeKind.Skill;
                rowBlast.Levels = new[]
                {
                    new UpgradeLevelValues { Interval = 10, Damage = 2 },
                    new UpgradeLevelValues { Interval = 9, Damage = 3 },
                    new UpgradeLevelValues { Interval = 8, Damage = 4 },
                    new UpgradeLevelValues { Interval = 7, Damage = 5 },
                    new UpgradeLevelValues { Interval = 6, Damage = 6 },
                };
                EditorUtility.SetDirty(rowBlast);
            }

            UpgradeDefinition barrier = LoadOrCreate<UpgradeDefinition>(UpgradeFolder + "/Barrier.asset", out bool barrierNew);
            if (barrierNew)
            {
                barrier.Id = "barrier";
                barrier.DisplayName = "Barrier";
                barrier.Kind = UpgradeKind.Skill;
                barrier.Levels = new[]
                {
                    new UpgradeLevelValues { Interval = 6 },
                    new UpgradeLevelValues { Interval = 5 },
                    new UpgradeLevelValues { Interval = 4 },
                    new UpgradeLevelValues { Interval = 3 },
                    new UpgradeLevelValues { Interval = 2 },
                };
                EditorUtility.SetDirty(barrier);
            }

            UpgradeDefinition vitality = LoadOrCreate<UpgradeDefinition>(UpgradeFolder + "/Vitality.asset", out bool vitalityNew);
            if (vitalityNew)
            {
                vitality.Id = "vitality";
                vitality.DisplayName = "Vitality";
                vitality.Kind = UpgradeKind.Passive;
                vitality.Levels = new[]
                {
                    new UpgradeLevelValues { Amount = 1 },
                    new UpgradeLevelValues { Amount = 2 },
                    new UpgradeLevelValues { Amount = 3 },
                    new UpgradeLevelValues { Amount = 4 },
                    new UpgradeLevelValues { Amount = 5 },
                };
                EditorUtility.SetDirty(vitality);
            }

            // Story 004 evolved skills (one level each). NOT linked into the draft Pool.
            UpgradeDefinition storm = LoadOrCreate<UpgradeDefinition>(UpgradeFolder + "/Storm.asset", out bool stormNew);
            if (stormNew)
            {
                storm.Id = "storm";
                storm.DisplayName = "Storm";
                storm.Kind = UpgradeKind.Skill;
                storm.Levels = new[] { new UpgradeLevelValues { Radius = 3f, DamagePercent = 0.5f } };
                EditorUtility.SetDirty(storm);
            }

            UpgradeDefinition fortress = LoadOrCreate<UpgradeDefinition>(UpgradeFolder + "/Fortress.asset", out bool fortressNew);
            if (fortressNew)
            {
                fortress.Id = "fortress";
                fortress.DisplayName = "Fortress";
                fortress.Kind = UpgradeKind.Skill;
                // Amount = charges, Interval = waves per charge recharge, Jumps = boss knockback rows.
                fortress.Levels = new[] { new UpgradeLevelValues { Amount = 2, Interval = 3, Jumps = 3 } };
                EditorUtility.SetDirty(fortress);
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
            // The Story 002 slots also link when an existing config simply has them empty (it
            // predates them); a slot that is already set is left alone, so tuning survives.
            bool linked = false;
            if (config != null)
            {
                bool all = configNew;
                linked |= Link(config, chain, all || chainNew, ref config.ChainLightning);
                linked |= Link(config, area, all || areaNew, ref config.Area);
                linked |= Link(config, explode, all || explodeNew, ref config.Explode);
                linked |= Link(config, rowBlast, all || rowBlastNew, ref config.RowBlast);
                linked |= Link(config, barrier, all || barrierNew, ref config.Barrier);
                linked |= Link(config, vitality, all || vitalityNew, ref config.Vitality);
                linked |= Link(config, storm, all || stormNew, ref config.Storm, false);
                linked |= Link(config, fortress, all || fortressNew, ref config.Fortress, false);

                // Recipes are added only when no recipe already produces that evolution, so edits survive.
                linked |= AddRecipe(config, chain, 5, area, storm);
                linked |= AddRecipe(config, barrier, 5, vitality, fortress);

                if (linked || configNew)
                {
                    config.Pool.RemoveAll(definition => definition == null);
                    EditorUtility.SetDirty(config);
                }
            }

            if (configNew || linked || chainNew || areaNew || explodeNew || rowBlastNew || barrierNew || vitalityNew || stormNew || fortressNew)
            {
                AssetDatabase.SaveAssets();
            }
            return config;
        }

        // Points a config slot at a definition and adds it to the Pool. Only acts when the
        // definition was just created or the slot is empty. Returns true if it changed anything.
        private static bool Link(RunUpgradeConfig config, UpgradeDefinition definition, bool justCreated, ref UpgradeDefinition slot, bool addToPool = true)
        {
            if (definition == null || !(justCreated || slot == null)) return false;

            slot = definition;
            if (addToPool && !config.Pool.Contains(definition)) config.Pool.Add(definition);
            return true;
        }

        // Adds a recipe unless the config already has one producing the same evolved definition.
        private static bool AddRecipe(RunUpgradeConfig config, UpgradeDefinition skill, int level, UpgradeDefinition passive, UpgradeDefinition evolved)
        {
            if (skill == null || passive == null || evolved == null) return false;

            foreach (EvolutionRecipe recipe in config.Evolutions)
            {
                if (recipe != null && recipe.Evolved == evolved) return false;
            }

            config.Evolutions.Add(new EvolutionRecipe { Skill = skill, RequiredSkillLevel = level, Passive = passive, Evolved = evolved });
            return true;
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
