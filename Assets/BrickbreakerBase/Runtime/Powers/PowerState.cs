using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BrickbreakerBase
{
    /// <summary>The three groups of the power spawn rule.</summary>
    public enum OfferCategory { General, Upgrade, New }

    /// <summary>One card in a level-up draft.</summary>
    public struct PowerOffer
    {
        public PowerDefinition Definition;
        public Rarity Rarity;
        public float Value => Definition.GetValue(Rarity);
    }

    /// <summary>
    /// XP, level, family levels and the accumulated global power stats of the current run, plus
    /// the pick-1-of-3 draft. Plain state: the effects live in PowerSystem.
    /// </summary>
    public class PowerState
    {
        public readonly PowerConfig Config;

        public float Xp { get; private set; }
        public int Level { get; private set; } = 1;
        public int PendingDrafts { get; private set; }
        public bool IsDraftOpen { get; private set; }

        public int MaxHealthBonus { get; private set; }
        public float XpGainPercent { get; private set; }
        public float Luck { get; private set; }
        public int VampirismHeal { get; private set; }
        public int ReflectionBalls { get; private set; }
        public int AftershockBalls { get; private set; }

        public int ChainHitsRequired { get; private set; }
        public int ChainStrikes { get; private set; }
        public int ChainDamage { get; private set; }
        public float ExplosionChance { get; private set; }
        public int ExplosionDamage { get; private set; }
        public int ExplosionRange { get; private set; }
        public int LancerBalls { get; private set; }
        public int LancerPierce { get; private set; }
        public int ExecutorBalls { get; private set; }
        public int ExecutorBonus { get; private set; }

        public UnityEvent OnChanged = new UnityEvent();
        /// <summary>A boss chest was opened and upgraded this power.</summary>
        public UnityEvent<PowerOffer> OnChestOpened = new UnityEvent<PowerOffer>();
        public UnityEvent<IReadOnlyList<PowerOffer>> OnDraftOpened = new UnityEvent<IReadOnlyList<PowerOffer>>();
        public UnityEvent OnDraftClosed = new UnityEvent();
        public UnityEvent<int> OnBallsGained = new UnityEvent<int>();
        public UnityEvent<int> OnMaxHealthGained = new UnityEvent<int>();

        private readonly Dictionary<PowerFamily, int> _levels = new Dictionary<PowerFamily, int>();
        private readonly HashSet<PowerId> _owned = new HashSet<PowerId>();
        private readonly List<PowerOffer> _offers = new List<PowerOffer>();

        public PowerState(PowerConfig config)
        {
            Config = config;
        }

        public bool Owns(PowerId id) => _owned.Contains(id);

        public int GetFamilyLevel(PowerFamily family) => _levels.TryGetValue(family, out int level) ? level : 0;

        public void Reset()
        {
            Xp = 0f;
            Level = 1;
            PendingDrafts = 0;
            bool wasOpen = IsDraftOpen;
            IsDraftOpen = false;
            MaxHealthBonus = 0;
            XpGainPercent = 0f;
            Luck = 0f;
            VampirismHeal = ReflectionBalls = AftershockBalls = 0;
            ChainHitsRequired = ChainStrikes = ChainDamage = 0;
            ExplosionChance = 0f;
            ExplosionDamage = ExplosionRange = 0;
            LancerBalls = LancerPierce = ExecutorBalls = ExecutorBonus = 0;
            _levels.Clear();
            _owned.Clear();
            _offers.Clear();
            if (wasOpen) OnDraftClosed.Invoke();
            OnChanged.Invoke();
        }

        public void AddXp(float amount)
        {
            Xp += amount * (1f + XpGainPercent / 100f);
            // Small tolerance so percentage gains do not stall a level on float rounding.
            while (Xp + 0.0001f >= Config.GetXpToNextLevel(Level))
            {
                Xp = Mathf.Max(0f, Xp - Config.GetXpToNextLevel(Level));
                Level++;
                PendingDrafts++;
            }
            OnChanged.Invoke();
        }

        /// <summary>
        /// Boss reward: enough XP to level up at least once (counting the XP Gain bonus), whatever
        /// the current progress is.
        /// </summary>
        public void AddXpGuaranteeLevel()
        {
            float needed = Config.GetXpToNextLevel(Level) - Xp;
            AddXp(Mathf.Max(0f, needed) / (1f + XpGainPercent / 100f) + 0.01f);
        }

        /// <summary>
        /// Boss chest: upgrades one power the player already has, picked at random, at a rarity of at
        /// least Config.BossChestMinRarity. When nothing owned can be upgraded, a General power
        /// (More Balls, Max Health, ...) is granted instead. False when nothing can be granted.
        /// </summary>
        public bool TryOpenChest(out PowerOffer offer)
        {
            offer = default;
            OfferCategory category = OfferCategory.Upgrade;
            if (!Config.Powers.Exists(p => GetCategory(p) == category && IsEligible(p))) category = OfferCategory.General;

            int min = (int)Config.BossChestMinRarity;
            int rolled = Mathf.Max(min, (int)RollRarity());
            // Rolled rarity first, then the higher ones, then the lower ones down to the minimum.
            for (int step = 0; step < 4; step++)
            {
                int index = rolled + step <= 3 ? rolled + step : rolled - (rolled + step - 3);
                if (index < min || index > 3) continue;

                List<PowerDefinition> candidates = Config.Powers.FindAll(p =>
                    p.GetValue((Rarity)index) > 0f && GetCategory(p) == category && IsEligible(p));
                if (candidates.Count == 0) continue;

                offer = new PowerOffer { Definition = candidates[Random.Range(0, candidates.Count)], Rarity = (Rarity)index };
                Apply(offer.Definition.Id, offer.Value);
                OnChestOpened.Invoke(offer);
                return true;
            }
            return false;
        }

        /// <summary>Opens the next pending draft. False when none is pending or nothing can be offered.</summary>
        public bool TryOpenDraft()
        {
            if (IsDraftOpen) return true;

            while (PendingDrafts > 0)
            {
                BuildOffers();
                if (_offers.Count > 0)
                {
                    IsDraftOpen = true;
                    OnDraftOpened.Invoke(_offers);
                    return true;
                }
                PendingDrafts--;
            }
            return false;
        }

        public void Pick(int index)
        {
            if (!IsDraftOpen || index < 0 || index >= _offers.Count) return;

            PowerOffer offer = _offers[index];
            IsDraftOpen = false;
            PendingDrafts--;
            Apply(offer.Definition.Id, offer.Value);
            OnDraftClosed.Invoke();
        }

        /// <summary>Applies one pick (also used by the debug start loadout).</summary>
        public void Apply(PowerId id, float value)
        {
            PowerFamily family = Config.Get(id).Family;
            int amount = Mathf.RoundToInt(value);
            _owned.Add(id);
            _levels[family] = GetFamilyLevel(family) + 1;

            switch (id)
            {
                case PowerId.MoreBalls: OnBallsGained.Invoke(amount); break;
                case PowerId.MaxHealth: MaxHealthBonus += amount; OnMaxHealthGained.Invoke(amount); break;
                case PowerId.XpGain: XpGainPercent += value; break;
                case PowerId.Luck: Luck = Mathf.Min(Config.MaxLuck, Luck + value); break;
                case PowerId.Vampirism: VampirismHeal += amount; break;
                case PowerId.Reflection: ReflectionBalls += amount; break;
                case PowerId.Aftershock: AftershockBalls += amount; break;
                case PowerId.ChainLightning:
                    ChainHitsRequired = Config.ChainHitsRequired;
                    ChainStrikes = Config.ChainStrikes;
                    ChainDamage = Config.ChainDamage;
                    break;
                case PowerId.Surge: ChainHitsRequired = Mathf.Max(Config.ChainMinHits, ChainHitsRequired - amount); break;
                case PowerId.Propagation: ChainStrikes += amount; break;
                case PowerId.Overcharge: ChainDamage += amount; break;
                case PowerId.Explosion:
                    ExplosionChance = Config.ExplosionChance;
                    ExplosionDamage = Config.ExplosionDamage;
                    ExplosionRange = Config.ExplosionRange;
                    break;
                case PowerId.Reach: ExplosionRange = Mathf.Min(Config.ExplosionMaxRange, ExplosionRange + amount); break;
                case PowerId.Volatility: ExplosionChance = Mathf.Min(100f, ExplosionChance + value); break;
                case PowerId.Potency: ExplosionDamage += amount; break;
                case PowerId.Lancer: LancerBalls = Config.LancerBalls; LancerPierce = Config.LancerPierce; break;
                case PowerId.Reinforcements: LancerBalls += amount; break;
                case PowerId.Momentum: LancerPierce += amount; break;
                case PowerId.Executor: ExecutorBalls = Config.ExecutorBalls; ExecutorBonus = Config.ExecutorBonus; break;
                case PowerId.March: ExecutorBalls += amount; break;
                case PowerId.Lethality: ExecutorBonus += amount; break;
            }

            OnChanged.Invoke();
        }

        public bool IsEligible(PowerDefinition definition)
        {
            if (definition.Family != PowerFamily.General && GetFamilyLevel(definition.Family) >= Config.MaxPowerLevel) return false;

            switch (definition.Id)
            {
                case PowerId.Luck: return Luck < Config.MaxLuck;
                case PowerId.ChainLightning:
                case PowerId.Explosion:
                case PowerId.Lancer:
                case PowerId.Executor: return !Owns(definition.Id);
                case PowerId.Surge: return Owns(PowerId.ChainLightning) && ChainHitsRequired > Config.ChainMinHits;
                case PowerId.Propagation:
                case PowerId.Overcharge: return Owns(PowerId.ChainLightning);
                case PowerId.Reach: return Owns(PowerId.Explosion) && ExplosionRange < Config.ExplosionMaxRange;
                case PowerId.Volatility: return Owns(PowerId.Explosion) && ExplosionChance < 100f;
                case PowerId.Potency: return Owns(PowerId.Explosion);
                case PowerId.Reinforcements:
                case PowerId.Momentum: return Owns(PowerId.Lancer);
                case PowerId.March:
                case PowerId.Lethality: return Owns(PowerId.Executor);
                default: return true;
            }
        }

        // Power spawn rule: each card first rolls General / Upgrade / New (25 : 45 : 30) among the
        // categories that still have something to offer, then a rarity. At most one General card.
        private void BuildOffers()
        {
            _offers.Clear();
            for (int i = 0; i < Config.OfferCount; i++)
            {
                if (!TryRollCategory(out OfferCategory category)) break;

                int rolled = (int)RollRarity();
                // Rolled rarity first, then the lower ones, then the higher ones.
                for (int step = 0; step < 4; step++)
                {
                    int index = rolled - step >= 0 ? rolled - step : step;
                    if (TryAddOffer(category, (Rarity)index)) break;
                }
            }
        }

        /// <summary>
        /// General family = General. A power of a family the player already has (a child upgrade, or
        /// picking the same power again) = Upgrade. Everything else = New.
        /// </summary>
        public OfferCategory GetCategory(PowerDefinition definition)
        {
            if (definition.Family == PowerFamily.General) return OfferCategory.General;
            return GetFamilyLevel(definition.Family) > 0 ? OfferCategory.Upgrade : OfferCategory.New;
        }

        private bool CanOffer(PowerDefinition definition) =>
            IsEligible(definition) && !_offers.Exists(o => o.Definition.Id == definition.Id);

        private bool TryRollCategory(out OfferCategory category)
        {
            float[] weights = { Config.GeneralOfferWeight, Config.UpgradeOfferWeight, Config.NewOfferWeight };
            bool generalUsed = _offers.Exists(o => o.Definition.Family == PowerFamily.General);
            float total = 0f;
            for (int i = 0; i < weights.Length; i++)
            {
                OfferCategory candidate = (OfferCategory)i;
                bool available = !(candidate == OfferCategory.General && generalUsed) &&
                    Config.Powers.Exists(p => GetCategory(p) == candidate && CanOffer(p));
                if (!available) weights[i] = 0f;
                total += weights[i];
            }

            category = OfferCategory.General;
            if (total <= 0f) return false;

            float roll = Random.value * total;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0f) continue;
                category = (OfferCategory)i;
                roll -= weights[i];
                if (roll < 0f) break;
            }
            return true;
        }

        private bool TryAddOffer(OfferCategory category, Rarity rarity)
        {
            List<PowerDefinition> candidates = Config.Powers.FindAll(p =>
                p.GetValue(rarity) > 0f && GetCategory(p) == category && CanOffer(p));
            if (candidates.Count == 0) return false;

            _offers.Add(new PowerOffer { Definition = candidates[Random.Range(0, candidates.Count)], Rarity = rarity });
            return true;
        }

        private Rarity RollRarity()
        {
            float t = Config.MaxLuck > 0f ? Luck / Config.MaxLuck : 0f;
            float[] weights = new float[4];
            float total = 0f;
            for (int i = 0; i < 4; i++)
            {
                weights[i] = Mathf.Lerp(Config.RarityAtZeroLuck[i], Config.RarityAtMaxLuck[i], t);
                total += weights[i];
            }

            float roll = Random.value * total;
            for (int i = 0; i < 4; i++)
            {
                roll -= weights[i];
                if (roll < 0f) return (Rarity)i;
            }
            return Rarity.Normal;
        }
    }
}
