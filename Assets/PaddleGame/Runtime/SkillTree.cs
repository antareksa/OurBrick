using System.Collections.Generic;
using UnityEngine;

namespace PaddleGame
{
    /// <summary>What a skill tree node does. Number perks add up over every owned node; unlock perks name a ball, passive or deck.</summary>
    public enum Perk
    {
        MaxHp, PaddleWidth, SkillMeter, DeckSlot, UpgradeCap, BallPity, Coins, Xp, ChestDrop, HealDrop, ReachDamage,
        RerollDiscount, SplitCap, Satellite, Multiball, SplitBallCopies, BombRadius, FireSeconds, VirusDamage, VirusSpread,
        VampireHeal, StartCoins, Phoenix, Regen,
        UnlockBall, UnlockPassive, UnlockDeck,
    }

    public enum NodeKind { Origin, Small, Notable, Deck, Capstone }

    public enum Lane { Spine, Pyro, Plague, Medic, Gambler, Swarm, Bridge }

    public class TreeNode
    {
        public string Id;
        public string Name;
        /// <summary>A few letters drawn inside the node (until there are icons).</summary>
        public string Short;
        public string Text;
        public NodeKind Kind;
        public Lane Lane;
        /// <summary>Position in the tree, in node-spacing units; the origin is at (0, -1).</summary>
        public Vector2 Position;
        public string[] Parents;
        public Perk Perk;
        public float Value;
        public int Arg;
        public int Cost;
        /// <summary>A capstone you cannot take together with this one.</summary>
        public string Exclusive;
    }

    /// <summary>
    /// The permanent skill tree: nodes, what is owned (kept between runs), and the bonuses the owned nodes
    /// give a run. Every node costs 0 for now; <see cref="CostOf"/> is the one place to change that.
    /// </summary>
    public static class SkillTree
    {
        private const string OwnedKey = "paddle.tree";
        private const string PointsKey = "paddle.points";

        /// <summary>When false (tests) every ball, passive and deck is unlocked.</summary>
        public static bool Gating = true;

        public static readonly List<TreeNode> Nodes = new List<TreeNode>();
        private static readonly Dictionary<string, TreeNode> ById = new Dictionary<string, TreeNode>();
        private static readonly HashSet<string> Owned = new HashSet<string>();
        private static readonly float[] Sums = new float[System.Enum.GetValues(typeof(Perk)).Length];
        private static readonly HashSet<BallType> Balls = new HashSet<BallType>();
        private static readonly HashSet<PassiveType> Passives = new HashSet<PassiveType>();
        private static readonly HashSet<int> Decks = new HashSet<int>();

        public static readonly Color[] LaneColors =
        {
            new Color32(200, 205, 215, 255), // spine
            new Color32(255, 140, 38, 255),  // pyro
            new Color32(120, 220, 90, 255),  // plague
            new Color32(255, 90, 110, 255),  // medic
            new Color32(255, 217, 77, 255),  // gambler
            new Color32(80, 190, 255, 255),  // swarm
            new Color32(190, 150, 255, 255), // bridge
        };

        public const string OriginId = "origin";

        static SkillTree()
        {
            Build();
            Load();
        }

        // ---- Data ----

        private static int CostOf(NodeKind kind) => 0; // balance later: small 1, notable 2, capstone 3, deck 4-5

        private static void Add(string id, string name, string shortText, string text, NodeKind kind, Lane lane, float x, float y,
            string parent, Perk perk, float value, int arg = 0, string exclusive = null)
        {
            string[] parents = parent.Split(',');
            TreeNode node = new TreeNode
            {
                Id = id, Name = name, Short = shortText, Text = text, Kind = kind, Lane = lane,
                Position = new Vector2(x, y), Parents = parents, Perk = perk, Value = value, Arg = arg,
                Cost = CostOf(kind), Exclusive = exclusive,
            };
            Nodes.Add(node);
            ById[id] = node;
        }

