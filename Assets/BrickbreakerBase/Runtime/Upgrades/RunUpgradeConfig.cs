using System.Collections.Generic;
using UnityEngine;

namespace BrickbreakerBase
{
    /// <summary>
    /// XP, level-up and slot tuning for run upgrades. Implements design/run-upgrades.md
    /// ("How upgrades are earned"). Every number here is a playtest value, not a decision.
    /// </summary>
    [CreateAssetMenu(menuName = "Brickbreaker Base/Run Upgrade Config", fileName = "RunUpgradeConfig")]
    public class RunUpgradeConfig : ScriptableObject
    {
        /// <summary>XP gained for each brick destroyed.</summary>
        public int XpPerBrick = 1;

        /// <summary>XP to go from level N to N+1 (index 0 = level 1 to 2). The last entry repeats past the end.</summary>
        public int[] XpToNextLevel = { 8, 12, 16, 20, 24 };

        public int MaxSkills = 4;
        public int MaxPassives = 3;

        /// <summary>How many options a draft offers.</summary>
        public int OfferCount = 3;

        /// <summary>Every upgrade that can be drafted.</summary>
        public List<UpgradeDefinition> Pool = new List<UpgradeDefinition>();

        /// <summary>The skill the Chain Lightning hit effect reads its values from.</summary>
        public UpgradeDefinition ChainLightning;

        /// <summary>The passive that widens Chain Lightning's reach.</summary>
        public UpgradeDefinition Area;

        [Header("Chain Lightning feedback (placeholder playtest values)")]
        /// <summary>Seconds each arc line stays visible before it has fully faded.</summary>
        public float LightningLineDuration = 0.25f;

        /// <summary>World-unit width of an arc line.</summary>
        public float LightningLineWidth = 0.12f;

        /// <summary>Colour of an arc line at full strength; its alpha fades to 0 over the duration.</summary>
        public Color LightningLineColor = new Color(0.4f, 0.9f, 1f, 1f);

        /// <summary>Sorting order of arc lines; must be above the bricks and their text.</summary>
        public int LightningLineSortingOrder = 6;

        /// <summary>
        /// When true, each Chain Lightning trigger writes one summary line to the console. Only takes
        /// effect in the editor and development builds; release builds never log.
        /// </summary>
        public bool LogChainLightning = true;

        /// <summary>XP needed at the given 1-based level to reach the next one; int.MaxValue (no level-ups) when no thresholds are set.</summary>
        public int GetXpToNextLevel(int level)
        {
            if (XpToNextLevel == null || XpToNextLevel.Length == 0) return int.MaxValue;

            int index = Mathf.Clamp(level - 1, 0, XpToNextLevel.Length - 1);
            return Mathf.Max(1, XpToNextLevel[index]);
        }
    }
}
