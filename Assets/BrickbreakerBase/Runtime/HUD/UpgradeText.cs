using System.Globalization;
using System.Text;

namespace BrickbreakerBase
{
    /// <summary>
    /// Builds the "what the next level changes" text for a draft card from the upgrade's per-level
    /// values (UpgradeDefinition.Levels). Which value field means what depends on the upgrade (see
    /// UpgradeLevelValues), so labels are chosen per upgrade by its RunUpgradeConfig reference.
    /// An upgrade the config does not know gets no text.
    /// </summary>
    public static class UpgradeText
    {
        /// <summary>
        /// One line per value the offer changes: "Label: old > new" for an owned upgrade, or
        /// "Label: value" for a new one. Empty when nothing is known or nothing changes.
        /// </summary>
        public static string DescribeNextLevel(UpgradeOffer offer, RunUpgradeConfig config)
        {
            UpgradeDefinition def = offer.Definition;
            bool owned = offer.CurrentLevel > 0;
            UpgradeLevelValues prev = def.GetValues(offer.CurrentLevel);
            UpgradeLevelValues next = def.GetValues(offer.NextLevel);
            StringBuilder sb = new StringBuilder();

            if (def == config.ChainLightning)
            {
                Line(sb, "Arcs", owned, prev.Jumps, next.Jumps, "", "");
                Line(sb, "Damage", owned, prev.DamagePercent * 100f, next.DamagePercent * 100f, "", "%");
                Line(sb, "Reach", owned, prev.Radius, next.Radius, "", "");
            }
            else if (def == config.Area)
            {
                Line(sb, "Reach", owned, prev.Radius, next.Radius, "+", "");
                Line(sb, "Extra jumps", owned, prev.Jumps, next.Jumps, "+", "");
            }
            else if (def == config.Explode)
            {
                Line(sb, "Blast damage", owned, prev.Damage, next.Damage, "", "");
            }
            else if (def == config.RowBlast)
            {
                Line(sb, "Damage", owned, prev.Damage, next.Damage, "", "");
                Line(sb, "Blasts every", owned, prev.Interval, next.Interval, "", " hits");
            }
            else if (def == config.Barrier)
            {
                Line(sb, "Recharge", owned, prev.Interval, next.Interval, "", " waves");
            }
            else if (def == config.Vitality)
            {
                Line(sb, "Max HP", owned, prev.Amount, next.Amount, "+", "");
            }
            else if (def == config.Storm)
            {
                Line(sb, "Reach", owned, prev.Radius, next.Radius, "", "");
                Line(sb, "Damage", owned, prev.DamagePercent * 100f, next.DamagePercent * 100f, "", "%");
                AppendLine(sb, "Arcs to every brick in reach");
            }
            else if (def == config.Fortress)
            {
                Line(sb, "Charges", owned, prev.Amount, next.Amount, "", "");
                Line(sb, "Recharge", owned, prev.Interval, next.Interval, "", " waves");
                AppendLine(sb, "Saves you from a boss breach");
            }

            return sb.ToString();
        }

        // Adds a line only when the value changes (owned) or is non-zero (new).
        private static void Line(StringBuilder sb, string label, bool owned, float from, float to, string prefix, string suffix)
        {
            if (owned ? from == to : to == 0f) return;

            string text = label + ": ";
            if (owned) text += prefix + Format(from) + suffix + " > ";
            text += prefix + Format(to) + suffix;
            AppendLine(sb, text);
        }

        private static void AppendLine(StringBuilder sb, string text)
        {
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(text);
        }

        private static string Format(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
