using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BrickbreakerBase
{
    /// <summary>HUD XP bar and character level. Display only.</summary>
    public class XpHUD : MonoBehaviour
    {
        public Image BackImage;

        /// <summary>The fill; its right anchor is moved to the XP fraction.</summary>
        public Image FillImage;

        public TMP_Text LevelText;
        public TMP_Text ProgressText;

        private PowerState _powers;

        private void Start()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Powers == null) return;

            _powers = gm.Powers;
            _powers.OnChanged.AddListener(Refresh);
            Refresh();
        }

        private void OnDestroy()
        {
            if (_powers != null) _powers.OnChanged.RemoveListener(Refresh);
        }

        private void Refresh()
        {
            float needed = _powers.Config.GetXpToNextLevel(_powers.Level);
            FillImage.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(_powers.Xp / needed), 1f);
            LevelText.text = "LV " + _powers.Level;
            ProgressText.text = _powers.Xp.ToString("0.#") + " / " + needed;
        }
    }
}
