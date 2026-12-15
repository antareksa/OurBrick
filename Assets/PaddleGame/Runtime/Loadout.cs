using System.Collections.Generic;
using UnityEngine;

namespace PaddleGame
{
    public enum BallType { Normal, Bomb, Lightning, Fire, Pierce, Split, Charge, Gambler, Vampire, Satellite, Rubber, Virus }
    public enum SkillType { Laser, Meteor, Wide, Freeze, SafetyFloor, Multiball, Rewind, Sweep, ChainMark, Minefield, PaddleBlast }
    public enum ComboType { Napalm, Thunderclap, Conduction, EmberTrail, Firestorm, Demolition }
    public enum DropType { Ball, Skill, Health, Chest, Coin }
    public enum PassiveType { SweetSpot, ComboHeat, Split, WallCharge, Echo, ChainReaction }

    /// <summary>One card offered when the EXP bar fills: a ball or a skill to add to its deck.</summary>
    public struct Boon
    {
        public bool IsSkill;
        public int Type;
    }

    /// <summary>
    /// The player's ball deck, skill deck, upgrade levels and EXP. Both decks work the same way:
    /// every copy counts toward the random pick, and a copy can only be removed when a boon has
    /// pushed the deck over its limit. Upgrades come only from chests.
    /// </summary>
    /// <summary>One upgrade given by a chest.</summary>
    public struct ChestResult
    {
        public Boon Boon;
        public int From;
        public int To;
    }

    public class Loadout
    {
        public static readonly string[] BallNames = { "Normal", "Bomb", "Lightning", "Fire", "Pierce", "Split", "Charge", "Gambler", "Vampire", "Satellite", "Rubber", "Virus" };
        public static readonly string[] SkillNames =
        {
            "Laser", "Meteor", "Wide Paddle", "Freeze", "Safety Floor",
            "Multiball", "Rewind", "Sweep", "Chain Mark", "Minefield", "Paddle Blast",
        };

        /// <summary>A combo is on while both of its parts are in the decks.</summary>
        public struct ComboDef
        {
            public string Name;
            public string Text;
            public bool AIsSkill; public int A;
            public bool BIsSkill; public int B;
        }

        public static readonly ComboDef[] Combos =
        {
            new ComboDef { Name = "Napalm", Text = "Bomb blasts set bricks on fire", A = (int)BallType.Bomb, B = (int)BallType.Fire },
            new ComboDef { Name = "Thunderclap", Text = "Lightning strikes explode", A = (int)BallType.Lightning, B = (int)BallType.Bomb },
            new ComboDef { Name = "Conduction", Text = "Pierce hits also chain lightning", A = (int)BallType.Lightning, B = (int)BallType.Pierce },
            new ComboDef { Name = "Ember Trail", Text = "Pierce ignites what it passes", A = (int)BallType.Fire, B = (int)BallType.Pierce },
            new ComboDef { Name = "Firestorm", Text = "Meteors set bricks on fire", A = (int)BallType.Fire, BIsSkill = true, B = (int)SkillType.Meteor },
            new ComboDef { Name = "Demolition", Text = "Mines blow up bigger", A = (int)BallType.Bomb, BIsSkill = true, B = (int)SkillType.Minefield },
        };

        public static readonly string[] PassiveNames = { "Sweet Spot", "Combo Heat", "Split", "Wall Charge", "Echo", "Chain Reaction" };

        private readonly PaddleConfig _config;
        private readonly List<PassiveType> _passives = new List<PassiveType>();
        private readonly int[] _passiveLevels = new int[6];
        private readonly List<BallType> _balls = new List<BallType>();
        private readonly List<SkillType> _skills = new List<SkillType>();
        // Each card has an id so the HUD can follow it as the decks turn over.
        private readonly List<int> _ballIds = new List<int>();
        private readonly List<int> _skillIds = new List<int>();
        private int _nextId;
        private readonly int[] _ballLevels = new int[BallNames.Length];
        private readonly int[] _skillLevels = new int[SkillNames.Length];

