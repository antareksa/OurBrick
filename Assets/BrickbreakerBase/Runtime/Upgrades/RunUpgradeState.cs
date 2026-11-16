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
        }

        /// <summary>Back to a fresh run: level 1, no XP, nothing owned, no draft open.</summary>
        public void Reset()
        {
            bool wasOpen = IsDraftOpen;

            Xp = 0;
            Level = 1;
            PendingLevelUps = 0;
            IsDraftOpen = false;
            _owned.Clear();
            _offers.Clear();

            if (wasOpen) OnDraftClosed?.Invoke();
            OnChanged?.Invoke();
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
