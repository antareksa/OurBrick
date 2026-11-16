using UnityEngine;

namespace BrickbreakerBase
{
    /// <summary>
    /// Row Blast skill (design/run-upgrades.md, "Skills"): every Nth ball hit damages every brick
    /// in the hit brick's row. Area (passive) widens it to adjacent rows. Added to every ball by
    /// LaunchManager.AddBall; the hit counter lives in RunUpgradeState so it is per run, shared by
    /// all balls, and cleared on restart. Does nothing while the skill is not owned.
    /// </summary>
    public class RowBlastHitEffect : BaseBallHitEffect
    {
        protected override void ResolveHit(BrickController brickController)
        {
            if (brickController == null) return;

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.RunUpgrades == null) return;

            RunUpgradeState upgrades = gm.RunUpgrades;
            RunUpgradeConfig config = upgrades.Config;

            int level = upgrades.GetLevel(config.RowBlast);
            if (level == 0) return;

            UpgradeLevelValues blast = config.RowBlast.GetValues(level);
            if (!upgrades.TryTriggerRowBlast(blast.Interval)) return;

            // Area's Jumps = extra rows on each side of the hit row.
            int extraRows = config.Area != null ? config.Area.GetValues(upgrades.GetLevel(config.Area)).Jumps : 0;
            int row = brickController.GridPosition.y;
            int hitCount = 0;

            for (int offset = -extraRows; offset <= extraRows; offset++)
            {
                // Fresh list per row; DamageBrick ignores bricks already killed by an Explode cascade.
                foreach (BrickController brick in gm.BrickManager.GetBricksInRow(row + offset))
                {
                    if (brick == null || brick.IsDead) continue;

                    brick.DamageBrick(blast.Damage);
                    hitCount++;
                }
            }

            // Feedback after all damage is applied: one bar per row in the blast that is on the
            // grid (an empty row inside the grid still flashes, so the reach is visible).
            BrickManager bricks = gm.BrickManager;
            for (int offset = -extraRows; offset <= extraRows; offset++)
            {
                int blastRow = row + offset;
                if (blastRow >= bricks.BottomRow && blastRow <= bricks.SpawnRow) upgrades.OnRowBlasted?.Invoke(blastRow);
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Editor and development builds only: never logs or allocates in a release build.
            if (config.LogUpgradeEffects)
            {
                int areaLevel = config.Area != null ? upgrades.GetLevel(config.Area) : 0;
                Debug.Log("[RowBlast] lvl " + level + " (+Area lvl " + areaLevel + "): hit #" +
                    upgrades.RowBlastHitTotal + " triggered (every " + Mathf.Max(1, blast.Interval) +
                    "), rows " + (row - extraRows) + ".." + (row + extraRows) + ", hit " + hitCount +
                    " bricks, damage " + blast.Damage);
            }
#endif
        }
    }
}
