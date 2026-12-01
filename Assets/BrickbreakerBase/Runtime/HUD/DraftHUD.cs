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

        /// <summary>Colour stripe along the card edge, tinted by rarity.</summary>
        public Image Accent;

        public TMP_Text NameText;

        /// <summary>Rarity, tinted like the accent.</summary>
        public TMP_Text KindText;

        /// <summary>Family level before and after the pick.</summary>
        public TMP_Text LevelText;

        public TMP_Text ChangeText;
    }

    /// <summary>Level-up screen: pick one of up to three cards. Display only.</summary>
    public class DraftHUD : MonoBehaviour
    {
        public GameObject PopupRoot;
        public TMP_Text TitleText;
        public DraftCard[] Cards;

        private PowerState _powers;

        private void Start()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Powers == null) return;

            _powers = gm.Powers;
            _powers.OnDraftOpened.AddListener(HandleDraftOpened);
            _powers.OnDraftClosed.AddListener(HandleDraftClosed);

            for (int i = 0; i < Cards.Length; i++)
            {
                int index = i;
                Cards[i].Button.onClick.AddListener(() => _powers.Pick(index));
            }
        }

        private void OnDestroy()
        {
            if (_powers == null) return;

            _powers.OnDraftOpened.RemoveListener(HandleDraftOpened);
            _powers.OnDraftClosed.RemoveListener(HandleDraftClosed);
        }

        private void HandleDraftOpened(IReadOnlyList<PowerOffer> offers)
        {
            TitleText.text = "LEVEL UP - PICK ONE";

            for (int i = 0; i < Cards.Length; i++)
            {
                DraftCard card = Cards[i];
                bool hasOffer = i < offers.Count;
                card.Button.gameObject.SetActive(hasOffer);
                if (!hasOffer) continue;

                PowerOffer offer = offers[i];
                PowerDefinition definition = offer.Definition;
                Color accent = _powers.Config.RarityColors[(int)offer.Rarity];
                int level = _powers.GetFamilyLevel(definition.Family);

                card.NameText.text = definition.Name;
                card.KindText.text = offer.Rarity.ToString().ToUpperInvariant();
                card.KindText.color = accent;
                card.Accent.color = accent;
                // General upgrades have no level cap, so no level is shown for them.
                card.LevelText.text = definition.Family == PowerFamily.General ? ""
                    : level == 0 ? "NEW" : "Lv " + level + " > " + (level + 1);
                card.ChangeText.text = string.Format(definition.Description, offer.Value);
            }

            PopupRoot.SetActive(true);
        }

        private void HandleDraftClosed()
        {
            PopupRoot.SetActive(false);
        }
    }
}
