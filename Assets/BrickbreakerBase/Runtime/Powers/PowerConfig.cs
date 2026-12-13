using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrickbreakerBase
{
    /// <summary>Rarity of one draft card. The order matches the value columns of the design table.</summary>
    public enum Rarity { Normal, Uncommon, Rare, Epic }

    /// <summary>A power family. Every family except General is capped at PowerConfig.MaxPowerLevel.</summary>
    public enum PowerFamily { General, Vampirism, PhantomReflection, PhantomAftershock, Lightning, Explosion, Piercing, Execution }

    /// <summary>One draft option from the design's "List of Powers".</summary>
    public enum PowerId
    {
        MoreBalls, MaxHealth, XpGain, Luck,
        Vampirism,
        Reflection, Aftershock,
        ChainLightning, Surge, Propagation, Overcharge,
        Explosion, Reach, Volatility, Potency,
        Lancer, Reinforcements, Momentum,
        Executor, March, Lethality,
    }

    [Serializable]
    public class PowerDefinition
    {
        public PowerId Id;
        public PowerFamily Family;
        public string Name;
        /// <summary>Card text; {0} is the value for the card's rarity.</summary>
        public string Description;
        /// <summary>Value per rarity (Normal, Uncommon, Rare, Epic). 0 = not offered at that rarity.</summary>
        public float[] Values;

        public PowerDefinition(PowerId id, PowerFamily family, string name, string description, float normal, float uncommon, float rare, float epic)
        {
            Id = id;
            Family = family;
            Name = name;
            Description = description;
            Values = new[] { normal, uncommon, rare, epic };
        }

        public float GetValue(Rarity rarity) => Values[(int)rarity];
    }

    /// <summary>
    /// Every tunable number of the level-up design, loaded from Resources/PowerConfig. Source:
    /// design/levelup-roguelike.md. Fields marked PLACEHOLDER are numbers the design does not give.
    /// </summary>
    [CreateAssetMenu(menuName = "Brickbreaker Base/Power Config", fileName = "PowerConfig")]
    public class PowerConfig : ScriptableObject
    {
        [Header("Run (PLACEHOLDER)")]
        public int StartingHealth = 100;
        public int StartingBalls = 1;
        public int BallDamage = 1;

        [Header("Progression (design: Phantom Balls & Progression Balancing)")]
        public float XpPerBrick = 1f;
        /// <summary>XP(L) = round(XpBase + L ^ XpExponent): the XP needed to go from level L-1 to L.</summary>
        public float XpBase = 3f;
        public float XpExponent = 1.3f;
        /// <summary>Brick HP(n) = round(1 + HpGrowth * (n - 1) ^ HpExponent), n = HUD wave number.</summary>
        public float BrickHpGrowth = 0.25f;
        public float BrickHpExponent = 1.75f;

        [Header("Draft")]
        public int OfferCount = 3;
        public int MaxPowerLevel = 10;
        /// <summary>PLACEHOLDER: rarity weights at 0 Luck (Normal, Uncommon, Rare, Epic).</summary>
        public float[] RarityAtZeroLuck = { 60f, 28f, 10f, 2f };
        /// <summary>Design: rarity chances at max Luck.</summary>
        public float[] RarityAtMaxLuck = { 20f, 35f, 28f, 17f };
        public float MaxLuck = 100f;

        [Header("Power spawn rule (design: General : Upgrade : New)")]
        public float GeneralOfferWeight = 25f;
        public float UpgradeOfferWeight = 45f;
        public float NewOfferWeight = 30f;

        [Header("Chain Lightning (design)")]
        public int ChainHitsRequired = 12;
        public int ChainStrikes = 3;
        public int ChainDamage = 5;
        public int ChainMinHits = 3;

        [Header("Explosion (design)")]
        public float ExplosionChance = 33f;
        public int ExplosionDamage = 5;
        public int ExplosionRange = 1;
        public int ExplosionMaxRange = 3;

        [Header("Lancer and Executor (design)")]
        public int LancerBalls = 2;
        public int LancerPierce = 2;
        public int ExecutorBalls = 1;
        public int ExecutorBonus = 3;

        [Header("Phantom balls (PLACEHOLDER: frame-rate safety, not a design rule)")]
        public int MaxPhantomsAlive = 150;
        [Tooltip("Random phantom directions stay at least this many degrees away from horizontal.")]
        public float PhantomMinAngle = 15f;

        [Header("Balloon Balls (design; balance later)")]
        [Tooltip("HUD wave with a guaranteed balloon. Earlier waves never get one.")]
        public int BalloonGuaranteedWave = 3;
        public float BalloonBaseChance = 30f;
        [Tooltip("Added to the chance every wave without a balloon; reset when one spawns.")]
        public float BalloonChanceIncrement = 5f;
        public float BalloonScale = 0.8f;
        public Color BalloonColor = new Color(1f, 0.55f, 0.75f, 1f);

        [Header("Health Balloon (design; balance later)")]
        public float HealthBalloonBaseChance = 15f;
        public float HealthBalloonChanceIncrement = 5f;
        public int HealthBalloonHeal = 15;
        public Color HealthBalloonColor = new Color(0.25f, 0.8f, 0.35f, 1f);

        [Header("Boss")]
        /// <summary>Design: a boss after 15 waves. PLACEHOLDER: it repeats every 15.</summary>
        public int BossWaveInterval = 15;
        /// <summary>PLACEHOLDER: boss HP = the wave's normal brick HP x this.</summary>
        public float BossHpMultiplier = 7f;
        /// <summary>XP for killing a boss = XP needed for the next level x this (so always at least one level).</summary>
        public float BossXpMultiplier = 1.5f;
        public int BossDangerLeadWaves = 2;
        public float BossScale = 1.1f;
        public Color BossColor = new Color(0.45f, 0.1f, 0.55f, 1f);
        public Color BossOutlineColor = new Color(1f, 0.84f, 0.1f, 1f);
        public float BossOutlineScale = 1.2f;
        public Color BossLabelColor = new Color(1f, 0.84f, 0.1f, 1f);
        public string BossLabel = "BOSS";

        [Header("Boss rewards (design/levelup-roguelike.md, Boss Rules)")]
        /// <summary>Killing a boss drops a Power chest; a ball hitting it upgrades one owned power.</summary>
        public float BossChestScale = 0.9f;
        public Color BossChestColor = new Color(1f, 0.84f, 0.1f, 1f);
        /// <summary>The chest never grants a card below this rarity.</summary>
        public Rarity BossChestMinRarity = Rarity.Uncommon;
        public string BossChestText = "POWER CHEST\n{0}\n({1})";
        public string BossWarningText = "BOSS REACHES YOU IN {0} WAVES";
        public string BossWarningNextText = "BOSS HITS YOU NEXT WAVE";
        public Color BossWarningColor = new Color(1f, 0.35f, 0.3f, 1f);

        [Header("Feedback")]
        public Color LightningColor = new Color(0.4f, 0.9f, 1f, 1f);
        public Color ExplosionColor = new Color(1f, 0.55f, 0.1f, 0.85f);
        public Color PhantomBallColor = new Color(0.7f, 0.8f, 1f, 0.45f);
        public Color LancerBallColor = new Color(0.3f, 1f, 0.8f, 1f);
        public Color ExecutorBallColor = new Color(1f, 0.35f, 0.3f, 1f);
        public Color[] RarityColors =
        {
            new Color(0.75f, 0.78f, 0.82f, 1f), new Color(0.35f, 0.85f, 0.45f, 1f),
            new Color(0.35f, 0.6f, 1f, 1f), new Color(0.8f, 0.45f, 1f, 1f),
        };

        [Header("DEBUG (editor / development builds only)")]
        public int DebugForceBossWave = 0;
        public List<PowerId> DebugStartPowers = new List<PowerId>();

        [Header("Powers (design table)")]
        public List<PowerDefinition> Powers = CreateDefaultPowers();

        public PowerDefinition Get(PowerId id) => Powers.Find(p => p.Id == id);

        /// <summary>XP needed to go from the given level (the player starts at 0) to the next: XP(level + 1).</summary>
        public float GetXpToNextLevel(int level) =>
            Mathf.Max(1, Mathf.FloorToInt(XpBase + Mathf.Pow(level + 1, XpExponent) + 0.5f));

        /// <summary>Brick HP for a 0-indexed wave (the HUD shows wave + 1, so n - 1 = wave).</summary>
        public int GetBrickHp(int wave) =>
            Mathf.Max(1, Mathf.FloorToInt(1f + BrickHpGrowth * Mathf.Pow(Mathf.Max(0, wave), BrickHpExponent) + 0.5f));

        private static List<PowerDefinition> CreateDefaultPowers()
        {
            const PowerFamily G = PowerFamily.General, V = PowerFamily.Vampirism, L = PowerFamily.Lightning,
                E = PowerFamily.Explosion, P = PowerFamily.Piercing, X = PowerFamily.Execution;

            return new List<PowerDefinition>
            {
                new PowerDefinition(PowerId.MoreBalls, G, "More Balls", "+{0} balls", 2, 3, 4, 5),
                new PowerDefinition(PowerId.MaxHealth, G, "Max Health", "Max health +{0}", 10, 20, 30, 40),
                new PowerDefinition(PowerId.XpGain, G, "XP Gain", "XP gain +{0}%", 2.5f, 5, 7.5f, 10),
                new PowerDefinition(PowerId.Luck, G, "Luck", "Luck +{0} (rarer upgrades)", 5, 7.5f, 10, 12.5f),
                new PowerDefinition(PowerId.Vampirism, V, "Vampirism", "Destroying a brick heals {0}", 3, 4, 5, 6),
                new PowerDefinition(PowerId.Reflection, PowerFamily.PhantomReflection, "Phantom - Reflection", "On shot, {0} phantom balls fly in the mirrored direction", 2, 3, 4, 5),
                new PowerDefinition(PowerId.Aftershock, PowerFamily.PhantomAftershock, "Phantom - Aftershock", "Destroying a brick spawns {0} phantom balls", 3, 4, 5, 6),
                new PowerDefinition(PowerId.ChainLightning, L, "Chain Lightning", "Every 12 hits, lightning strikes 3 random bricks for 5", 1, 0, 0, 0),
                new PowerDefinition(PowerId.Surge, L, "Chain Lightning - Surge", "{0} fewer hits needed", 1, 2, 3, 0),
                new PowerDefinition(PowerId.Propagation, L, "Chain Lightning - Propagation", "+{0} lightning strikes", 1, 2, 3, 0),
                new PowerDefinition(PowerId.Overcharge, L, "Chain Lightning - Overcharge", "Lightning damage +{0}", 2, 3, 4, 5),
                new PowerDefinition(PowerId.Explosion, E, "Explosion", "Hits have a 33% chance to damage adjacent bricks for 5", 1, 0, 0, 0),
                new PowerDefinition(PowerId.Reach, E, "Explosion - Reach", "Explosion range +{0}", 0, 0, 1, 2),
                new PowerDefinition(PowerId.Volatility, E, "Explosion - Volatility", "Explosion chance +{0}%", 3, 5, 7, 9),
                new PowerDefinition(PowerId.Potency, E, "Explosion - Potency", "Explosion damage +{0}", 2, 3, 4, 5),
                new PowerDefinition(PowerId.Lancer, P, "Lancer", "Your first 2 balls pierce up to 2 bricks", 1, 0, 0, 0),
                new PowerDefinition(PowerId.Reinforcements, P, "Lancer - Reinforcements", "+{0} Lancer balls", 0, 1, 2, 0),
                new PowerDefinition(PowerId.Momentum, P, "Lancer - Momentum", "Pierce {0} more bricks", 0, 1, 2, 3),
                new PowerDefinition(PowerId.Executor, X, "Executor", "Your last ball deals 3 bonus damage", 1, 0, 0, 0),
                new PowerDefinition(PowerId.March, X, "Executor - March", "+{0} Executor balls", 1, 2, 3, 4),
                new PowerDefinition(PowerId.Lethality, X, "Executor - Lethality", "Executor bonus damage +{0}", 2, 4, 6, 8),
            };
        }
    }
}
