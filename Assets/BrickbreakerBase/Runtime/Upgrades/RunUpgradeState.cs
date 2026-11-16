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

        public UpgradeOffer(UpgradeDefinition definition, int currentLevel)
        {
            Definition = definition;
            CurrentLevel = currentLevel;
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

        /// <summary>True while the Barrier is owned and ready to absorb a breach.</summary>
        public bool BarrierCharged => GetLevel(Config.Barrier) > 0 && _barrierWavesLeft == 0;

        public RunUpgradeConfig Config { get; }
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

        private readonly Dictionary<UpgradeDefinition, int> _owned = new Dictionary<UpgradeDefinition, int>();
        private readonly List<UpgradeOffer> _offers = new List<UpgradeOffer>();

        public RunUpgradeState(RunUpgradeConfig config)
        {
            Config = config;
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
        /// Consumes queued level-ups until one has at least one valid option, then opens that
        /// draft and returns true. Level-ups with no valid options are skipped. Returns false
        /// when none are left.
        /// </summary>
        public bool TryOpenDraft()
        {
            while (PendingLevelUps > 0)
            {
                PendingLevelUps--;
                BuildOffers();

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
            foreach (UpgradeOffer offer in _offers)
            {
                if (offer.Definition == definition) offered = true;
            }
            if (!offered) return;

            _owned[definition] = GetLevel(definition) + 1;
            IsDraftOpen = false;
            _offers.Clear();

            OnDraftClosed?.Invoke();
            OnChanged?.Invoke();

            if (definition == Config.Barrier) OnBarrierChanged?.Invoke(BarrierCharged);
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

        /// <summary>Call once per wave advance: counts the Barrier recharge down.</summary>
        public void AdvanceBarrierRecharge()
        {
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

            Xp = 0;
            Level = 1;
            PendingLevelUps = 0;
            IsDraftOpen = false;
            _rowBlastHits = 0;
            RowBlastHitTotal = 0;
            _barrierWavesLeft = 0;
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
                if (definition == null) continue;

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