        private static void Build()
        {
            Nodes.Clear();
            ById.Clear();
            Nodes.Add(new TreeNode { Id = OriginId, Name = "Origin", Short = "", Text = "Where every path begins.", Kind = NodeKind.Origin, Lane = Lane.Spine, Position = new Vector2(0f, -1f), Parents = new string[0] });
            ById[OriginId] = Nodes[0];

            // Spine: general upgrades every deck wants.
            Add("s1", "Tough", "HP", "+10 max HP", NodeKind.Small, Lane.Spine, 1, 0, OriginId, Perk.MaxHp, 10);
            Add("s2", "Wide Paddle", "WID", "+5% paddle width", NodeKind.Small, Lane.Spine, 2, 0, "s1", Perk.PaddleWidth, 0.05f);
            Add("s3", "Quick Charge", "MTR", "The skill meter fills 1 brick sooner", NodeKind.Small, Lane.Spine, 3, 0, "s2", Perk.SkillMeter, 1);
            Add("s4", "Bigger Decks", "SLOT", "+1 slot in the ball deck and the skill deck", NodeKind.Notable, Lane.Spine, 4, 0, "s3", Perk.DeckSlot, 1);
            Add("s5", "Rubber Ball", "UNL", "Unlocks the Rubber ball in level-up cards", NodeKind.Notable, Lane.Spine, 5, 0, "s4", Perk.UnlockBall, 0, (int)BallType.Rubber);
            Add("s6", "Fast Learner", "EXP", "+10% EXP from bricks", NodeKind.Small, Lane.Spine, 6, 0, "s5", Perk.Xp, 0.1f);
            Add("s7", "Charge Ball", "UNL", "Unlocks the Charge ball in level-up cards", NodeKind.Notable, Lane.Spine, 7, 0, "s6", Perk.UnlockBall, 0, (int)BallType.Charge);
            Add("s8", "Wall Charge", "UNL", "Unlocks the Wall Charge passive", NodeKind.Notable, Lane.Spine, 8, 0, "s7", Perk.UnlockPassive, 0, (int)PassiveType.WallCharge);
            Add("s9", "Echo", "UNL", "Unlocks the Echo passive", NodeKind.Notable, Lane.Spine, 9, 0, "s8", Perk.UnlockPassive, 0, (int)PassiveType.Echo);
            Add("s10", "Mastery", "CAP", "Balls and skills can be upgraded to level 6", NodeKind.Capstone, Lane.Spine, 10, 0, "s9", Perk.UpgradeCap, 1);

            // Pyro: fire and bombs.
            Add("p1", "Long Flames", "FIRE", "Burning lasts 1 s longer", NodeKind.Small, Lane.Pyro, 1, 4, OriginId, Perk.FireSeconds, 1);
            Add("p2", "Bigger Blasts", "BOMB", "+10% bomb radius", NodeKind.Small, Lane.Pyro, 2, 4, "p1", Perk.BombRadius, 0.1f);
            Add("p3", "Chain Reaction", "UNL", "Unlocks the Chain Reaction passive", NodeKind.Notable, Lane.Pyro, 3, 4, "p2", Perk.UnlockPassive, 0, (int)PassiveType.ChainReaction);
            Add("p4", "PYRO", "", "Unlocks the Pyro deck: Normal, Bomb and Fire balls, with the Napalm combo on from the start", NodeKind.Deck, Lane.Pyro, 4, 4, "p3", Perk.UnlockDeck, 0, 1);
            Add("p5", "Slow Burn", "FIRE", "Burning lasts 1 s longer", NodeKind.Small, Lane.Pyro, 5, 4, "p4", Perk.FireSeconds, 1);
            Add("p6", "Big Bang", "BOMB", "+15% bomb radius", NodeKind.Small, Lane.Pyro, 6, 4, "p5", Perk.BombRadius, 0.15f);
            Add("pa", "Inferno", "FIRE", "Burning lasts 3 s longer. Pick one of the two", NodeKind.Capstone, Lane.Pyro, 7, 4.55f, "p6", Perk.FireSeconds, 3, 0, "pb");
            Add("pb", "Demolisher", "BOMB", "+30% bomb radius. Pick one of the two", NodeKind.Capstone, Lane.Pyro, 7, 3.45f, "p6", Perk.BombRadius, 0.3f, 0, "pa");

            // Plague: viruses.
            Add("g1", "Wider Spread", "SPR", "A virus jumps to 1 more brick", NodeKind.Small, Lane.Plague, 1, 2, OriginId, Perk.VirusSpread, 1);
            Add("g2", "Potent Virus", "DMG", "+1 virus damage", NodeKind.Small, Lane.Plague, 2, 2, "g1", Perk.VirusDamage, 1);
            Add("g3", "Virus Ball", "UNL", "Unlocks the Virus ball in level-up cards", NodeKind.Notable, Lane.Plague, 3, 2, "g2", Perk.UnlockBall, 0, (int)BallType.Virus);
            Add("g4", "PLAGUE", "", "Unlocks the Plague deck: Virus, Fire and Normal balls, burning bricks are also infected", NodeKind.Deck, Lane.Plague, 4, 2, "g3", Perk.UnlockDeck, 0, 5);
            Add("g5", "Outbreak", "SPR", "A virus jumps to 1 more brick", NodeKind.Small, Lane.Plague, 5, 2, "g4", Perk.VirusSpread, 1);
            Add("g6", "Strong Strain", "DMG", "+1 virus damage", NodeKind.Small, Lane.Plague, 6, 2, "g5", Perk.VirusDamage, 1);
            Add("ga", "Pandemic", "SPR", "A virus jumps to 2 more bricks. Pick one of the two", NodeKind.Capstone, Lane.Plague, 7, 2.55f, "g6", Perk.VirusSpread, 2, 0, "gb");
            Add("gb", "Toxin", "DMG", "+2 virus damage. Pick one of the two", NodeKind.Capstone, Lane.Plague, 7, 1.45f, "g6", Perk.VirusDamage, 2, 0, "ga");

            // Medic: health.
            Add("m1", "Thick Skin", "HP", "+10 max HP", NodeKind.Small, Lane.Medic, 1, -2, OriginId, Perk.MaxHp, 10);
            Add("m2", "Medkits", "HEAL", "+25% heal drops", NodeKind.Small, Lane.Medic, 2, -2, "m1", Perk.HealDrop, 0.25f);
            Add("m3", "Vampire Ball", "UNL", "Unlocks the Vampire ball in level-up cards", NodeKind.Notable, Lane.Medic, 3, -2, "m2", Perk.UnlockBall, 0, (int)BallType.Vampire);
            Add("m4", "MEDIC", "", "Unlocks the Medic deck: Normal, Normal and Vampire balls, +20 max HP, 20% fewer drops", NodeKind.Deck, Lane.Medic, 4, -2, "m3", Perk.UnlockDeck, 0, 2);
            Add("m5", "Lifesteal", "VAMP", "Vampire balls heal 0.5 more per brick", NodeKind.Small, Lane.Medic, 5, -2, "m4", Perk.VampireHeal, 0.5f);
            Add("m6", "Armor", "ARM", "A brick reaching the line does 1 less damage", NodeKind.Small, Lane.Medic, 6, -2, "m5", Perk.ReachDamage, 1);
            Add("ma", "Phoenix", "REV", "Once per run, revive at 30% HP instead of losing. Pick one of the two", NodeKind.Capstone, Lane.Medic, 7, -1.45f, "m6", Perk.Phoenix, 1, 0, "mb");
            Add("mb", "Regeneration", "REG", "Heal 3 HP at the start of every phase. Pick one of the two", NodeKind.Capstone, Lane.Medic, 7, -2.55f, "m6", Perk.Regen, 3, 0, "ma");

            // Gambler: coins and luck.
            Add("b1", "Pocket Change", "COIN", "+10% coins", NodeKind.Small, Lane.Gambler, 1, -4, OriginId, Perk.Coins, 0.1f);
            Add("b2", "Cheap Rerolls", "ROLL", "Rerolls cost 2 less", NodeKind.Small, Lane.Gambler, 2, -4, "b1", Perk.RerollDiscount, 2);
            Add("b3", "Gambler Ball", "UNL", "Unlocks the Gambler ball in level-up cards", NodeKind.Notable, Lane.Gambler, 3, -4, "b2", Perk.UnlockBall, 0, (int)BallType.Gambler);
            Add("b4", "GAMBLER", "", "Unlocks the Gambler deck: two Gambler balls and a Normal, coins are worth 50% more", NodeKind.Deck, Lane.Gambler, 4, -4, "b3", Perk.UnlockDeck, 0, 3);
            Add("b5", "Big Purse", "COIN", "+10% coins", NodeKind.Small, Lane.Gambler, 5, -4, "b4", Perk.Coins, 0.1f);
            Add("b6", "Treasure Sense", "BOX", "+50% chest drops", NodeKind.Small, Lane.Gambler, 6, -4, "b5", Perk.ChestDrop, 0.5f);
            Add("ba", "Jackpot", "BOX", "+100% chest drops. Pick one of the two", NodeKind.Capstone, Lane.Gambler, 7, -3.45f, "b6", Perk.ChestDrop, 1f, 0, "bb");
            Add("bb", "House Edge", "COIN", "Start every run with 40 coins. Pick one of the two", NodeKind.Capstone, Lane.Gambler, 7, -4.55f, "b6", Perk.StartCoins, 40, 0, "ba");

            // Swarm: many balls.
            Add("w1", "Extra Copies", "SPL", "Split balls throw 1 more copy", NodeKind.Small, Lane.Swarm, 1, -6, OriginId, Perk.SplitBallCopies, 1);
            Add("w2", "Split Passive", "UNL", "Unlocks the Split passive", NodeKind.Notable, Lane.Swarm, 2, -6, "w1", Perk.UnlockPassive, 0, (int)PassiveType.Split);
            Add("w3", "Split Ball", "UNL", "Unlocks the Split ball in level-up cards", NodeKind.Notable, Lane.Swarm, 3, -6, "w2", Perk.UnlockBall, 0, (int)BallType.Split);
            Add("w4", "SWARM", "", "Unlocks the Swarm deck: Satellite, Split and Normal balls, starts with the Multiball skill", NodeKind.Deck, Lane.Swarm, 4, -6, "w3", Perk.UnlockDeck, 0, 4);
            Add("w5", "Satellite Ball", "UNL", "Unlocks the Satellite ball in level-up cards", NodeKind.Notable, Lane.Swarm, 5, -6, "w4", Perk.UnlockBall, 0, (int)BallType.Satellite);
            Add("w6", "Salvo", "MUL", "Multiball launches 1 more ball", NodeKind.Small, Lane.Swarm, 6, -6, "w5", Perk.Multiball, 1);
            Add("wa", "Hive", "SPL", "Up to 10 more Split copies at once. Pick one of the two", NodeKind.Capstone, Lane.Swarm, 7, -5.45f, "w6", Perk.SplitCap, 10, 0, "wb");
            Add("wb", "Constellation", "SAT", "Satellite balls get 2 more orbiters. Pick one of the two", NodeKind.Capstone, Lane.Swarm, 7, -6.55f, "w6", Perk.Satellite, 2, 0, "wa");

            // Bridges: reachable from either neighbouring lane.
            Add("x1", "Toxic Smoke", "FIRE", "Burning lasts 1 s longer", NodeKind.Notable, Lane.Bridge, 5.5f, 3, "p5,g5", Perk.FireSeconds, 1);
            Add("x2", "Lucky Heal", "HEAL", "+25% heal drops", NodeKind.Notable, Lane.Bridge, 5.5f, -3, "m5,b5", Perk.HealDrop, 0.25f);
            Add("x3", "Lucky Draw", "BALL", "A ball drop is guaranteed 4 bricks sooner", NodeKind.Notable, Lane.Bridge, 5.5f, -5, "b5,w5", Perk.BallPity, 4);

            // Past the capstones: each lane goes on for three more nodes, whichever capstone you took.
            Add("pc1", "Fuel", "FIRE", "Burning lasts 1 s longer", NodeKind.Small, Lane.Pyro, 8, 4, "pa,pb", Perk.FireSeconds, 1);
            Add("pc2", "Shockwave", "BOMB", "+15% bomb radius", NodeKind.Small, Lane.Pyro, 9, 4, "pc1", Perk.BombRadius, 0.15f);
            Add("pc3", "Pyromaniac", "FIRE", "Burning lasts 2 s longer", NodeKind.Capstone, Lane.Pyro, 10, 4, "pc2", Perk.FireSeconds, 2);
            Add("gc1", "Mutation", "DMG", "+1 virus damage", NodeKind.Small, Lane.Plague, 8, 2, "ga,gb", Perk.VirusDamage, 1);
            Add("gc2", "Contagion", "SPR", "A virus jumps to 1 more brick", NodeKind.Small, Lane.Plague, 9, 2, "gc1", Perk.VirusSpread, 1);
            Add("gc3", "Plague Lord", "DMG", "+2 virus damage", NodeKind.Capstone, Lane.Plague, 10, 2, "gc2", Perk.VirusDamage, 2);
            Add("mc1", "Vigor", "HP", "+10 max HP", NodeKind.Small, Lane.Medic, 8, -2, "ma,mb", Perk.MaxHp, 10);
            Add("mc2", "Field Medic", "HEAL", "+25% heal drops", NodeKind.Small, Lane.Medic, 9, -2, "mc1", Perk.HealDrop, 0.25f);
            Add("mc3", "Immortal", "HP", "+20 max HP", NodeKind.Capstone, Lane.Medic, 10, -2, "mc2", Perk.MaxHp, 20);
            Add("bc1", "Loaded Dice", "COIN", "+15% coins", NodeKind.Small, Lane.Gambler, 8, -4, "ba,bb", Perk.Coins, 0.15f);
            Add("bc2", "Haggler", "ROLL", "Rerolls cost 3 less", NodeKind.Small, Lane.Gambler, 9, -4, "bc1", Perk.RerollDiscount, 3);
            Add("bc3", "Lady Luck", "BOX", "+50% chest drops", NodeKind.Capstone, Lane.Gambler, 10, -4, "bc2", Perk.ChestDrop, 0.5f);
            Add("wc1", "More Copies", "SPL", "Split balls throw 1 more copy", NodeKind.Small, Lane.Swarm, 8, -6, "wa,wb", Perk.SplitBallCopies, 1);
            Add("wc2", "Reinforcements", "MUL", "Multiball launches 1 more ball", NodeKind.Small, Lane.Swarm, 9, -6, "wc1", Perk.Multiball, 1);
            Add("wc3", "Endless Swarm", "SPL", "Up to 10 more Split copies at once", NodeKind.Capstone, Lane.Swarm, 10, -6, "wc2", Perk.SplitCap, 10);

            // The spine goes on.
            Add("s11", "Tougher", "HP", "+10 max HP", NodeKind.Small, Lane.Spine, 11, 0, "s10", Perk.MaxHp, 10);
            Add("s12", "Wider Still", "WID", "+5% paddle width", NodeKind.Small, Lane.Spine, 12, 0, "s11", Perk.PaddleWidth, 0.05f);
            Add("s13", "Overdrive", "MTR", "The skill meter fills 1 brick sooner", NodeKind.Capstone, Lane.Spine, 13, 0, "s12", Perk.SkillMeter, 1);

            // More bridges, early (next to the spine and between lanes) and late.
            Add("x4", "Gas Leak", "BOMB", "+10% bomb radius", NodeKind.Notable, Lane.Bridge, 2.5f, 3, "p2,g2", Perk.BombRadius, 0.1f);
            Add("x5", "Quick Study", "EXP", "+10% EXP from bricks", NodeKind.Notable, Lane.Bridge, 2.5f, 1, "s2,g2", Perk.Xp, 0.1f);
            Add("x6", "First Aid", "HEAL", "+25% heal drops", NodeKind.Notable, Lane.Bridge, 2.5f, -1, "s2,m2", Perk.HealDrop, 0.25f);
            Add("x7", "Pay Day", "COIN", "+10% coins", NodeKind.Notable, Lane.Bridge, 2.5f, -3, "m2,b2", Perk.Coins, 0.1f);
            Add("x8", "Hot Streak", "BALL", "A ball drop is guaranteed 3 bricks sooner", NodeKind.Notable, Lane.Bridge, 2.5f, -5, "b2,w2", Perk.BallPity, 3);
            Add("x9", "Wildfire Virus", "FIRE", "Burning lasts 1 s longer", NodeKind.Notable, Lane.Bridge, 9.5f, 3, "pc2,gc2", Perk.FireSeconds, 1);
            Add("x10", "Toxic Boost", "SPR", "A virus jumps to 1 more brick", NodeKind.Notable, Lane.Bridge, 9.5f, 1, "gc2,s9", Perk.VirusSpread, 1);
            Add("x11", "Treasure Medic", "BOX", "+25% chest drops", NodeKind.Notable, Lane.Bridge, 9.5f, -3, "mc2,bc2", Perk.ChestDrop, 0.25f);
            Add("x12", "Windfall", "COIN", "+10% coins", NodeKind.Notable, Lane.Bridge, 9.5f, -5, "bc2,wc2", Perk.Coins, 0.1f);
        }