        public IReadOnlyList<BallType> Balls => _balls;
        public IReadOnlyList<SkillType> Skills => _skills;
        public IReadOnlyList<int> BallIds => _ballIds;
        public IReadOnlyList<int> SkillIds => _skillIds;
        public int BallLimit { get; private set; }
        public int SkillLimit { get; private set; }
        private int _ballSlotsBought;
        private int _skillSlotsBought;
        public int Xp { get; private set; }
        public int Level { get; private set; } = 1;
        public int PendingBoons { get; private set; }
        /// <summary>Owned passives, in the order they were first picked.</summary>
        public IReadOnlyList<PassiveType> Passives => _passives;
        public int PendingPassives { get; private set; }
        /// <summary>Bumped on every change, so the HUD knows when to redraw.</summary>
        public int Version { get; private set; }

        public Loadout(PaddleConfig config)
        {
            _config = config;
            Reset();
        }

        public void Reset() => Reset(null);

        /// <summary>Starts a new run's decks; a character brings its own starter balls and skills.</summary>
        public void Reset(CharacterDef character)
        {
            _balls.Clear();
            _skills.Clear();
            _ballIds.Clear();
            _skillIds.Clear();
            if (character == null)
            {
                for (int i = 0; i < _config.StartingNormalBalls; i++) _balls.Add(BallType.Normal);
            }
            else
            {
                _balls.AddRange(character.Balls);
                _skills.AddRange(character.Skills);
            }
            foreach (BallType unused in _balls) _ballIds.Add(_nextId++);
            foreach (SkillType unused in _skills) _skillIds.Add(_nextId++);
            for (int i = 0; i < _ballLevels.Length; i++) _ballLevels[i] = 1;
            for (int i = 0; i < _skillLevels.Length; i++) _skillLevels[i] = 1;
            BallLimit = SkillLimit = _config.DeckLimit + Mathf.RoundToInt(SkillTree.Sum(Perk.DeckSlot));
            _ballSlotsBought = _skillSlotsBought = 0;
            Xp = 0;
            Level = 1;
            PendingBoons = 0;
            _passives.Clear();
            for (int i = 0; i < _passiveLevels.Length; i++) _passiveLevels[i] = 0;
            PendingPassives = 0;
            Version++;
        }

        /// <summary>Highest level a ball or skill can reach (the skill tree can raise it).</summary>
        public int MaxLevel => _config.MaxUpgradeLevel + Mathf.RoundToInt(SkillTree.Sum(Perk.UpgradeCap));

        public int Limit(bool skills) => skills ? SkillLimit : BallLimit;

        /// <summary>Coin price of the next slot for that deck; -1 once the deck is at its largest.</summary>
        public int SlotCost(bool skills)
        {
            if (Limit(skills) >= _config.MaxDeckLimit + Mathf.RoundToInt(SkillTree.Sum(Perk.DeckSlot))) return -1;
            return _config.SlotCostBase + _config.SlotCostStep * (skills ? _skillSlotsBought : _ballSlotsBought);
        }

        public void AddSlot(bool skills)
        {
            if (skills) { SkillLimit++; _skillSlotsBought++; }
            else { BallLimit++; _ballSlotsBought++; }
            Version++;
        }

        /// <summary>0 while the passive is not owned.</summary>
        public int PassiveLevel(PassiveType type) => _passiveLevels[(int)type];

        public void AddPendingPassive() => PendingPassives++;

