using System;

namespace BrickbreakerBase
{
    /// <summary>
    /// One evolution as data (design/run-upgrades.md, "Evolutions"): a skill at RequiredSkillLevel
    /// plus an owned passive (any level) becomes the Evolved definition. Lives in
    /// RunUpgradeConfig.Evolutions, so later evolutions are new entries, not new code paths.
    /// The Evolved definition is NOT in the draft Pool.
    /// </summary>
    [Serializable]
    public class EvolutionRecipe
    {
        public UpgradeDefinition Skill;

        /// <summary>Skill level needed to evolve (design: 5).</summary>
        public int RequiredSkillLevel = 5;

        public UpgradeDefinition Passive;
        public UpgradeDefinition Evolved;
    }

    /// <summary>DEBUG: one upgrade granted at run start by RunUpgradeConfig.DebugStartLoadout.</summary>
    [Serializable]
    public class DebugLoadoutEntry
    {
        public UpgradeDefinition Upgrade;
        public int Level = 1;
    }
}
