using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BrickbreakerBase
{
    /// <summary>One option in a draft: an upgrade and the level the player owns it at (0 = new).</summary>
    public readonly struct UpgradeOffer
    {
        public readonly UpgradeDefinition Definition;
        public readonly int CurrentLevel;

        /// <summary>Story 004: for an evolution offer, the skill that will be replaced by Definition; null for a normal offer.</summary>
        public readonly UpgradeDefinition EvolvesFrom;

        public UpgradeOffer(UpgradeDefinition definition, int currentLevel, UpgradeDefinition evolvesFrom = null)
        {
            Definition = definition;
            CurrentLevel = currentLevel;
            EvolvesFrom = evolvesFrom;
        }

        /// <summary>The level the upgrade will have after it is picked.</summary>
        public int NextLevel => CurrentLevel + 1;
    }

    /// <summary>
    /// XP, character level and owned upgrades for one run, plus the draft logic. Owned by
    /// GameManager (GameManager.RunUpgrades). Implements design/run-upgrades.md
    /// ("How upgrades are earned"). Plain C# so it can be tested without a scene.
    /// </summary>
    public class RunUpgradeState
    {
        /// <summary>Raised with the options when a draft opens.</summary>
        public UnityEvent<IReadOnlyList<UpgradeOffer>> OnDraftOpened = new UnityEvent<IReadOnlyList<UpgradeOffer>>();

        /// <summary>Raised when the open draft ends (a pick, or a reset).</summary>
        public UnityEvent OnDraftClosed = new UnityEvent();

        /// <summary>Raised when XP, level or owned upgrades change.</summary>
        public UnityEvent OnChanged = new UnityEvent();

        // ---- Skill feedback events (Story 002). Raised by the skills AFTER their damage is
        // applied, so a listener failure can never skip damage. UpgradeVfx listens. ----

        /// <summary>Raised with the world position of a brick that exploded (Explode).</summary>
        public UnityEvent<Vector3> OnExploded = new UnityEvent<Vector3>();

        /// <summary>Raised with the world position of each neighbour an explosion hit.</summary>
        public UnityEvent<Vector3> OnExplodeHit = new UnityEvent<Vector3>();

        /// <summary>Raised with the grid row of each row a Row Blast hit.</summary>
        public UnityEvent<int> OnRowBlasted = new UnityEvent<int>();

        /// <summary>Raised with BarrierCharged whenever it may have changed (pick, absorb, recharge, reset).</summary>
        public UnityEvent<bool> OnBarrierChanged = new UnityEvent<bool>();

        /// <summary>Raised when the Barrier absorbs a breach (after OnBarrierChanged(false)).</summary>
        public UnityEvent OnBarrierAbsorbed = new UnityEvent();

        // ---- Boss feedback events (Story 003). Raised by BrickManager AFTER the state change. ----

        /// <summary>Raised with the boss's world position and the HP it healed (Regenerating).</summary>
        public UnityEvent<Vector3, int> OnBossRegenerated = new UnityEvent<Vector3, int>();

        /// <summary>Raised with the world position where the boss died and the coin bonus given (chest opened).</summary>
        public UnityEvent<Vector3, int> OnChestOpened = new UnityEvent<Vector3, int>();

        /// <summary>Raised at the end of Reset, so presentation can clear anything left from the last run.</summary>
        public UnityEvent OnRunReset = new UnityEvent();

        // ---- Evolution events (Story 004). Raised AFTER the state change. ----

        /// <summary>Raised with the original skill and the evolved one, after a skill evolved.</summary>
        public UnityEvent<UpgradeDefinition, UpgradeDefinition> OnEvolved = new UnityEvent<UpgradeDefinition, UpgradeDefinition>();

        /// <summary>Raised with the boss's new world position after Fortress saved the player from a boss breach.</summary>
        public UnityEvent<Vector3> OnBossSaved = new UnityEvent<Vector3>();

        /// <summary>
        /// Charges ready to absorb a breach: Fortress (0..its Amount) when evolved, else 1 when the
        /// Barrier is owned and recharged, else 0.
        /// </summary>
        public int BarrierCharges
        {
            get
            {
                if (GetLevel(Config.Fortress) > 0) return _fortressCharges;
                return GetLevel(Config.Barrier) > 0 && _barrierWavesLeft == 0 ? 1 : 0;
            }
        }

        /// <summary>True while a Barrier or Fortress charge is ready to absorb a breach.</summary>
        public bool BarrierCharged => BarrierCharges > 0;

        /// <summary>Evolution drafts queued by boss chests that have not been opened yet.</summary>
        public int PendingEvolutions { get; private set; }

        public RunUpgradeConfig Config { get; }

        /// <summary>Saved bests and unlocks (Story 005). The draft filters its pool through its run-start snapshot.</summary>
        public MetaProgression Meta { get; }
        public int Xp { get; private set; }
        public int Level { get; private set; } = 1;

        /// <summary>Level-ups earned that have not had their draft yet.</summary>
        public int PendingLevelUps { get; private set; }

        public bool IsDraftOpen { get; private set; }

        /// <summary>
        /// Number of draft screens listening (DraftHUD registers in Start, unregisters in
        /// OnDestroy). With none, a draft auto-picks its first option so the run can't softlock.
        /// </summary>
        public int DraftUiCount { get; set; }

        private bool _loggedMissingDraftUi;

        // Per-run skill counters (not per ball); cleared by Reset.
        private int _rowBlastHits;
        private int _barrierWavesLeft;

        // Fortress: charges ready, and waves until the NEXT charge returns (0 = no recharge running).
        private int _fortressCharges;
        private int _fortressWavesLeft;

        // Skills that were evolved this run; they never return through the draft.
        private readonly HashSet<UpgradeDefinition> _evolvedFrom = new HashSet<UpgradeDefinition>();

        private readonly Dictionary<UpgradeDefinition, int> _owned = new Dictionary<UpgradeDefinition, int>();
        private readonly List<UpgradeOffer> _offers = new List<UpgradeOffer>();

        public RunUpgradeState(RunUpgradeConfig config)
        {
            Config = config;
            Meta = new MetaProgression(new PlayerPrefsSaveData(), config);
        }

        /// <summary>Owned level of an upgrade, 0 when not owned.</summary>
        public int GetLevel(UpgradeDefinition definition)
        {
            return definition != null && _owned.TryGetValue(definition, out int level) ? level : 0;
        }

        /// <summary>Adds XP; every threshold crossed queues one draft. Never opens anything itself.</summary>
        public void AddXp(int amount)
        {
            Xp += amount;

            while (Xp >= Config.GetXpToNextLevel(Level))
            {
                Xp -= Config.GetXpToNextLevel(Level);
                Level++;
                PendingLevelUps++;
            }

            OnChanged?.Invoke();
        }

        /// <summary>
        /// Queues one extra draft without XP (boss chest, Story 003). Opens through the normal
        /// TryOpenDraft loop, and is skipped there when the pool has no valid option.
        /// </summary>
        public void QueueFreeDraft()
        {
            PendingLevelUps++;
            OnChanged?.Invoke();
        }

        /// <summary>
        /// Boss chest reward (Story 004): when more skills are eligible to evolve than evolution
        /// drafts are already queued, queues an evolution draft and returns true; otherwise queues
        /// the free draft and returns false.
        /// </summary>
        public bool QueueChestReward()
        {
            if (CountEligibleEvolutions() > PendingEvolutions)
            {
                PendingEvolutions++;
                OnChanged?.Invoke();
                return true;
            }

            QueueFreeDraft();
            return false;
        }

        /// <summary>Number of recipes whose skill and passive requirements are met and whose evolution is not owned.</summary>
        public int CountEligibleEvolutions()
        {
            int count = 0;
            foreach (EvolutionRecipe recipe in Config.Evolutions)
            {
                if (IsEligible(recipe)) count++;
            }
            return count;
        }

        private bool IsEligible(EvolutionRecipe recipe)
        {
            return recipe != null && recipe.Skill != null && recipe.Passive != null && recipe.Evolved != null &&
                // RequiredSkillLevel <= 0 (e.g. a recipe added in the Inspector) means the skill's max level.
                GetLevel(recipe.Skill) >= (recipe.RequiredSkillLevel > 0 ? recipe.RequiredSkillLevel : Mathf.Max(1, recipe.Skill.MaxLevel)) &&
                GetLevel(recipe.Passive) > 0 &&
                GetLevel(recipe.Evolved) == 0;
        }

        /// <summary>
        /// DEBUG (editor / development builds): grants Config.DebugStartLoadout when
        /// DebugGrantStartLoadout is on. Call after Reset. Does nothing in release builds.
        /// </summary>
        public void GrantDebugStartLoadout()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!Config.DebugGrantStartLoadout) return;

            foreach (DebugLoadoutEntry entry in Config.DebugStartLoadout)
            {
                if (entry == null || entry.Upgrade == null || entry.Upgrade.MaxLevel <= 0) continue;

                _owned[entry.Upgrade] = Mathf.Clamp(entry.Level, 1, entry.Upgrade.MaxLevel);
            }

            InitFortress();
            OnChanged?.Invoke();
            OnBarrierChanged?.Invoke(BarrierCharged);
            Debug.Log("[Debug] start loadout granted (" + _owned.Count + " upgrades)");
#endif
        }

        // Fortress starts (or restarts) with all its charges and no recharge running.
        private void InitFortress()
        {
            int level = GetLevel(Config.Fortress);
            _fortressCharges = level > 0 ? Mathf.Max(1, Config.Fortress.GetValues(level).Amount) : 0;
            _fortressWavesLeft = 0;
        }

        // Evolution offers: one per eligible recipe ("Skill > Evolved").
        private void BuildEvolutionOffers()
        {
            _offers.Clear();

            foreach (EvolutionRecipe recipe in Config.Evolutions)
            {
                if (IsEligible(recipe)) _offers.Add(new UpgradeOffer(recipe.Evolved, 0, recipe.Skill));
            }
        }

        /// <summary>
        /// Consumes queued evolution drafts first, then level-ups, until one has at least one valid
        /// option, then opens that draft and returns true. Drafts with no valid options are skipped
        /// (an empty evolution draft falls back to a free draft). Returns false when none are left.
        /// </summary>
        public bool TryOpenDraft()
        {
            while (PendingEvolutions > 0 || PendingLevelUps > 0)
            {
                if (PendingEvolutions > 0)
                {
                    PendingEvolutions--;
                    BuildEvolutionOffers();
                    if (_offers.Count == 0) PendingLevelUps++;
                }
                else
                {
                    PendingLevelUps--;
                    BuildOffers();
                }

                if (_offers.Count == 0) continue;

                IsDraftOpen = true;
                OnDraftOpened?.Invoke(_offers);

                if (DraftUiCount <= 0)
                {
                    if (!_loggedMissingDraftUi)
                    {
                        _loggedMissingDraftUi = true;
                        Debug.LogError("[Brickbreaker Base] No level-up draft UI (DraftHUD) in the scene, so drafts are " +
                            "auto-picking their first option. Rebuild the HUD via Tools > Brickbreaker Base > Build Prefabs.");
                    }
                    Pick(_offers[0].Definition);
                }

                return true;
            }

            return false;
        }

        /// <summary>Picks one of the open draft's options: adds it at level 1 or levels it up.</summary>
        public void Pick(UpgradeDefinition definition)
        {
            if (!IsDraftOpen) return;

            bool offered = false;
            UpgradeDefinition evolvesFrom = null;
            foreach (UpgradeOffer offer in _offers)
            {
                if (offer.Definition != definition) continue;

                offered = true;
                evolvesFrom = offer.EvolvesFrom;
            }
            if (!offered) return;

            if (evolvesFrom != null)
            {
                // Evolution: the evolved skill takes the original's slot (one removed, one added).
                _owned.Remove(evolvesFrom);
                _owned[definition] = 1;
                _evolvedFrom.Add(evolvesFrom);
                if (definition == Config.Fortress) InitFortress();
            }
            else
            {
                _owned[definition] = GetLevel(definition) + 1;

                // Fortress is never in the Pool, but if a config puts it there it still starts charged.
                if (definition == Config.Fortress) InitFortress();
            }

            IsDraftOpen = false;
            _offers.Clear();

            OnDraftClosed?.Invoke();
            OnChanged?.Invoke();

            if (definition == Config.Barrier || definition == Config.Fortress) OnBarrierChanged?.Invoke(BarrierCharged);

            if (evolvesFrom != null)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (Config.LogEvolutions)
                {
                    Debug.Log("[Evolve] " + evolvesFrom.DisplayName + " (lvl " + Mathf.Max(1, evolvesFrom.MaxLevel) +
                        ") -> " + definition.DisplayName + ": replaces it in its slot, passive stays");
                }
#endif
                OnEvolved?.Invoke(evolvesFrom, definition);
            }
        }

        /// <summary>
        /// Counts one ball hit (from any ball) toward Row Blast. Returns true, and restarts the
        /// count, when the hit is the interval-th one.
        /// </summary>
        public bool TryTriggerRowBlast(int interval)
        {
            interval = Mathf.Max(1, interval);
            RowBlastHitTotal++;
            _rowBlastHits++;
            if (_rowBlastHits < interval) return false;

            _rowBlastHits = 0;
            return true;
        }

        /// <summary>Ball hits counted toward Row Blast this run (for the debug log); cleared by Reset.</summary>
        public int RowBlastHitTotal { get; private set; }

        /// <summary>
        /// Barrier: when owned and charged, uses the charge and returns true (the breach costs no
        /// HP); the recharge countdown then starts. Callers must NOT call this for a boss breach.
        /// Raises no events itself: the caller raises OnBarrierChanged(false) and OnBarrierAbsorbed
        /// once the breach is resolved, so a feedback failure can never undo the save.
        /// </summary>
        public bool TryAbsorbBreach()
        {
            if (GetLevel(Config.Fortress) > 0) return TryUseFortressCharge("absorbed a normal breach");

            UpgradeDefinition barrier = Config.Barrier;
            int level = GetLevel(barrier);
            if (level == 0 || _barrierWavesLeft > 0) return false;

            _barrierWavesLeft = Mathf.Max(1, barrier.GetValues(level).Interval);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Config.LogUpgradeEffects)
            {
                Debug.Log("[Barrier] lvl " + level + ": absorbed breach — no HP lost, recharging for " +
                    _barrierWavesLeft + " waves");
            }
