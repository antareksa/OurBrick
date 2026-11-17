using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BrickbreakerBase
{
    /// <summary>The widgets of one draft card (built by HudBuilder).</summary>
    [Serializable]
    public class DraftCard
    {
        /// <summary>The whole card; tapping it picks the offer.</summary>
        public Button Button;

        /// <summary>Colour stripe along the card edge; tinted by kind (skill / passive / evolution).</summary>
        public Image Accent;

        public TMP_Text NameText;

        /// <summary>Kind tag (SKILL / PASSIVE / EVOLUTION), tinted like the accent.</summary>
        public TMP_Text KindText;

        /// <summary>Current -> next level, or the starting level for a new upgrade.</summary>
        public TMP_Text LevelText;

        /// <summary>What the next level changes (UpgradeText).</summary>
        public TMP_Text ChangeText;
    }

    /// <summary>
    /// Level-up draft screen (Story 006): up to 3 cards, each with name, kind, current -> next
    /// level and what the next level changes; tapping a card picks it. Display only: it listens to
    /// RunUpgradeState events and asks it to Pick. Lives on the always-active HudControllers
    /// object; PopupRoot is the panel.
    /// </summary>
    public class DraftHUD : MonoBehaviour
    {
        public GameObject PopupRoot;
        public TMP_Text TitleText;
        public DraftCard[] Cards;

        private RunUpgradeState _upgrades;
        private UpgradeDefinition[] _shown;

        private void Start()
        {
            // GameManager disables itself (leaving RunUpgrades null) when a reference is missing.
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.RunUpgrades == null) return;

            _upgrades = gm.RunUpgrades;
            _upgrades.DraftUiCount++;
            _shown = new UpgradeDefinition[Cards.Length];
            _upgrades.OnDraftOpened.AddListener(HandleDraftOpened);
            _upgrades.OnDraftClosed.AddListener(HandleDraftClosed);

            for (int i = 0; i < Cards.Length; i++)
            {
                int index = i;
                Cards[i].Button.onClick.AddListener(() => _upgrades.Pick(_shown[index]));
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
            RunUpgradeConfig config = _upgrades.Config;
            bool evolutionDraft = offers.Count > 0 && offers[0].EvolvesFrom != null;
            TitleText.text = evolutionDraft ? config.EvolutionDraftTitle : config.DraftTitle;

            for (int i = 0; i < Cards.Length; i++)
            {
                DraftCard card = Cards[i];
                bool hasOffer = i < offers.Count;
                card.Button.gameObject.SetActive(hasOffer);
                if (!hasOffer) continue;

                UpgradeOffer offer = offers[i];
                _shown[i] = offer.Definition;

                bool evolution = offer.EvolvesFrom != null;
                Color accent = evolution ? config.UiEvolutionColor
                    : offer.Definition.Kind == UpgradeKind.Skill ? config.UiSkillColor : config.UiPassiveColor;
                string kind = evolution ? config.EvolutionLabel
                    : offer.Definition.Kind == UpgradeKind.Skill ? config.SkillLabel : config.PassiveLabel;

                // Evolution offers read "Chain Lightning > Storm".
                card.NameText.text = evolution
                    ? offer.EvolvesFrom.DisplayName + " > " + offer.Definition.DisplayName
                    : offer.Definition.DisplayName;
                card.KindText.text = kind;
                card.KindText.color = accent;
                card.Accent.color = accent;
                card.LevelText.text = offer.CurrentLevel == 0
                    ? string.Format(config.DraftNewLevelFormat, offer.NextLevel)
                    : string.Format(config.DraftLevelFormat, offer.CurrentLevel, offer.NextLevel);
                card.ChangeText.text = UpgradeText.DescribeNextLevel(offer, config);
            }

            PopupRoot.SetActive(true);
        }

        private void HandleDraftClosed()
        {
            PopupRoot.SetActive(false);
        }
    }
}
