using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BrickbreakerBase
{
    /// <summary>
    /// PLACEHOLDER level-up draft screen (Story 001): up to 3 buttons showing name + level. The
    /// real screen is Story 006. Display only: it listens to RunUpgradeState events and asks it
    /// to Pick. Lives on the always-active HudControllers object; PopupRoot is the panel.
    /// </summary>
    public class DraftHUD : MonoBehaviour
    {
        public GameObject PopupRoot;
        public Button[] OptionButtons;
        public TMP_Text[] OptionLabels;

        private RunUpgradeState _upgrades;
        private UpgradeDefinition[] _shown;

        private void Start()
        {
            // GameManager disables itself (leaving RunUpgrades null) when a reference is missing.
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.RunUpgrades == null) return;

            _upgrades = gm.RunUpgrades;
            _upgrades.DraftUiCount++;
            _shown = new UpgradeDefinition[OptionButtons.Length];
            _upgrades.OnDraftOpened.AddListener(HandleDraftOpened);
            _upgrades.OnDraftClosed.AddListener(HandleDraftClosed);

            for (int i = 0; i < OptionButtons.Length; i++)
            {
                int index = i;
                OptionButtons[i].onClick.AddListener(() => _upgrades.Pick(_shown[index]));
            }
        }

        private void OnDestroy()
        {
            if (_upgrades == null) return;

            _upgrades.DraftUiCount--;
            _upgrades.OnDraftOpened.RemoveListener(HandleDraftOpened);
            _upgrades.OnDraftClosed.RemoveListener(HandleDraftClosed);
        }

        private void HandleDraftOpened(IReadOnlyList<UpgradeOffer> offers)
        {
            for (int i = 0; i < OptionButtons.Length; i++)
            {
                bool hasOffer = i < offers.Count;
                OptionButtons[i].gameObject.SetActive(hasOffer);
                if (!hasOffer) continue;

                UpgradeOffer offer = offers[i];
                _shown[i] = offer.Definition;
                if (offer.EvolvesFrom != null)
                {
                    // Story 004 evolution offer, e.g. "Chain Lightning > Storm".
                    OptionLabels[i].text = "EVOLVE\n" + offer.EvolvesFrom.DisplayName + " > " + offer.Definition.DisplayName;
                    continue;
                }

                OptionLabels[i].text = offer.CurrentLevel == 0
                    ? offer.Definition.DisplayName + "\nNEW  Lv 1"
                    : offer.Definition.DisplayName + "\nLv " + offer.CurrentLevel + " > " + offer.NextLevel;
            }

            PopupRoot.SetActive(true);
        }

        private void HandleDraftClosed()
        {
            PopupRoot.SetActive(false);
        }
    }
}
