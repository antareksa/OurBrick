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

        [Header("Story 003 boss brick (placeholder playtest values)")]
        /// <summary>A boss spawns every Nth wave by the HUD count (10 = HUD waves 10, 20, 30; 0-indexed 9, 19, 29).</summary>
        public int BossWaveInterval = 10;

        /// <summary>Boss HP = that wave's base HP x this. Placeholder: about 5 volleys to kill at wave 10.</summary>
        public float BossHpMultiplier = 4f;

        /// <summary>Regenerating: fraction of max HP the boss heals at each wave advance (0.1 = 10%), at least 1 HP.</summary>
        [Range(0f, 1f)] public float BossRegenPercent = 0.1f;

        /// <summary>The boss is flagged as in danger when it is within this many descends of the bottom row (normal bricks: 1).</summary>
        public int BossDangerLeadWaves = 2;

        /// <summary>Chest: coins added to the player's coins when the boss's chest opens.</summary>
        public int ChestCoinBonus = 150;

        /// <summary>Chest: seconds the reveal flash plays before the free draft opens.</summary>
        public float ChestRevealDuration = 0.6f;

        /// <summary>Boss look: brick scale relative to a normal brick (1.1 x 0.9 = fills the cell).</summary>
        public float BossScale = 1.1f;

        /// <summary>Boss look: brick colour (replaces the HP-tier colour).</summary>
        public Color BossColor = new Color(0.45f, 0.1f, 0.55f, 1f);

        /// <summary>Boss look: colour of the outline frame behind the brick.</summary>
        public Color BossOutlineColor = new Color(1f, 0.84f, 0.1f, 1f);

        /// <summary>Boss look: outline frame size relative to the brick (1.2 = a thin border).</summary>
        public float BossOutlineScale = 1.2f;

        /// <summary>Boss look: marker text shown on the brick.</summary>
        public string BossLabel = "BOSS";

        /// <summary>Boss look: marker text colour.</summary>
        public Color BossLabelColor = new Color(1f, 0.84f, 0.1f, 1f);

        /// <summary>Regenerating feedback: colour of the flash over the boss when it heals.</summary>
        public Color BossHealFlashColor = new Color(0.3f, 1f, 0.4f, 0.8f);

        /// <summary>Regenerating feedback: seconds the heal flash lasts.</summary>
        public float BossHealFlashDuration = 0.5f;

        /// <summary>Chest feedback: colour of the gold flash at the boss's position.</summary>
        public Color ChestFlashColor = new Color(1f, 0.85f, 0.2f, 0.9f);

        /// <summary>Chest feedback: seconds the chest flash lasts.</summary>
        public float ChestFlashDuration = 0.6f;

        /// <summary>Chest feedback: flash size in grid cells at the start, growing to ChestFlashEndScale.</summary>
        public float ChestFlashStartScale = 1f;

        /// <summary>Chest feedback: flash size in grid cells when fully faded.</summary>
        public float ChestFlashEndScale = 3f;

        /// <summary>When true, boss spawn, regeneration, danger, breach and chest write console lines (editor / development builds only).</summary>
        public bool LogBossEvents = true;

        /// <summary>
        /// DEBUG / TESTING AID, not a design value. 0 = off. A HUD wave number (e.g. 2) that also
        /// spawns a boss, on top of the normal cadence, so bosses can be tested without reaching
        /// wave 10. Ignored in release builds.
        /// </summary>
        public int DebugForceBossWave = 0;

        [Header("Story 004 evolutions (placeholder playtest values)")]
        /// <summary>Evolution recipes: skill at level + owned passive -> evolved definition. Evolved definitions are not in Pool.</summary>
        public List<EvolutionRecipe> Evolutions = new List<EvolutionRecipe>();

        /// <summary>Evolved Chain Lightning: arcs to every brick in a wide radius. Values on its definition (Radius, DamagePercent).</summary>
        public UpgradeDefinition Storm;

        /// <summary>Evolved Barrier: charges, faster recharge, saves from a boss breach. Values on its definition (Amount, Interval, Jumps).</summary>
        public UpgradeDefinition Fortress;

        /// <summary>Storm: max arc lines visible at once PER BALL (extra arcs still deal damage, they just aren't drawn).</summary>
        public int StormMaxLines = 12;

        /// <summary>Storm: world-unit width of an arc line.</summary>
        public float StormLineWidth = 0.09f;

        /// <summary>Storm: arc colour at full strength.</summary>
        public Color StormLineColor = new Color(0.75f, 0.5f, 1f, 1f);

        /// <summary>Fortress: colour of each charge line along the breach line.</summary>
        public Color FortressLineColor = new Color(1f, 0.85f, 0.3f, 0.95f);

        /// <summary>Fortress: charge line thickness as a fraction of a grid cell (thicker than Barrier).</summary>
        public float FortressLineThickness = 0.2f;

        /// <summary>Fortress: vertical gap between stacked charge lines, as a fraction of a grid cell.</summary>
        public float FortressLineSpacing = 0.3f;

        /// <summary>Fortress: colour of the flash when it saves the player from a boss.</summary>
        public Color FortressSaveFlashColor = new Color(1f, 0.95f, 0.5f, 1f);

        /// <summary>Fortress: seconds the boss-save flash lasts.</summary>
        public float FortressSaveFlashDuration = 0.7f;

        /// <summary>Fortress: boss-save flash size in grid cells at the start, growing to the end scale.</summary>
        public float FortressSaveFlashStartScale = 1f;

        /// <summary>Fortress: boss-save flash size in grid cells when fully faded.</summary>
        public float FortressSaveFlashEndScale = 4f;

        /// <summary>Evolution flash: colour of the bright flash over the grid when a skill evolves.</summary>
        public Color EvolveFlashColor = new Color(1f, 1f, 1f, 0.85f);

        /// <summary>Evolution flash: seconds it lasts.</summary>
        public float EvolveFlashDuration = 0.8f;

        /// <summary>When true, [Evolve] and [Fortress] write console lines (editor / development builds only).</summary>
        public bool LogEvolutions = true;

        /// <summary>When true, every Storm trigger (each ball hit) writes a [Storm] line. Off by default: it is per hit (editor / development builds only).</summary>
        public bool LogStormHits = false;

        [Header("Story 005 meta-progression unlocks (placeholder playtest values)")]
        /// <summary>Explode stays out of the draft until the player has reached this HUD wave in any run.</summary>
        public int ExplodeUnlockWave = 20;

        /// <summary>Barrier stays out of the draft until the player has killed this many bosses in total, across runs.</summary>
        public int BarrierUnlockBossKills = 1;

        [Header("Story 006 upgrade UI (placeholder playtest values)")]
        /// <summary>UI accent colour for skills (draft card stripe, HUD slot tint).</summary>
        public Color UiSkillColor = new Color(0.35f, 0.6f, 1f, 1f);

        /// <summary>UI accent colour for passives.</summary>
        public Color UiPassiveColor = new Color(0.4f, 0.85f, 0.5f, 1f);

        /// <summary>UI accent colour for evolved skills and evolution draft cards.</summary>
        public Color UiEvolutionColor = new Color(1f, 0.84f, 0.1f, 1f);

        /// <summary>Kind tag shown on a skill card.</summary>
        public string SkillLabel = "SKILL";

        /// <summary>Kind tag shown on a passive card.</summary>
        public string PassiveLabel = "PASSIVE";

        /// <summary>Kind tag shown on an evolution card.</summary>
        public string EvolutionLabel = "EVOLUTION";

        /// <summary>Draft screen title for a level-up or free draft.</summary>
        public string DraftTitle = "LEVEL UP - PICK ONE";

        /// <summary>Draft screen title when the options are evolutions (boss chest).</summary>
        public string EvolutionDraftTitle = "EVOLUTION - PICK ONE";

        /// <summary>Level line of a card for an upgrade the player does not own yet. {0} = the level it starts at.</summary>
        public string DraftNewLevelFormat = "NEW  Lv {0}";

        /// <summary>Level line of a card for an owned upgrade. {0} = current level, {1} = next level.</summary>
        public string DraftLevelFormat = "Lv {0} > {1}";

        /// <summary>HUD XP bar level label. {0} = character level.</summary>
        public string XpLevelFormat = "LV {0}";

        /// <summary>HUD XP bar progress label. {0} = XP into this level, {1} = XP needed for the next.</summary>
        public string XpProgressFormat = "{0} / {1}";

        /// <summary>HUD XP bar fill colour.</summary>
        public Color XpBarFillColor = new Color(0.35f, 0.8f, 1f, 1f);

        /// <summary>HUD XP bar background colour.</summary>
        public Color XpBarBackColor = new Color(0.15f, 0.17f, 0.22f, 0.9f);

        /// <summary>HUD slot level label. {0} = level.</summary>
        public string SlotLevelFormat = "Lv {0}";

        /// <summary>HUD slot level label at the upgrade's max level.</summary>
        public string SlotMaxLabel = "MAX";

        /// <summary>HUD label of a slot with nothing in it.</summary>
        public string EmptySlotLabel = "-";

        /// <summary>HUD colour of an empty slot.</summary>
        public Color EmptySlotColor = new Color(0.2f, 0.22f, 0.28f, 0.6f);

        /// <summary>Boss warning shown while a boss is within BossDangerLeadWaves of the bottom. {0} = waves left (2 or more).</summary>
        public string BossWarningText = "BOSS REACHES THE BOTTOM IN {0} WAVES";

        /// <summary>Boss warning when the boss will breach on the very next wave.</summary>
        public string BossWarningNextText = "BOSS REACHES THE BOTTOM NEXT WAVE";

        /// <summary>Boss warning text colour.</summary>
        public Color BossWarningColor = new Color(1f, 0.35f, 0.3f, 1f);

        /// <summary>Chest banner when the chest queued an evolution draft. {0} = coin bonus.</summary>
        public string ChestEvolutionText = "BOSS CHEST: EVOLUTION + {0} COINS";

        /// <summary>Chest banner when the chest gave a free draft. {0} = coin bonus.</summary>
        public string ChestFreeDraftText = "BOSS CHEST: FREE UPGRADE + {0} COINS";

        /// <summary>Banner line after a skill evolved. {0} = old name, {1} = new name.</summary>
        public string EvolvedText = "EVOLVED: {0} > {1}";

        /// <summary>Chest / evolution banner text colour.</summary>
        public Color ChestBannerColor = new Color(1f, 0.84f, 0.1f, 1f);

        /// <summary>Seconds the chest / evolution banner stays up. Does not count down while a draft is open.</summary>
        public float ChestBannerSeconds = 3f;

        /// <summary>Game over line for the saved best score. {0} = score.</summary>
        public string BestScoreText = "Best score: {0}";

        /// <summary>Game over line for the saved best wave. {0} = HUD wave.</summary>
        public string BestWaveText = "Best wave: {0}";

        /// <summary>Game over message for an unlock earned this run. {0} = upgrade name(s), comma separated.</summary>
        public string NewUnlockText = "NEW UNLOCK: {0}";

        [Header("DEBUG: start loadout (editor / development builds only)")]
        /// <summary>
        /// DEBUG / TESTING AID. When true, every run (each Play / restart) starts with the upgrades in
        /// DebugStartLoadout, so an evolution can be tested fast with DebugForceBossWave. Ignored in release builds.
        /// </summary>
        public bool DebugGrantStartLoadout = false;

        /// <summary>DEBUG: upgrades granted at run start (level is clamped to the upgrade's max level). Only used when DebugGrantStartLoadout is on.</summary>
        public List<DebugLoadoutEntry> DebugStartLoadout = new List<DebugLoadoutEntry>();

        /// <summary>XP needed at the given 1-based level to reach the next one; int.MaxValue (no level-ups) when no thresholds are set.</summary>
        public int GetXpToNextLevel(int level)
        {
            if (XpToNextLevel == null || XpToNextLevel.Length == 0) return int.MaxValue;

            int index = Mathf.Clamp(level - 1, 0, XpToNextLevel.Length - 1);
            return Mathf.Max(1, XpToNextLevel[index]);
        }
    }
}
