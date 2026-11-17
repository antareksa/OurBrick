using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BrickbreakerBase
{
    /// <summary>
    /// HUD warning while a boss is in danger (Story 006): "boss reaches the bottom in N waves",
    /// shown once the boss is within Config.BossDangerLeadWaves of the breach. The bricks flag
    /// themselves via BrickController.IsInDanger (set by BrickManager before play returns to
    /// Aiming), so this re-reads them on every state change. Display only. Lives on the
    /// always-active HudControllers object; WarningRoot is the backdrop and WarningText the text.
    /// </summary>
    public class BossWarningHUD : BaseHUD
    {
        public GameObject WarningRoot;
        public TMP_Text WarningText;

        private readonly List<BrickController> _bricks = new List<BrickController>();

        protected override void OnEnterState(GameState state)
        {
            if (WarningRoot == null) return;

            // No bricks to warn about on the menu / game over screens (a boss may still be in the grid).
            if (state == GameState.MainMenu || state == GameState.GameOver)
            {
                WarningRoot.SetActive(false);
                return;
            }

            Refresh();
        }

        private void Refresh()
        {
            GameManager gm = GameManager.Instance;
            BrickManager grid = gm.BrickManager;
            int soonest = int.MaxValue;

            grid.GetAllBricks(_bricks);
            foreach (BrickController brick in _bricks)
            {
                if (brick == null || !brick.IsBoss || brick.IsDead || !brick.IsInDanger) continue;

                // The boss breaches once it descends to the bottom row, one row per wave.
                soonest = Mathf.Min(soonest, brick.GridPosition.y - grid.BottomRow);
            }

            bool warn = soonest != int.MaxValue;
            WarningRoot.SetActive(warn);
            if (!warn) return;

            RunUpgradeConfig config = gm.UpgradeConfig;
            WarningText.color = config.BossWarningColor;
            WarningText.text = soonest <= 1
                ? config.BossWarningNextText
                : string.Format(config.BossWarningText, soonest);
        }
    }
}
