using System.Text;
using TMPro;
using UnityEngine;

namespace BrickbreakerBase
{
    /// <summary>
    /// Boss chest and evolution reveal banner (Story 006). Chest opened: what it gave (evolution
    /// draft or free draft, plus the coin bonus). Skill evolved: old -> new name. Display only: it
    /// listens to RunUpgradeState events. The banner stays up Config.ChestBannerSeconds, not
    /// counting while a draft is open (the draft covers it). Lives on the always-active
    /// HudControllers object; BannerRoot is the backdrop and BannerText the text.
    /// </summary>
    public class ChestHUD : MonoBehaviour
    {
        public GameObject BannerRoot;
        public TMP_Text BannerText;

        private RunUpgradeState _upgrades;
        private readonly StringBuilder _lines = new StringBuilder();
        private float _remaining;

        // Evolution chests announced and still waiting for their draft. The chest event does not say
        // which reward it queued, so it is read from RunUpgradeState.PendingEvolutions: more
        // pending than announced means this chest queued an evolution draft.
        private int _evolutionsAnnounced;

        private void Start()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.RunUpgrades == null) return;

            _upgrades = gm.RunUpgrades;
            BannerText.color = _upgrades.Config.ChestBannerColor;
            _upgrades.OnChestOpened.AddListener(HandleChestOpened);
            _upgrades.OnEvolved.AddListener(HandleEvolved);
            _upgrades.OnDraftOpened.AddListener(HandleDraftOpened);
            _upgrades.OnRunReset.AddListener(HandleRunReset);

            BannerRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_upgrades == null) return;

            _upgrades.OnChestOpened.RemoveListener(HandleChestOpened);
            _upgrades.OnEvolved.RemoveListener(HandleEvolved);
            _upgrades.OnDraftOpened.RemoveListener(HandleDraftOpened);
            _upgrades.OnRunReset.RemoveListener(HandleRunReset);
        }

        private void Update()
        {
            if (_remaining <= 0f || _upgrades.IsDraftOpen) return;

            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) BannerRoot.SetActive(false);
        }

        private void HandleChestOpened(Vector3 position, int coins)
        {
            RunUpgradeConfig config = _upgrades.Config;
            bool evolution = _upgrades.PendingEvolutions > _evolutionsAnnounced;
            if (evolution) _evolutionsAnnounced++;

            Show(string.Format(evolution ? config.ChestEvolutionText : config.ChestFreeDraftText, coins));
        }

        private void HandleEvolved(UpgradeDefinition from, UpgradeDefinition to)
        {
            Show(string.Format(_upgrades.Config.EvolvedText, from.DisplayName, to.DisplayName));
        }

        // A draft consumed one queued evolution (if it was one); keep the count in step.
        private void HandleDraftOpened(System.Collections.Generic.IReadOnlyList<UpgradeOffer> offers)
        {
            _evolutionsAnnounced = Mathf.Min(_evolutionsAnnounced, _upgrades.PendingEvolutions);
        }

        private void HandleRunReset()
        {
            _evolutionsAnnounced = 0;
            _remaining = 0f;
            _lines.Clear();
            BannerRoot.SetActive(false);
        }

        // Lines shown together (two chests in one shot) stack; a banner that already ran out starts fresh.
        private void Show(string line)
        {
            if (_remaining <= 0f) _lines.Clear();
            if (_lines.Length > 0) _lines.Append('\n');
            _lines.Append(line);

            BannerText.text = _lines.ToString();
            _remaining = _upgrades.Config.ChestBannerSeconds;
            BannerRoot.SetActive(true);
        }
    }
}
