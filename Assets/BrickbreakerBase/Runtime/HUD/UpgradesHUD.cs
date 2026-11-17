using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BrickbreakerBase
{
    /// <summary>
    /// HUD rows of the upgrades owned this run (Story 006): one chip per slot, skills (Config.MaxSkills,
    /// design: 4) and passives (Config.MaxPassives, design: 3), each showing name and level, empty
    /// slots dimmed. Chips are created to match the config on refresh, like HealthHUD's pips.
    /// Slots keep the order upgrades were picked in, and an evolved skill takes the slot of the
    /// skill it replaced. Display only: refreshes on RunUpgradeState.OnChanged.
    /// </summary>
    public class UpgradesHUD : MonoBehaviour
    {
        public RectTransform SkillContainer;
        public RectTransform PassiveContainer;
        public Vector2 SlotSize = new Vector2(240f, 64f);

        private RunUpgradeState _upgrades;
        private readonly List<UpgradeDefinition> _skills = new List<UpgradeDefinition>();
        private readonly List<UpgradeDefinition> _passives = new List<UpgradeDefinition>();
        private readonly List<Image> _skillChips = new List<Image>();
        private readonly List<Image> _passiveChips = new List<Image>();

        private void Start()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.RunUpgrades == null) return;

            _upgrades = gm.RunUpgrades;
            _upgrades.OnChanged.AddListener(Refresh);
            Refresh();
        }

        private void OnDestroy()
        {
            if (_upgrades != null) _upgrades.OnChanged.RemoveListener(Refresh);
        }

        private void Refresh()
        {
            Sync(_skills, UpgradeKind.Skill);
            Sync(_passives, UpgradeKind.Passive);
            Draw(_skills, _skillChips, SkillContainer, _upgrades.Config.MaxSkills);
            Draw(_passives, _passiveChips, PassiveContainer, _upgrades.Config.MaxPassives);
        }

        // Brings a slot list in line with what is owned: drops upgrades that are gone (a run reset),
        // swaps an evolved-from skill for its evolution in place, then appends new ones. RunUpgradeState
        // exposes no list of owned upgrades, so candidates are the draft pool plus the evolved skills.
        private void Sync(List<UpgradeDefinition> slots, UpgradeKind kind)
        {
            RunUpgradeConfig config = _upgrades.Config;

            for (int i = slots.Count - 1; i >= 0; i--)
            {
                if (_upgrades.GetLevel(slots[i]) > 0) continue;

                UpgradeDefinition evolved = FindEvolution(slots[i]);
                if (evolved != null && _upgrades.GetLevel(evolved) > 0) slots[i] = evolved;
                else slots.RemoveAt(i);
            }

            foreach (UpgradeDefinition definition in config.Pool) TryAdd(slots, definition, kind);
            foreach (EvolutionRecipe recipe in config.Evolutions)
            {
                if (recipe != null) TryAdd(slots, recipe.Evolved, kind);
            }
        }

        private void TryAdd(List<UpgradeDefinition> slots, UpgradeDefinition definition, UpgradeKind kind)
        {
            if (definition == null || definition.Kind != kind || slots.Contains(definition)) return;
            if (_upgrades.GetLevel(definition) > 0) slots.Add(definition);
        }

        private UpgradeDefinition FindEvolution(UpgradeDefinition skill)
        {
            foreach (EvolutionRecipe recipe in _upgrades.Config.Evolutions)
            {
                if (recipe != null && recipe.Skill == skill) return recipe.Evolved;
            }
            return null;
        }

        private bool IsEvolved(UpgradeDefinition definition)
        {
            foreach (EvolutionRecipe recipe in _upgrades.Config.Evolutions)
            {
                if (recipe != null && recipe.Evolved == definition) return true;
            }
            return false;
        }

        private void Draw(List<UpgradeDefinition> slots, List<Image> chips, RectTransform container, int capacity)
        {
            RunUpgradeConfig config = _upgrades.Config;
            int count = Mathf.Max(capacity, slots.Count);

            while (chips.Count < count) chips.Add(CreateChip(container));

            for (int i = 0; i < chips.Count; i++)
            {
                Image chip = chips[i];
                chip.gameObject.SetActive(i < count);
                if (i >= count) continue;

                TMP_Text label = chip.GetComponentInChildren<TMP_Text>();
                if (i >= slots.Count)
                {
                    chip.color = config.EmptySlotColor;
                    label.text = config.EmptySlotLabel;
                    continue;
                }

                UpgradeDefinition definition = slots[i];
                int level = _upgrades.GetLevel(definition);
                Color tint = IsEvolved(definition) ? config.UiEvolutionColor
                    : definition.Kind == UpgradeKind.Skill ? config.UiSkillColor : config.UiPassiveColor;
                // Darkened so the white label stays readable on every accent colour.
                chip.color = new Color(tint.r * 0.55f, tint.g * 0.55f, tint.b * 0.55f, 1f);
                label.text = definition.DisplayName + "\n" +
                    (level >= definition.MaxLevel ? config.SlotMaxLabel : string.Format(config.SlotLevelFormat, level));
            }
        }

        private Image CreateChip(RectTransform container)
        {
            Image chip = UIFactory.CreateImage(container, "Slot", Color.white);
            chip.rectTransform.sizeDelta = SlotSize;

            TMP_Text label = UIFactory.CreateText(chip.transform, "Label", "", 24f, TextAlignmentOptions.Center, Color.white);
            UIFactory.SetAnchors(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(6f, 2f), new Vector2(-6f, -2f));
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 24f;
            return chip;
        }
    }
}