        // ---- Lookup ----

        public static TreeNode Get(string id) => ById.TryGetValue(id, out TreeNode node) ? node : null;

        public static bool IsOwned(string id) => id == OriginId || Owned.Contains(id);

        public static int OwnedCount => Owned.Count;

        /// <summary>Skill points to spend. Nothing earns them yet, because every node is free.</summary>
        public static int Points
        {
            get => PlayerPrefs.GetInt(PointsKey, 0);
            private set { PlayerPrefs.SetInt(PointsKey, value); }
        }

        public static float Sum(Perk perk) => Sums[(int)perk];

        // ---- Unlocks ----

        public static bool BallUnlocked(BallType type)
        {
            if (!Gating) return true;
            switch (type)
            {
                case BallType.Normal: case BallType.Bomb: case BallType.Lightning: case BallType.Fire: case BallType.Pierce: return true;
                default: return Balls.Contains(type);
            }
        }

        public static bool PassiveUnlocked(PassiveType type)
        {
            if (!Gating) return true;
            return type == PassiveType.SweetSpot || type == PassiveType.ComboHeat || Passives.Contains(type);
        }

        public static bool DeckUnlocked(int index) => !Gating || index == 0 || Decks.Contains(index);

        /// <summary>The node that unlocks a deck, for the menu's "locked" hint.</summary>
        public static TreeNode DeckNode(int index)
        {
            foreach (TreeNode node in Nodes) if (node.Perk == Perk.UnlockDeck && node.Arg == index) return node;
            return null;
        }

