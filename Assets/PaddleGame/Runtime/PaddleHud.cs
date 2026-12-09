using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PaddleGame
{
    /// <summary>One choice card (boon, passive or deck copy to remove).</summary>
    [Serializable]
    public class HudCard
    {
        public Button Button;
        public TMP_Text Title;
        public TMP_Text Sub;
        /// <summary>Keyboard hint such as [1]; shown only where there is a keyboard.</summary>
        public TMP_Text Key;
        public Image Accent;
    }

    /// <summary>The always-on HUD in one layout. The phone one is compact; the PC one fills two side panels.</summary>
    [Serializable]
    public class HudView
    {
        public GameObject Root;
        public SegmentBar HpBar;
        public SegmentBar XpBar;
        public TMP_Text HpValue;
        public TMP_Text XpLabel;
        public TMP_Text XpValue;
        public TMP_Text PhaseText;
        public TMP_Text TimeText;
        public TMP_Text BallsText;
        public TMP_Text SkillsText;
        public TMP_Text PassivesText;
        public TMP_Text EffectsText;
        public Button PauseButton;
        /// <summary>PC status panel light and word (optional).</summary>
        public Image StatusLight;
        public TMP_Text StatusText;
    }

    /// <summary>
    /// HUD and the start, boon, passive, remove, pause and game over screens. The widgets are built
    /// into the scene by PaddleBuilder in the ReEnd style. A wide screen gets the PC layout.
    /// </summary>
    public class PaddleHud : MonoBehaviour
    {
        public HudView Phone;
        public HudView Desktop;
        public TMP_Text MessageText;

        public GameObject StartPanel;
        public Button StartButton;
        public TMP_Text StartHint;

        public GameObject BoonPanel;
        public HudCard[] BoonCards;

        public GameObject PassivePanel;
        public HudCard[] PassiveCards;

        public GameObject RemovePanel;
        public TMP_Text RemoveTitle;
        public HudCard[] RemoveCards;

        public GameObject PausePanel;
        public Button ResumeButton;
        public Button PauseRestartButton;
        public Button FullscreenButton;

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

        private static readonly Color SkillColor = new Color32(255, 212, 41, 255);
        private static readonly Color PassiveColor = new Color32(165, 94, 234, 255);
        private static readonly Color RemoveColor = new Color32(255, 71, 87, 255);

        private PaddleGameController _game;
        private int _deckVersion = -1;
        private float _messageTime;
        private bool _desktop;
        private bool _layoutKnown;
        private Rect _safeArea;
        private readonly StringBuilder _text = new StringBuilder();

        public bool IsDesktopLayout => _desktop;
        private HudView View => _desktop ? Desktop : Phone;
        private static bool HasKeyboard => !Application.isMobilePlatform;

        public void Bind(PaddleGameController game)
        {
            _game = game;
            StartButton.onClick.AddListener(game.Begin);
            RestartButton.onClick.AddListener(game.Begin);
            PauseRestartButton.onClick.AddListener(game.Begin);
            ResumeButton.onClick.AddListener(() => game.SetPaused(false));
            FullscreenButton.onClick.AddListener(game.ToggleFullscreen);
            Phone.PauseButton.onClick.AddListener(() => game.SetPaused(true));
            Desktop.PauseButton.onClick.AddListener(() => game.SetPaused(true));
            FullscreenButton.gameObject.SetActive(HasKeyboard);

            for (int i = 0; i < BoonCards.Length; i++)
            {
                int index = i;
                BoonCards[i].Button.onClick.AddListener(() => game.PickBoon(index));
            }
            for (int i = 0; i < PassiveCards.Length; i++)
            {
                int index = i;
                PassiveCards[i].Button.onClick.AddListener(() => game.PickPassive(index));
            }
            for (int i = 0; i < RemoveCards.Length; i++)
            {
                int index = i;
                RemoveCards[i].Button.onClick.AddListener(() => game.RemoveCopy(index));
            }

            StartHint.text = HasKeyboard
                ? "Move the mouse, or use A / D, to steer the paddle.\nESC pauses."
                : "Drag anywhere to move the paddle.";
            ApplyLayout(true);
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
            PassivePanel.SetActive(state == RunState.ChoosingPassive);
            RemovePanel.SetActive(state == RunState.Removing);
            PausePanel.SetActive(state == RunState.Paused);
            OverPanel.SetActive(state == RunState.GameOver);

            if (state == RunState.ChoosingBoon) ShowBoons();
            if (state == RunState.ChoosingPassive) ShowPassives();
            if (state == RunState.Removing) ShowRemove();
            if (state == RunState.Playing && _game.Elapsed <= 0f) { _messageTime = 0f; _deckVersion = -1; }
        }

        public void ShowGameOver(string reason)
        {
            OverText.text = "<color=#FF4757>" + reason.ToUpperInvariant() + "</color>\n\n" +
                "TIME      " + Clock(_game.Elapsed) + "\n" +
                "PHASE     " + _game.Phase + "\n" +
                "LEVEL     " + _game.Loadout.Level + "\n" +
                "BRICKS    " + _game.BricksDestroyed;
            ShowState();
        }

        // ---- Layout ----

        // A wide window gets the two side panels; a phone gets the compact top lines. The phone
        // layout also keeps clear of notches.
        private void ApplyLayout(bool force)
        {
            bool desktop = Screen.width >= Screen.height * 1.2f;
            Rect safe = Screen.safeArea;
            if (!force && _layoutKnown && desktop == _desktop && safe == _safeArea) return;

            _layoutKnown = true;
            _desktop = desktop;
            _safeArea = safe;
            Phone.Root.SetActive(!desktop);
            Desktop.Root.SetActive(desktop);

            // The canvas scales to a landscape reference on PC so the side panels keep a readable size;
            // the centred screens are shrunk to fit the shorter height.
            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler != null) scaler.referenceResolution = desktop ? new Vector2(1920f, 1080f) : new Vector2(1080f, 1920f);
            foreach (GameObject screen in new[] { StartPanel, BoonPanel, PassivePanel, RemovePanel, PausePanel, OverPanel })
            {
                screen.transform.GetChild(0).localScale = Vector3.one * (desktop ? 0.72f : 1f);
            }

            RectTransform rect = (RectTransform)Phone.Root.transform;
            rect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            rect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            bool keys = HasKeyboard;
            foreach (HudCard[] cards in new[] { BoonCards, PassiveCards, RemoveCards })
            {
                for (int i = 0; i < cards.Length; i++)
                {
                    cards[i].Key.enabled = keys;
                    cards[i].Key.text = "[" + (i + 1) + "]";
                }
            }
            _deckVersion = -1;
        }

        // ---- Choice screens ----

        private void ShowBoons()
        {
            Loadout loadout = _game.Loadout;
            for (int i = 0; i < BoonCards.Length; i++)
            {
                HudCard card = BoonCards[i];
                bool has = i < _game.Offers.Count;
                card.Button.gameObject.SetActive(has);
                if (!has) continue;

                Boon boon = _game.Offers[i];
                int owned = Count(boon);
                int level = boon.IsSkill ? loadout.SkillLevel((SkillType)boon.Type) : loadout.BallLevel((BallType)boon.Type);
                card.Title.text = (boon.IsSkill ? Loadout.SkillNames[boon.Type] : Loadout.BallNames[boon.Type] + " ball").ToUpperInvariant();
                card.Sub.text = (boon.IsSkill ? "SKILL" : "BALL") + "   LV " + level + "   IN DECK " + owned + "\n" +
                    (boon.IsSkill ? SkillHelp[boon.Type] : BallHelp[boon.Type]);
                card.Accent.color = boon.IsSkill ? SkillColor : PaddleGameController.BallColors[boon.Type];
            }
        }

        private void ShowPassives()
        {
            for (int i = 0; i < PassiveCards.Length; i++)
            {
                HudCard card = PassiveCards[i];
                bool has = i < _game.PassiveOffers.Count;
                card.Button.gameObject.SetActive(has);
                if (!has) continue;

                PassiveType type = _game.PassiveOffers[i];
                int level = _game.Loadout.PassiveLevel(type);
                card.Title.text = Loadout.PassiveNames[(int)type].ToUpperInvariant();
                card.Sub.text = (level == 0 ? "NEW" : "LV " + level + " > " + (level + 1)) + "\n" + PassiveHelp(type, level + 1);
                card.Accent.color = PassiveColor;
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

        private void ShowRemove()
        {
            bool skills = _game.RemovingSkill;
            IReadOnlyList<SkillType> skillDeck = _game.Loadout.Skills;
            IReadOnlyList<BallType> ballDeck = _game.Loadout.Balls;
            int count = skills ? skillDeck.Count : ballDeck.Count;

            RemoveTitle.text = "<color=#FFD429>" + (skills ? "SKILL" : "BALL") + " DECK IS FULL</color>\n<size=70%><color=#999999>Remove one card. You may remove the new one.</color></size>";
            for (int i = 0; i < RemoveCards.Length; i++)
            {
                HudCard card = RemoveCards[i];
                card.Button.gameObject.SetActive(i < count);
                if (i >= count) continue;

                string name = skills ? Loadout.SkillNames[(int)skillDeck[i]] : Loadout.BallNames[(int)ballDeck[i]];
                card.Title.text = name.ToUpperInvariant();
                // The newest card is the last one.
                card.Sub.text = i == count - 1 ? "NEWEST" : "";
                card.Accent.color = RemoveColor;
            }
        }

        // ---- Every frame ----

        public void Refresh()
        {
            ApplyLayout(false);
            PaddleConfig config = _game.Config;
            Loadout loadout = _game.Loadout;
            HudView view = View;

            float hpRatio = _game.Hp / config.MaxHp;
            view.HpBar.Set(hpRatio);
            view.HpValue.text = Mathf.CeilToInt(_game.Hp) + " / " + Mathf.RoundToInt(config.MaxHp);
            int needed = config.XpNeeded(loadout.Level);
            view.XpBar.Set(loadout.Xp / (float)needed);
            view.XpLabel.text = "LV " + loadout.Level;
            view.XpValue.text = loadout.Xp + " / " + needed;
            view.PhaseText.text = "PHASE " + _game.Phase;
            view.TimeText.text = Clock(_game.Elapsed);

            if (view.StatusLight != null)
            {
                bool critical = hpRatio <= 0.15f, low = hpRatio <= 0.3f;
                view.StatusLight.color = critical ? new Color32(255, 71, 87, 255) : low ? new Color32(255, 165, 2, 255) : new Color32(46, 213, 115, 255);
                view.StatusText.text = critical ? "CRITICAL" : low ? "CAUTION" : "ONLINE";
            }

            if (_deckVersion != loadout.Version)
            {
                _deckVersion = loadout.Version;
                view.BallsText.text = DeckText("BALLS", loadout.Balls.Count, config.DeckLimit, false);
                view.SkillsText.text = DeckText("SKILLS", loadout.Skills.Count, config.DeckLimit, true);
                view.PassivesText.text = PassiveText();
            }

            _text.Clear();
            if (_game.WideTime > 0f) _text.Append("WIDE ").Append(Mathf.CeilToInt(_game.WideTime)).Append("s   ");
            if (_game.FreezeTime > 0f) _text.Append("FREEZE ").Append(Mathf.CeilToInt(_game.FreezeTime)).Append("s   ");
            if (_game.FloorTime > 0f) _text.Append("FLOOR ").Append(Mathf.CeilToInt(_game.FloorTime)).Append('s');
            view.EffectsText.text = _text.ToString();

            if (_messageTime > 0f && _game.State == RunState.Playing) _messageTime -= Time.deltaTime;
            MessageText.enabled = _messageTime > 0f;
        }

        // Phone: "BALLS 3/5  Normal x3, Bomb". PC: a heading and one line per card type.
        private string DeckText(string title, int count, int limit, bool skills)
        {
            Loadout loadout = _game.Loadout;
            string separator = _desktop ? "\n" : ", ";
            _text.Clear();
            for (int type = 0; type < 5; type++)
            {
                int copies = Count(new Boon { IsSkill = skills, Type = type });
                if (copies == 0) continue;

                if (_text.Length > 0) _text.Append(separator);
                _text.Append(skills ? Loadout.SkillNames[type] : Loadout.BallNames[type]);
                if (copies > 1) _text.Append(" x").Append(copies);
                int level = skills ? loadout.SkillLevel((SkillType)type) : loadout.BallLevel((BallType)type);
                if (level > 1) _text.Append(_desktop ? "   LV " : " (Lv ").Append(level).Append(_desktop ? "" : ")");
            }
            return Heading(title, count, limit) + (_text.Length > 0 ? (_desktop ? "\n" : "  ") + _text : "");
        }

        private string PassiveText()
        {
            Loadout loadout = _game.Loadout;
            string separator = _desktop ? "\n" : ", ";
            _text.Clear();
            foreach (PassiveType type in loadout.Passives)
            {
                if (_text.Length > 0) _text.Append(separator);
                _text.Append(Loadout.PassiveNames[(int)type]);
                int level = loadout.PassiveLevel(type);
                if (level > 1) _text.Append(_desktop ? "   LV " : " (Lv ").Append(level).Append(_desktop ? "" : ")");
            }
            return Heading("PASSIVES", loadout.Passives.Count, _game.Config.MaxPassives) +
                (_text.Length > 0 ? (_desktop ? "\n" : "  ") + _text : "");
        }

        private string Heading(string title, int count, int limit) =>
            _desktop ? "<color=#FFD429>" + title + "  " + count + "/" + limit + "</color>" : title + " " + count + "/" + limit;

        private static string Clock(float seconds) => ((int)seconds / 60).ToString("00") + ":" + ((int)seconds % 60).ToString("00");
    }
}
