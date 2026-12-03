using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PaddleGame
{
    /// <summary>HUD and the start, boon, remove and game over screens. The widgets are built into the scene by PaddleBuilder.</summary>
    public class PaddleHud : MonoBehaviour
    {
        public RectTransform HpFill;
        public TMP_Text HpText;
        public RectTransform XpFill;
        public TMP_Text XpText;
        public TMP_Text TimeText;
        public TMP_Text DeckText;
        public TMP_Text EffectsText;
        public TMP_Text MessageText;

        public GameObject StartPanel;
        public Button StartButton;

        public GameObject BoonPanel;
        public Button[] BoonButtons;
        public TMP_Text[] BoonLabels;

        public TMP_Text PassiveText;
        public GameObject PassivePanel;
        public Button[] PassiveButtons;
        public TMP_Text[] PassiveLabels;

        public GameObject RemovePanel;
        public TMP_Text RemoveTitle;
        public Button[] RemoveButtons;
        public TMP_Text[] RemoveLabels;

        public GameObject OverPanel;
        public TMP_Text OverText;
        public Button RestartButton;

        private static readonly string[] BallHelp =
        {
            "Plain hit", "Damages neighbouring bricks", "Chains to nearby bricks",
            "Burns the brick over time", "Passes through bricks",
        };
        private static readonly string[] SkillHelp =
        {
            "Paddle fires upward once", "Strikes random bricks once", "Wider paddle for a while",
            "Bricks stop moving for a while", "No misses for a while",
        };

        private PaddleGameController _game;
        private int _deckVersion = -1;
        private float _messageTime;

        public void Bind(PaddleGameController game)
        {
            _game = game;
            StartButton.onClick.AddListener(game.Begin);
            RestartButton.onClick.AddListener(game.Begin);
            for (int i = 0; i < BoonButtons.Length; i++)
            {
                int index = i;
                BoonButtons[i].onClick.AddListener(() => game.PickBoon(index));
            }
            for (int i = 0; i < PassiveButtons.Length; i++)
            {
                int index = i;
                PassiveButtons[i].onClick.AddListener(() => game.PickPassive(index));
            }
            for (int i = 0; i < RemoveButtons.Length; i++)
            {
                int index = i;
                RemoveButtons[i].onClick.AddListener(() => game.RemoveCopy(index));
            }
            ShowState();
        }

        public void Message(string text)
        {
            MessageText.text = text;
            _messageTime = 1.6f;
        }

        /// <summary>Shows the screen that belongs to the current run state.</summary>
        public void ShowState()
        {
            RunState state = _game.State;
            StartPanel.SetActive(state == RunState.Start);
            BoonPanel.SetActive(state == RunState.ChoosingBoon);
            RemovePanel.SetActive(state == RunState.Removing);
            OverPanel.SetActive(state == RunState.GameOver);
            PassivePanel.SetActive(state == RunState.ChoosingPassive);

            if (state == RunState.ChoosingBoon) ShowBoons();
            if (state == RunState.Removing) ShowRemove();
            if (state == RunState.ChoosingPassive) ShowPassives();
            if (state == RunState.Playing && _game.Elapsed <= 0f) { _messageTime = 0f; _deckVersion = -1; }
        }

        public void ShowGameOver(string reason)
        {
            OverText.text = "GAME OVER\n<size=55%>" + reason + "\n\nTime " + Clock(_game.Elapsed) +
                "\nLevel " + _game.Loadout.Level + "\nBricks " + _game.BricksDestroyed +
                "\nPhase " + _game.Phase + "</size>";
            ShowState();
        }

        private void ShowBoons()
        {
            Loadout loadout = _game.Loadout;
            for (int i = 0; i < BoonButtons.Length; i++)
            {
                bool has = i < _game.Offers.Count;
                BoonButtons[i].gameObject.SetActive(has);
                if (!has) continue;

                Boon boon = _game.Offers[i];
                int owned = Count(boon);
                string name = boon.IsSkill ? Loadout.SkillNames[boon.Type] : Loadout.BallNames[boon.Type] + " ball";
                int level = boon.IsSkill ? loadout.SkillLevel((SkillType)boon.Type) : loadout.BallLevel((BallType)boon.Type);
                BoonLabels[i].text = name + "\n<size=60%>" + (boon.IsSkill ? "SKILL" : "BALL") + "  Lv " + level +
                    "  in deck: " + owned + "\n" + (boon.IsSkill ? SkillHelp[boon.Type] : BallHelp[boon.Type]) + "</size>";
            }
        }

        private int Count(Boon boon)
        {
            int count = 0;
            if (boon.IsSkill)
            {
                foreach (SkillType type in _game.Loadout.Skills) if ((int)type == boon.Type) count++;
            }
            else
            {
                foreach (BallType type in _game.Loadout.Balls) if ((int)type == boon.Type) count++;
            }
            return count;
        }

        private void ShowPassives()
        {
            for (int i = 0; i < PassiveButtons.Length; i++)
            {
                bool has = i < _game.PassiveOffers.Count;
                PassiveButtons[i].gameObject.SetActive(has);
                if (!has) continue;

                PassiveType type = _game.PassiveOffers[i];
                int level = _game.Loadout.PassiveLevel(type);
                PassiveLabels[i].text = Loadout.PassiveNames[(int)type] + "\n<size=60%>" +
                    (level == 0 ? "NEW" : "Lv " + level + " > " + (level + 1)) + "\n" + PassiveHelp(type, level + 1) + "</size>";
            }
        }

        // What the passive does at the given level.
        private string PassiveHelp(PassiveType type, int level)
        {
            PaddleConfig c = _game.Config;
            int n = level - 1;
            switch (type)
            {
                case PassiveType.SweetSpot:
                    return "Centre hits deal x" + (c.SweetMultiplier + c.SweetMultiplierPerLevel * n).ToString("0.#") + " damage";
                case PassiveType.ComboHeat:
                    return "+1 damage per brick broken, up to +" + (c.ComboCap + c.ComboCapPerLevel * n);
                case PassiveType.Split:
                    return Percent(c.SplitChance + c.SplitChancePerLevel * n) + " to split on the paddle";
                case PassiveType.WallCharge:
                    return "Each wall bounce: +" + level + " on the next hit";
                case PassiveType.Echo:
                    return Percent(c.EchoChance + c.EchoChancePerLevel * n) + " a skill fires twice";
                default:
                    return Percent(c.ChainReactionChance + c.ChainReactionChancePerLevel * n) + " broken bricks explode (" +
                        (c.ChainReactionDamage + c.ChainReactionDamagePerLevel * n) + " damage)";
            }
        }

        private static string Percent(float share) => Mathf.RoundToInt(share * 100f) + "%";

        private string PassiveLine()
        {
            Loadout loadout = _game.Loadout;
            StringBuilder text = new StringBuilder();
            foreach (PassiveType type in loadout.Passives)
            {
                if (text.Length > 0) text.Append(", ");
                text.Append(Loadout.PassiveNames[(int)type]);
                int level = loadout.PassiveLevel(type);
                if (level > 1) text.Append(" (Lv ").Append(level).Append(')');
            }
            return DeckLine("PASSIVES", loadout.Passives.Count, _game.Config.MaxPassives, text.ToString());
        }

        private void ShowRemove()
        {
            bool skills = _game.RemovingSkill;
            IReadOnlyList<SkillType> skillDeck = _game.Loadout.Skills;
            IReadOnlyList<BallType> ballDeck = _game.Loadout.Balls;
            int count = skills ? skillDeck.Count : ballDeck.Count;

            RemoveTitle.text = (skills ? "SKILL" : "BALL") + " DECK IS FULL\n<size=60%>Tap one to remove</size>";
            for (int i = 0; i < RemoveButtons.Length; i++)
            {
                RemoveButtons[i].gameObject.SetActive(i < count);
                if (i >= count) continue;

                string name = skills ? Loadout.SkillNames[(int)skillDeck[i]] : Loadout.BallNames[(int)ballDeck[i]];
                // The newest card is the last one.
                RemoveLabels[i].text = name + (i == count - 1 ? "  (new)" : "");
            }
        }

        public void Refresh()
        {
            PaddleConfig config = _game.Config;
            Loadout loadout = _game.Loadout;

            HpFill.anchorMax = new Vector2(Mathf.Clamp01(_game.Hp / config.MaxHp), 1f);
            HpText.text = "HP " + Mathf.CeilToInt(_game.Hp) + " / " + Mathf.RoundToInt(config.MaxHp);
            int needed = config.XpNeeded(loadout.Level);
            XpFill.anchorMax = new Vector2(Mathf.Clamp01(loadout.Xp / (float)needed), 1f);
            XpText.text = "LV " + loadout.Level + "   " + loadout.Xp + " / " + needed;
            TimeText.text = "PHASE " + _game.Phase + "   " + Clock(_game.Elapsed);

            if (_deckVersion != loadout.Version)
            {
                _deckVersion = loadout.Version;
                DeckText.text = DeckLine("BALLS", loadout.Balls.Count, config.DeckLimit, DeckSummary(false)) + "\n" +
                    DeckLine("SKILLS", loadout.Skills.Count, config.DeckLimit, DeckSummary(true));
                PassiveText.text = PassiveLine();
            }

            StringBuilder effects = new StringBuilder();
            if (_game.WideTime > 0f) effects.Append("Wide ").Append(Mathf.CeilToInt(_game.WideTime)).Append("s   ");
            if (_game.FreezeTime > 0f) effects.Append("Freeze ").Append(Mathf.CeilToInt(_game.FreezeTime)).Append("s   ");
            if (_game.FloorTime > 0f) effects.Append("Floor ").Append(Mathf.CeilToInt(_game.FloorTime)).Append('s');
            EffectsText.text = effects.ToString();

            if (_messageTime > 0f && _game.State == RunState.Playing) _messageTime -= Time.deltaTime;
            MessageText.enabled = _messageTime > 0f;
        }

        private static string DeckLine(string title, int count, int limit, string summary) =>
            title + " " + count + "/" + limit + (summary.Length > 0 ? ":  " + summary : "");

        // "Normal x3 (Lv 2), Bomb"
        private string DeckSummary(bool skills)
        {
            Loadout loadout = _game.Loadout;
            StringBuilder text = new StringBuilder();
            for (int type = 0; type < 5; type++)
            {
                int count = Count(new Boon { IsSkill = skills, Type = type });
                if (count == 0) continue;

                if (text.Length > 0) text.Append(", ");
                text.Append(skills ? Loadout.SkillNames[type] : Loadout.BallNames[type]);
                if (count > 1) text.Append(" x").Append(count);
                int level = skills ? loadout.SkillLevel((SkillType)type) : loadout.BallLevel((BallType)type);
                if (level > 1) text.Append(" (Lv ").Append(level).Append(')');
            }
            return text.ToString();
        }

        private static string Clock(float seconds) => ((int)seconds / 60).ToString("00") + ":" + ((int)seconds % 60).ToString("00");
    }
}