        // ---- Buying ----

        public static bool Reachable(TreeNode node)
        {
            foreach (string parent in node.Parents) if (IsOwned(parent)) return true;
            return false;
        }

        /// <summary>Why the node cannot be bought, or null when it can.</summary>
        public static string BlockedReason(TreeNode node)
        {
            if (node.Kind == NodeKind.Origin || IsOwned(node.Id)) return "Owned";
            if (!Reachable(node)) return "Buy a node next to it first";
            if (node.Exclusive != null && IsOwned(node.Exclusive)) return "You took " + Get(node.Exclusive).Name + " instead";
            if (Points < node.Cost) return "Not enough points";
            return null;
        }

        public static bool Buy(string id)
        {
            TreeNode node = Get(id);
            if (node == null || BlockedReason(node) != null) return false;
            Points -= node.Cost;
            Owned.Add(id);
            Recompute();
            Save();
            return true;
        }

        /// <summary>Free respec: every node is refunded.</summary>
        public static void Reset()
        {
            int refund = 0;
            foreach (string id in Owned) refund += Get(id).Cost;
            Owned.Clear();
            Points += refund;
            Recompute();
            Save();
        }

        // ---- Saving ----

        private static void Load()
        {
            Owned.Clear();
            string list = PlayerPrefs.GetString(OwnedKey, "");
            foreach (string id in list.Split(','))
            {
                if (id.Length > 0 && ById.ContainsKey(id) && id != OriginId) Owned.Add(id);
            }
            Recompute();
        }

        private static void Save()
        {
            PlayerPrefs.SetString(OwnedKey, string.Join(",", Owned));
            PlayerPrefs.Save();
        }

        /// <summary>Re-reads the saved nodes (tests clear the save and call this).</summary>
        public static void Reload() => Load();

        private static void Recompute()
        {
            for (int i = 0; i < Sums.Length; i++) Sums[i] = 0f;
            Balls.Clear();
            Passives.Clear();
            Decks.Clear();
            foreach (string id in Owned)
            {
                TreeNode node = Get(id);
                switch (node.Perk)
                {
                    case Perk.UnlockBall: Balls.Add((BallType)node.Arg); break;
                    case Perk.UnlockPassive: Passives.Add((PassiveType)node.Arg); break;
                    case Perk.UnlockDeck: Decks.Add(node.Arg); break;
                    default: Sums[(int)node.Perk] += node.Value; break;
                }
            }
        }
    }
}
