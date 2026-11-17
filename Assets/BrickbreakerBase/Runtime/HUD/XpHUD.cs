using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BrickbreakerBase
{
    /// <summary>
    /// HUD XP bar and character level (Story 006). Display only: refreshes whenever
    /// RunUpgradeState raises OnChanged (XP from a brick kill, a level-up, a run reset). Lives on
    /// the always-active HudControllers object.
    /// </summary>
    public class XpHUD : MonoBehaviour
    {
        public Image BackImage;

        /// <summary>The fill; its right anchor is moved to the XP fraction.</summary>
        public Image FillImage;

        public TMP_Text LevelText;
        public TMP_Text ProgressText;

        private RunUpgradeState _upgrades;

        private void Start()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.RunUpgrades == null) return;

            _upgrades = gm.RunUpgrades;
            BackImage.color = _upgrades.Config.XpBarBackColor;
            FillImage.color = _upgrades.Config.XpBarFillColor;

            _upgrades.OnChanged.AddListener(Refresh);
            Refresh();
        }

        private void OnDestroy()
        {
            if (_upgrades != null) _upgrades.OnChanged.RemoveListener(Refresh);
        }

        private void Refresh()
        {
            RunUpgradeConfig config = _upgrades.Config;
            int needed = config.GetXpToNextLevel(_upgrades.Level);
            bool hasThreshold = needed != int.MaxValue;
            float fraction = hasThreshold ? Mathf.Clamp01(_upgrades.Xp / (float)needed) : 0f;

            FillImage.rectTransform.anchorMax = new Vector2(fraction, 1f);
            LevelText.text = string.Format(config.XpLevelFormat, _upgrades.Level);
            ProgressText.text = hasThreshold ? string.Format(config.XpProgressFormat, _upgrades.Xp, needed) : "";
        }
    }
}