        /// <summary>
        /// Random distinct passives to choose from. With free slots any passive below max level can
        /// appear; once all slots are taken only owned ones do. Empty when everything is maxed.
        /// </summary>
        public List<PassiveType> RollPassives()
        {
            bool full = _passives.Count >= _config.MaxPassives;
            List<PassiveType> pool = new List<PassiveType>();
            for (int i = 0; i < PassiveNames.Length; i++)
            {
                PassiveType type = (PassiveType)i;
                if (_passiveLevels[i] >= _config.MaxPassiveLevel || !SkillTree.PassiveUnlocked(type)) continue;
                if (full && !_passives.Contains(type)) continue;
                pool.Add(type);
            }

            List<PassiveType> offers = new List<PassiveType>();
            while (offers.Count < _config.PassiveChoices && pool.Count > 0)
            {
                int index = Random.Range(0, pool.Count);
                offers.Add(pool[index]);
                pool.RemoveAt(index);
            }
            return offers;
        }

        /// <summary>Uses up one pending passive reward without picking (nothing left to offer).</summary>
        public void SkipPassive() => PendingPassives = Mathf.Max(0, PendingPassives - 1);

        public void TakePassive(PassiveType type)
        {
            SkipPassive();
            if (!_passives.Contains(type)) _passives.Add(type);
            _passiveLevels[(int)type] = Mathf.Min(_config.MaxPassiveLevel, _passiveLevels[(int)type] + 1);
            Version++;
        }

        public bool Has(BallType type) => _balls.Contains(type);
        public bool Has(SkillType type) => _skills.Contains(type);

        public bool ComboActive(ComboType combo)
        {
            ComboDef def = Combos[(int)combo];
            bool a = def.AIsSkill ? Has((SkillType)def.A) : Has((BallType)def.A);
            bool b = def.BIsSkill ? Has((SkillType)def.B) : Has((BallType)def.B);
            return a && b;
        }

        public int BallLevel(BallType type) => _ballLevels[(int)type];
        public int SkillLevel(SkillType type) => _skillLevels[(int)type];

        public void AddXp(int amount)
        {
            Xp += amount;
            while (Xp >= _config.XpNeeded(Level))
            {
                Xp -= _config.XpNeeded(Level);
                Level++;
                PendingBoons++;
            }
        }

        // The decks are queues: the front card is what comes next, and a used card goes to the back.

        /// <summary>The ball that spawns next; Normal if the deck holds none.</summary>
        public BallType PeekBall() => _balls.Count > 0 ? _balls[0] : BallType.Normal;

        public void RotateBall()
        {
            if (_balls.Count < 2) return;
            _balls.Add(_balls[0]); _balls.RemoveAt(0);
            _ballIds.Add(_ballIds[0]); _ballIds.RemoveAt(0);
            Version++;
        }

        public bool PeekSkill(out SkillType skill)
        {
            skill = _skills.Count > 0 ? _skills[0] : default;
            return _skills.Count > 0;
        }

        public void RotateSkill()
        {
            if (_skills.Count < 2) return;
            _skills.Add(_skills[0]); _skills.RemoveAt(0);
            _skillIds.Add(_skillIds[0]); _skillIds.RemoveAt(0);
            Version++;
        }

        /// <summary>Puts both decks in a new random order.</summary>
        public void Shuffle()
        {
            ShuffleDeck(_balls, _ballIds);
            ShuffleDeck(_skills, _skillIds);
            Version++;
        }

        private static void ShuffleDeck<T>(List<T> cards, List<int> ids)
        {
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (cards[i], cards[j]) = (cards[j], cards[i]);
                (ids[i], ids[j]) = (ids[j], ids[i]);
            }
        }

        /// <summary>Distinct random cards from all balls and skills; owned ones may repeat across level-ups.</summary>
        public List<Boon> RollBoons()
        {
            List<Boon> pool = new List<Boon>();
            for (int i = 0; i < BallNames.Length; i++) if (SkillTree.BallUnlocked((BallType)i)) pool.Add(new Boon { IsSkill = false, Type = i });
            for (int i = 0; i < SkillNames.Length; i++) pool.Add(new Boon { IsSkill = true, Type = i });

            List<Boon> offers = new List<Boon>();
            while (offers.Count < _config.BoonChoices && pool.Count > 0)
            {
                int index = Random.Range(0, pool.Count);
                offers.Add(pool[index]);
                pool.RemoveAt(index);
            }
            return offers;
        }