#endif
            return true;
        }

        /// <summary>
        /// Fortress only (Story 004): when evolved and a charge is ready, uses it and returns true
        /// (the boss breach is saved). The plain Barrier never saves from a boss: returns false.
        /// Raises no events; the caller does after the save is resolved.
        /// </summary>
        public bool TryAbsorbBossBreach()
        {
            return GetLevel(Config.Fortress) > 0 && TryUseFortressCharge("saved from a boss breach");
        }

        // Spends one Fortress charge; the recharge countdown starts if none is running, so charges
        // come back ONE at a time, Interval waves each.
        private bool TryUseFortressCharge(string reason)
        {
            UpgradeDefinition fortress = Config.Fortress;
            int level = GetLevel(fortress);
            if (level == 0 || _fortressCharges <= 0) return false;

            _fortressCharges--;
            if (_fortressWavesLeft <= 0) _fortressWavesLeft = Mathf.Max(1, fortress.GetValues(level).Interval);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Config.LogEvolutions)
            {
                Debug.Log("[Fortress] charge used (" + reason + "): " + _fortressCharges + " left, next charge in " +
                    _fortressWavesLeft + " waves");
            }
#endif
            return true;
        }

        /// <summary>Call once per wave advance: counts the Barrier (or Fortress) recharge down.</summary>
        public void AdvanceBarrierRecharge()
        {
            int fortressLevel = GetLevel(Config.Fortress);
            if (fortressLevel > 0)
            {
                UpgradeLevelValues values = Config.Fortress.GetValues(fortressLevel);

                // Safety net: below max with no countdown running (should not happen) starts one;
                // this wave counts toward it.
                if (_fortressWavesLeft <= 0 && _fortressCharges < Mathf.Max(1, values.Amount))
                {
                    _fortressWavesLeft = Mathf.Max(1, values.Interval);
                }

                if (_fortressWavesLeft <= 0) return;

                _fortressWavesLeft--;
                if (_fortressWavesLeft > 0) return;

                _fortressCharges = Mathf.Min(_fortressCharges + 1, Mathf.Max(1, values.Amount));
                if (_fortressCharges < Mathf.Max(1, values.Amount)) _fortressWavesLeft = Mathf.Max(1, values.Interval);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (Config.LogEvolutions) Debug.Log("[Fortress] recharged: " + _fortressCharges + " charges");
#endif
                OnBarrierChanged?.Invoke(BarrierCharged);
                return;
            }

            if (_barrierWavesLeft <= 0) return;

            _barrierWavesLeft--;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_barrierWavesLeft == 0 && Config.LogUpgradeEffects) Debug.Log("[Barrier] recharged");
