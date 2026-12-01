using System.Collections.Generic;
using UnityEngine;

namespace PaddleGame
{
    public enum BallType { Normal, Bomb, Lightning, Fire, Pierce }
    public enum SkillType { Laser, Meteor, Wide, Freeze, SafetyFloor }
    public enum DropType { Ball, Skill, Health, Chest }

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
    public class Loadout
    {
        public static readonly string[] BallNames = { "Normal", "Bomb", "Lightning", "Fire", "Pierce" };
        public static readonly string[] SkillNames = { "Laser", "Meteor", "Wide Paddle", "Freeze", "Safety Floor" };

        private readonly PaddleConfig _config;
        private readonly List<BallType> _balls = new List<BallType>();
        private readonly List<SkillType> _skills = new List<SkillType>();
        private readonly int[] _ballLevels = new int[5];
        private readonly int[] _skillLevels = new int[5];

        public IReadOnlyList<BallType> Balls => _balls;
        public IReadOnlyList<SkillType> Skills => _skills;
        public int Xp { get; private set; }
        public int Level { get; private set; } = 1;
        public int PendingBoons { get; private set; }
        /// <summary>Bumped on every change, so the HUD knows when to redraw.</summary>
        public int Version { get; private set; }

        public Loadout(PaddleConfig config)
        {
            _config = config;
            Reset();
        }

        public void Reset()
        {
            _balls.Clear();
            _skills.Clear();
            for (int i = 0; i < _config.StartingNormalBalls; i++) _balls.Add(BallType.Normal);
            for (int i = 0; i < 5; i++) _ballLevels[i] = _skillLevels[i] = 1;
            Xp = 0;
            Level = 1;
            PendingBoons = 0;
            Version++;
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

        /// <summary>Random ball from the deck; Normal if the deck holds none.</summary>
        public BallType RandomBall() => _balls.Count > 0 ? _balls[Random.Range(0, _balls.Count)] : BallType.Normal;

        public bool TryRandomSkill(out SkillType skill)
        {
            skill = default;
            if (_skills.Count == 0) return false;
            skill = _skills[Random.Range(0, _skills.Count)];
            return true;
        }

        /// <summary>Distinct random cards from all balls and skills; owned ones may repeat across level-ups.</summary>
        public List<Boon> RollBoons()
        {
            List<Boon> pool = new List<Boon>();
            for (int i = 0; i < BallNames.Length; i++) pool.Add(new Boon { IsSkill = false, Type = i });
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
        public bool Take(Boon boon)
        {
            PendingBoons = Mathf.Max(0, PendingBoons - 1);
            if (boon.IsSkill) _skills.Add((SkillType)boon.Type);
            else _balls.Add((BallType)boon.Type);
            Version++;
            return (boon.IsSkill ? _skills.Count : _balls.Count) > _config.DeckLimit;
        }

        public void Remove(bool skillDeck, int index)
        {
            if (skillDeck) _skills.RemoveAt(index);
            else _balls.RemoveAt(index);
            Version++;
        }

        /// <summary>
        /// A chest: upgrades 1 to 3 different owned ball or skill types that are below the max
        /// level. Returns a line per upgrade.
        /// </summary>
        public List<string> OpenChest()
        {
            List<Boon> owned = new List<Boon>();
            foreach (BallType type in _balls)
            {
                Boon boon = new Boon { IsSkill = false, Type = (int)type };
                if (_ballLevels[(int)type] < _config.MaxUpgradeLevel && !owned.Contains(boon)) owned.Add(boon);
            }
            foreach (SkillType type in _skills)
            {
                Boon boon = new Boon { IsSkill = true, Type = (int)type };
                if (_skillLevels[(int)type] < _config.MaxUpgradeLevel && !owned.Contains(boon)) owned.Add(boon);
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

            List<string> lines = new List<string>();
            for (int i = 0; i < count && owned.Count > 0; i++)
            {
                int index = Random.Range(0, owned.Count);
                Boon boon = owned[index];
                owned.RemoveAt(index);

                int[] levels = boon.IsSkill ? _skillLevels : _ballLevels;
                levels[boon.Type]++;
                lines.Add((boon.IsSkill ? SkillNames[boon.Type] : BallNames[boon.Type] + " ball") + " Lv " + levels[boon.Type]);
            }
            Version++;
            return lines;
        }
    }
}