        /// <summary>Adds the card. Returns true when that deck is now over its limit and one must be removed.</summary>
        /// <summary>A new random card that is not among the given ones; false when the pool is empty.</summary>
        public bool RollBoonExcept(IList<Boon> exclude, out Boon boon)
        {
            List<Boon> pool = new List<Boon>();
            for (int i = 0; i < BallNames.Length; i++) if (SkillTree.BallUnlocked((BallType)i)) pool.Add(new Boon { IsSkill = false, Type = i });
            for (int i = 0; i < SkillNames.Length; i++) pool.Add(new Boon { IsSkill = true, Type = i });
            pool.RemoveAll(b => exclude.Contains(b));
            boon = pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : default;
            return pool.Count > 0;
        }

        /// <summary>A new random passive that is not among the given ones, following the same slot rules as RollPassives.</summary>
        public bool RollPassiveExcept(IList<PassiveType> exclude, out PassiveType passive)
        {
            bool full = _passives.Count >= _config.MaxPassives;
            List<PassiveType> pool = new List<PassiveType>();
            for (int i = 0; i < PassiveNames.Length; i++)
            {
                PassiveType type = (PassiveType)i;
                if (_passiveLevels[i] >= _config.MaxPassiveLevel || exclude.Contains(type) || !SkillTree.PassiveUnlocked(type)) continue;
                if (full && !_passives.Contains(type)) continue;
                pool.Add(type);
            }
            passive = pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : default;
            return pool.Count > 0;
        }

        public bool Take(Boon boon)
        {
            PendingBoons = Mathf.Max(0, PendingBoons - 1);
            if (boon.IsSkill) { _skills.Add((SkillType)boon.Type); _skillIds.Add(_nextId++); }
            else { _balls.Add((BallType)boon.Type); _ballIds.Add(_nextId++); }
            Version++;
            return (boon.IsSkill ? _skills.Count : _balls.Count) > Limit(boon.IsSkill);
        }

        public void Remove(bool skillDeck, int index)
        {
            if (skillDeck) { _skills.RemoveAt(index); _skillIds.RemoveAt(index); }
            else { _balls.RemoveAt(index); _ballIds.RemoveAt(index); }
            Version++;
        }

        /// <summary>
        /// A chest: upgrades 1 to 3 different owned ball or skill types that are below the max
        /// level. Returns one result per upgrade.
        /// </summary>
        public List<ChestResult> OpenChest()
        {
            List<Boon> owned = new List<Boon>();
            foreach (BallType type in _balls)
            {
                Boon boon = new Boon { IsSkill = false, Type = (int)type };
                if (_ballLevels[(int)type] < MaxLevel && !owned.Contains(boon)) owned.Add(boon);
            }
            foreach (SkillType type in _skills)
            {
                Boon boon = new Boon { IsSkill = true, Type = (int)type };
                if (_skillLevels[(int)type] < MaxLevel && !owned.Contains(boon)) owned.Add(boon);
            }

            float total = 0f;
            foreach (float weight in _config.ChestUpgradeWeights) total += weight;
            float roll = Random.value * total;
            int count = 1;
            for (int i = 0; i < _config.ChestUpgradeWeights.Length; i++)
            {
                roll -= _config.ChestUpgradeWeights[i];
                if (roll < 0f)
                {
                    count = i + 1;
                    break;
                }
            }

            List<ChestResult> results = new List<ChestResult>();
            for (int i = 0; i < count && owned.Count > 0; i++)
            {
                int index = Random.Range(0, owned.Count);
                Boon boon = owned[index];
                owned.RemoveAt(index);

                int[] levels = boon.IsSkill ? _skillLevels : _ballLevels;
                levels[boon.Type]++;
                results.Add(new ChestResult { Boon = boon, From = levels[boon.Type] - 1, To = levels[boon.Type] });
            }
            Version++;
            return results;
        }
    }
}
