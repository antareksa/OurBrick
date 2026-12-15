using UnityEngine;

namespace PaddleGame
{
    /// <summary>What a big brick does while it is alive. One per boss; kept simple.</summary>
    public enum BossAbility { Summon, Shield, Regen }

    public static class Bosses
    {
        private static readonly string[] Names = { "WARDEN", "MONOLITH", "HIVE", "SENTINEL", "BREAKER", "TITAN" };

        public static string Name(int index) => Names[index % Names.Length];

        /// <summary>The first three bosses show each ability in turn; after that it is random.</summary>
        public static BossAbility AbilityFor(int index) => index < 3 ? (BossAbility)index : (BossAbility)Random.Range(0, 3);

        public static string Text(BossAbility ability)
        {
            switch (ability)
            {
                case BossAbility.Summon: return "Calls bricks down on you";
                case BossAbility.Shield: return "Shields itself for a few seconds";
                default: return "Repairs itself";
            }
        }
    }
}
