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

        /// <summary>Skill: a killed brick damages its neighbours (Story 002). Area adds diagonals.</summary>
        public UpgradeDefinition Explode;

        /// <summary>Skill: every Nth ball hit damages the whole row (Story 002). Area adds adjacent rows.</summary>
        public UpgradeDefinition RowBlast;

        /// <summary>Skill: absorbs one normal-brick breach, then recharges (Story 002).</summary>
        public UpgradeDefinition Barrier;

        /// <summary>Passive: raises max HP (Story 002).</summary>
        public UpgradeDefinition Vitality;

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

        /// <summary>
        /// When true, Explode, Row Blast, Barrier and Vitality each write one console line per
        /// trigger. Only takes effect in the editor and development builds; release builds never log.
        /// </summary>
        public bool LogUpgradeEffects = true;

        [Header("Story 002 upgrade feedback (placeholder playtest values)")]
        /// <summary>Sorting order of upgrade flashes and the Barrier line; above bricks (1) and their text (2).</summary>
        public int UpgradeVfxSortingOrder = 6;

        /// <summary>Explode: colour of the flash over the exploding brick; alpha fades to 0.</summary>
        public Color ExplodeFlashColor = new Color(1f, 0.55f, 0.1f, 0.85f);

        /// <summary>Explode: seconds the flash over the exploding brick lasts.</summary>
        public float ExplodeFlashDuration = 0.25f;

        /// <summary>Explode: flash size in grid cells at the start, growing to ExplodeFlashEndScale.</summary>
        public float ExplodeFlashStartScale = 1f;

        /// <summary>Explode: flash size in grid cells when it has fully faded.</summary>
        public float ExplodeFlashEndScale = 1.5f;

        /// <summary>Explode: colour of the brief flash on each neighbour hit.</summary>
        public Color ExplodeHitFlashColor = new Color(1f, 0.65f, 0.2f, 0.6f);

        /// <summary>Explode: seconds each neighbour flash lasts.</summary>
        public float ExplodeHitFlashDuration = 0.15f;

        /// <summary>Explode: neighbour flash size in grid cells (does not grow).</summary>
        public float ExplodeHitFlashScale = 0.9f;

        /// <summary>Row Blast: colour of the bar across a blasted row.</summary>
        public Color RowBlastBarColor = new Color(1f, 0.92f, 0.2f, 0.7f);

        /// <summary>Row Blast: seconds a bar lasts.</summary>
        public float RowBlastBarDuration = 0.2f;

        /// <summary>Row Blast: bar height as a fraction of a grid cell; it spans the full grid width.</summary>
        public float RowBlastBarHeight = 0.4f;

        /// <summary>Barrier: colour of the line along the breach line while charged.</summary>
        public Color BarrierLineColor = new Color(0.3f, 0.65f, 1f, 0.9f);

        /// <summary>Barrier: line thickness as a fraction of a grid cell.</summary>
        public float BarrierLineThickness = 0.12f;

        /// <summary>Barrier: colour of the flash when it absorbs a breach; fades to 0 then the line is gone.</summary>
        public Color BarrierFlashColor = new Color(0.8f, 0.95f, 1f, 1f);

        /// <summary>Barrier: seconds the absorb flash lasts.</summary>
        public float BarrierFlashDuration = 0.4f;

        /// <summary>Barrier: absorb flash thickness as a fraction of a grid cell (thicker than the line so it reads as a burst).</summary>
        public float BarrierFlashThickness = 0.35f;

        /// <summary>Vitality: scale a new HP pip pops in at, easing back to 1.</summary>
        public float VitalityPipPopScale = 1.5f;

        /// <summary>Vitality: seconds the new pip's pop and green flash last.</summary>
        public float VitalityPipPopDuration = 0.35f;

        /// <summary>Vitality: colour the new pip flashes, fading to the normal filled colour.</summary>
        public Color VitalityPipFlashColor = new Color(0.3f, 1f, 0.4f, 1f);

        /// <summary>XP needed at the given 1-based level to reach the next one; int.MaxValue (no level-ups) when no thresholds are set.</summary>
        public int GetXpToNextLevel(int level)
        {
            if (XpToNextLevel == null || XpToNextLevel.Length == 0) return int.MaxValue;

            int index = Mathf.Clamp(level - 1, 0, XpToNextLevel.Length - 1);
            return Mathf.Max(1, XpToNextLevel[index]);
        }
    }
}
