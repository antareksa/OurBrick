using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BrickbreakerBase
{
    // Health as a bar with "HP current / max".
    public class HealthHUD : BaseHUD
    {
        public Image BackImage;
        // The fill; its right anchor is moved to the health fraction.
        public Image FillImage;
        public TMP_Text HealthText;

        protected override void Start()
        {
            base.Start();

            GameManager gm = GameManager.Instance;
            gm.OnHpChanged.AddListener(Refresh);
            Refresh(gm.GetHp());
        }

        private void Refresh(int hp)
        {
            int max = GameManager.Instance.GetMaxHp();
            FillImage.rectTransform.anchorMax = new Vector2(max > 0 ? Mathf.Clamp01(hp / (float)max) : 0f, 1f);
            HealthText.text = "HP " + hp + " / " + max;
        }
    }
}
