using System;
using UnityEngine;

namespace BrickbreakerBase
{
    /// <summary>Which slot pool an upgrade uses (4 skills, 3 passives per run).</summary>
    public enum UpgradeKind
    {
        Skill,
        Passive,
    }

    /// <summary>
    /// One level's tuning numbers. Which fields matter depends on the upgrade: Chain Lightning
    /// uses Jumps, DamagePercent and Radius (arc count, damage fraction of the ball's hit, arc reach
    /// in world units); Area uses Jumps and Radius as BONUSES added to Chain Lightning's, and reads
    /// its Jumps again for the new skills (Explode: Jumps >= 1 adds diagonals; Row Blast: Jumps =
    /// extra rows on each side). Explode, Row Blast, Barrier and Vitality use Damage, Interval and
    /// Amount (Story 002); unused fields stay 0. Evolutions (Story 004, one level each): Storm uses
    /// Radius and DamagePercent (Area's Radius is added); Fortress uses Amount = charges,
    /// Interval = waves to recharge ONE charge, Jumps = rows a saved boss is knocked back.
    /// </summary>
    [Serializable]
    public struct UpgradeLevelValues
    {
        /// <summary>Arc jump count (Chain Lightning) or extra jumps (Area).</summary>
        public int Jumps;

        /// <summary>Fraction of the ball's hit damage dealt by the effect (0.5 = 50%).</summary>
        public float DamagePercent;

        /// <summary>Reach in world units (Chain Lightning) or extra reach (Area).</summary>
        public float Radius;

        /// <summary>Flat damage per brick hit by the effect (Explode, Row Blast).</summary>
        public int Damage;

        /// <summary>Row Blast: ball hits between blasts. Barrier: waves to recharge after absorbing a breach.</summary>
        public int Interval;

        /// <summary>Vitality: total max-HP bonus at this level (cumulative, so +1 per level = 1,2,3...).</summary>
        public int Amount;
    }

    /// <summary>
    /// Data for one run upgrade. Implements design/run-upgrades.md ("Skills", "Passives").
    /// The number of entries in Levels is the level cap (design: 5).
    /// </summary>
    [CreateAssetMenu(menuName = "Brickbreaker Base/Upgrade Definition", fileName = "Upgrade")]
    public class UpgradeDefinition : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public UpgradeKind Kind;

        /// <summary>Index 0 = level 1.</summary>
        public UpgradeLevelValues[] Levels = new UpgradeLevelValues[0];

        /// <summary>Highest level this upgrade can reach.</summary>
        public int MaxLevel => Levels.Length;

        /// <summary>Values for a 1-based level, or default when level is 0 (not owned).</summary>
        public UpgradeLevelValues GetValues(int level)
        {
            return level <= 0 ? default : Levels[Mathf.Min(level, Levels.Length) - 1];
        }
    }
}