#endif

            if (_barrierWavesLeft == 0) OnBarrierChanged?.Invoke(BarrierCharged);
        }

        /// <summary>Back to a fresh run: level 1, no XP, nothing owned, no draft open.</summary>
        public void Reset()
        {
            bool wasOpen = IsDraftOpen;

            Meta.BeginRun();
            Xp = 0;
            Level = 1;
            PendingLevelUps = 0;
            IsDraftOpen = false;
            _rowBlastHits = 0;
            RowBlastHitTotal = 0;
            _barrierWavesLeft = 0;
            _fortressCharges = 0;
            _fortressWavesLeft = 0;
            PendingEvolutions = 0;
            _evolvedFrom.Clear();
            _owned.Clear();
            _offers.Clear();

            if (wasOpen) OnDraftClosed?.Invoke();
            OnChanged?.Invoke();
            OnBarrierChanged?.Invoke(false);
            OnRunReset?.Invoke();
        }

        private int CountOwned(UpgradeKind kind)
        {
            int count = 0;
            foreach (UpgradeDefinition owned in _owned.Keys)
            {
                if (owned.Kind == kind) count++;
            }
            return count;
        }

        // Valid = not maxed, and either already owned or its slot type still has room.
        private void BuildOffers()
        {
            _offers.Clear();

            List<UpgradeOffer> valid = new List<UpgradeOffer>();
            bool skillsFull = CountOwned(UpgradeKind.Skill) >= Config.MaxSkills;
            bool passivesFull = CountOwned(UpgradeKind.Passive) >= Config.MaxPassives;

            foreach (UpgradeDefinition definition in Config.Pool)
            {
                if (definition == null || _evolvedFrom.Contains(definition) || !Meta.IsUnlocked(definition)) continue;

                int level = GetLevel(definition);
                if (level >= definition.MaxLevel) continue;

                if (level == 0)
                {
                    if (definition.Kind == UpgradeKind.Skill && skillsFull) continue;
                    if (definition.Kind == UpgradeKind.Passive && passivesFull) continue;
                }

                valid.Add(new UpgradeOffer(definition, level));
            }

            // Partial Fisher-Yates: the first OfferCount entries are distinct random picks.
            int take = Mathf.Min(Config.OfferCount, valid.Count);
            for (int i = 0; i < take; i++)
            {
                int swap = Random.Range(i, valid.Count);
                (valid[i], valid[swap]) = (valid[swap], valid[i]);
                _offers.Add(valid[i]);
            }
        }
    }
}
