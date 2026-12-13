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
        /// <summary>The description under the title.</summary>
        public TMP_Text Sub;
        /// <summary>The bar at the bottom of the card, such as BALL, LV 1.</summary>
        public TMP_Text Tag;
        /// <summary>Keyboard hint such as [1]; shown only where there is a keyboard.</summary>
        public TMP_Text Key;
        /// <summary>The colour block in the card art and the stripe along the top.</summary>
        public Image Accent;
        public Image Stripe;
        /// <summary>Buys a new card in this one's place (choice screens only).</summary>
        public Button Reroll;
        public TMP_Text RerollText;
    }

    /// <summary>The toast colours: a semantic colour per kind of notice.</summary>
    public static class Tone
    {
        public static readonly Color Info = new Color32(77, 168, 218, 255);
        public static readonly Color Good = new Color32(46, 213, 115, 255);
        public static readonly Color Warn = new Color32(255, 165, 2, 255);
        public static readonly Color Alert = new Color32(255, 71, 87, 255);
        public static readonly Color Brand = new Color32(255, 212, 41, 255);
    }

    /// <summary>One line of the loadout list: a diamond bullet, a name and a value on the right.</summary>
    [Serializable]
    public class HudRow
    {
        public GameObject Root;
        public TMP_Text Name;
        public TMP_Text Value;
    }

    /// <summary>A titled group of rows in the loadout panel, with a count such as 03/05.</summary>
    [Serializable]
    public class HudSection
    {
        public TMP_Text Heading;
        public TMP_Text Count;
        public HudRow[] Rows;
    }

    /// <summary>The always-on HUD: a status panel on the left and a loadout panel on the right.</summary>
    [Serializable]
    public class HudView
    {
        public GameObject Root;
        public SlimBar HpBar;
        public SlimBar XpBar;
        public TMP_Text HpValue;
        public TMP_Text XpLabel;
        public TMP_Text XpValue;
        public TMP_Text PhaseText;
        public TMP_Text CoinText;
        public TMP_Text TimeText;
        public HudSection Balls;
        public HudSection Skills;
        public HudSection Passives;
        public TMP_Text EffectsText;
        public Button PauseButton;
        /// <summary>The skill meter: label, value, bar, "next skill" line and the fire button.</summary>
        public TMP_Text SkillLabel;
        public TMP_Text SkillValue;
        public SlimBar SkillBar;
        public TMP_Text SkillHint;
        public Button SkillButton;
        public TMP_Text SkillButtonText;
        /// <summary>The ball and skill combos that are on.</summary>
        public TMP_Text ComboText;
        /// <summary>The event log text (newest line at the bottom).</summary>
        public TMP_Text LogText;
        /// <summary>The on-screen left and right arrows beside the field (phone).</summary>
        public HoldButton Left;
        public HoldButton Right;
        /// <summary>PC status panel light and word (optional).</summary>
        public Image StatusLight;
        public TMP_Text StatusText;
    }

    /// <summary>
    /// HUD and the start, boon, passive, remove, pause and game over screens. The widgets are built
    /// into the scene by PaddleBuilder in the ReEnd style. One landscape layout, for phone and PC.
    /// </summary>
    public class PaddleHud : MonoBehaviour
    {
        public HudView Hud;

        // The toast: a small see-through notice with a coloured left edge.
        public RectTransform ToastRoot;
        public CanvasGroup ToastGroup;
        public Image ToastBar;
        public TMP_Text ToastTitle;
        public TMP_Text ToastBody;

        public GameObject StartPanel;
        public Button StartButton;
        public TMP_Text StartHint;
        public HudCard[] CharacterCards;
        public TMP_Text CharacterInfo;
        public Button GalleryButton;
        public TMP_Text GalleryButtonText;

        // The gallery: every special-stage picture, dark until it has been cleared once.
        public GameObject GalleryPanel;
        public RectTransform GalleryGrid;
        public TMP_Text GalleryCount;
        public Button GalleryBack;
        public GameObject GalleryPreview;
        public Image GalleryPreviewImage;
        public TMP_Text GalleryPreviewTitle;
        public Button GalleryPreviewClose;

        public GameObject BoonPanel;
        public HudCard[] BoonCards;
        public TMP_Text BoonSubtitle;
        public Button BuyBallSlot;
        public TMP_Text BuyBallSlotText;
        public Button BuySkillSlot;
        public TMP_Text BuySkillSlotText;

        public GameObject PassivePanel;
        public HudCard[] PassiveCards;
        public TMP_Text PassiveSubtitle;
        public TMP_Text PassiveTitle;

        public GameObject RemovePanel;
        public TMP_Text RemoveTitle;
        public Button RemoveBuy;
        public TMP_Text RemoveBuyText;
        public HudCard[] RemoveCards;

        public GameObject PausePanel;
        public Button ResumeButton;
        public Button PauseRestartButton;
        public Button PauseMenuButton;
        public Button OverMenuButton;
        public Button FullscreenButton;

        public GameObject ChestPanel;
        public ChestWindow Chest;

        public GameObject OverPanel;
        public TMP_Text OverText;
        public Button RestartButton;

        private static readonly string[] BallHelp =
        {
            "Plain hit", "Damages neighbouring bricks", "Chains to nearby bricks",
            "Burns the brick over time", "Passes through bricks",
            "Splits into copies when it touches the paddle",
            "Hits harder with every wall bounce",
            "Becomes a random deck ball on every paddle touch",
            "Heals you for every brick it breaks", "Tiny balls orbit it and hit bricks",
            "Faster and harder with every hit", "Infects bricks; they hurt and spread when broken",
        };
        private static readonly string[] SkillHelp =
        {
            "Paddle fires upward once", "Strikes random bricks once", "Wider paddle for a while",
            "Bricks stop moving for a while", "No misses for a while",
            "Launches extra balls at once", "Pushes all bricks back up", "Hits the row nearest the paddle",
            "Marked bricks hurt each other when one breaks", "Plants mines that explode when broken",
            "Balls on the paddle fire a shockwave up",
        };

        private static readonly Color SkillColor = new Color32(255, 212, 41, 255);
        private static readonly Color PassiveColor = new Color32(165, 94, 234, 255);
        private static readonly Color RemoveColor = new Color32(255, 71, 87, 255);

        private PaddleGameController _game;
        private int _deckVersion = -1;
        private float _messageTime;
        private float _toastAge;
        private const int LogLines = 9;
        private readonly List<string> _log = new List<string>();
        private readonly List<Color> _logColors = new List<Color>();
        private bool _logDirty = true;
        private bool _cursorOn;
        private int _lastLevel = -1;
        private Vector2 _toastBase;
        private bool _layoutKnown;
        private Rect _safeArea;
        private readonly StringBuilder _text = new StringBuilder();

        private static bool HasKeyboard => !Application.isMobilePlatform;

        public void Bind(PaddleGameController game)
        {
            _game = game;
            StartButton.onClick.AddListener(game.Begin);
            RestartButton.onClick.AddListener(game.Begin);
            PauseRestartButton.onClick.AddListener(game.Begin);
            ResumeButton.onClick.AddListener(() => game.SetPaused(false));
            FullscreenButton.onClick.AddListener(game.ToggleFullscreen);
            Hud.PauseButton.onClick.AddListener(() => game.SetPaused(true));
            Hud.SkillButton.onClick.AddListener(game.UseReadySkill);
            FullscreenButton.gameObject.SetActive(HasKeyboard);
            // The arrows are for touch screens only (the Android app), not the Editor or PC.
            bool arrows = Application.isMobilePlatform;
            Hud.Left.gameObject.SetActive(arrows);
            Hud.Right.gameObject.SetActive(arrows);

            for (int i = 0; i < BoonCards.Length; i++)
            {
                int index = i;
                BoonCards[i].Button.onClick.AddListener(() => game.PickBoon(index));
                BoonCards[i].Reroll.onClick.AddListener(() => game.RerollBoon(index));
            }
            for (int i = 0; i < PassiveCards.Length; i++)
            {
                int index = i;
                PassiveCards[i].Button.onClick.AddListener(() => game.PickPassive(index));
                PassiveCards[i].Reroll.onClick.AddListener(() => game.RerollPassive(index));
            }
            for (int i = 0; i < CharacterCards.Length; i++)
            {
                int index = i;
                CharacterCards[i].Button.onClick.AddListener(() => game.SelectCharacter(index));
            }
            GalleryButton.onClick.AddListener(OpenGallery);
            GalleryBack.onClick.AddListener(CloseGallery);
            GalleryPreviewClose.onClick.AddListener(() => GalleryPreview.SetActive(false));
            PauseMenuButton.onClick.AddListener(game.ToMenu);
            OverMenuButton.onClick.AddListener(game.ToMenu);
            BuyBallSlot.onClick.AddListener(() => game.BuySlot(false));
            BuySkillSlot.onClick.AddListener(() => game.BuySlot(true));
            RemoveBuy.onClick.AddListener(() => game.BuySlot(game.RemovingSkill));
            for (int i = 0; i < RemoveCards.Length; i++)
            {
                int index = i;
                RemoveCards[i].Button.onClick.AddListener(() => game.RemoveCopy(index));
            }

            StartHint.text = HasKeyboard
                ? "Welcome back, Endministrator.\nSteer with the mouse or A / D. ESC pauses."
                : "Welcome back, Endministrator.\nDrag anywhere to steer the paddle.";
            _toastBase = ToastRoot.anchoredPosition;
            ApplyLayout(true);
            ShowState();
        }

        /// <summary>Shows a toast: a title in the tone colour, an optional line under it.</summary>
        public void Message(string title, string body, Color tone)
        {
            ToastTitle.text = title.ToUpperInvariant();
            ToastTitle.color = tone;
            ToastBar.color = tone;
            ToastBody.text = body;
            bool hasBody = !string.IsNullOrEmpty(body);
            ToastBody.gameObject.SetActive(hasBody);
            RectTransform titleRect = ToastTitle.rectTransform;
            titleRect.anchorMin = new Vector2(0f, hasBody ? 0.5f : 0f);
            _messageTime = 2f;
            _toastAge = 0f;

            string tag = tone == Tone.Info ? "DAT" : tone == Tone.Good ? "SEC" : tone == Tone.Warn ? "WRN" : tone == Tone.Alert ? "ERR" : "SYS";
            Log(tag, hasBody ? title + " - " + body : title, tone);
        }

        /// <summary>Adds a line to the event log: what the player did or what happened. Tag is SYS, DAT, SEC, WRN or ERR.</summary>
        public void Log(string tag, string text, Color tone)
        {
            _log.Add("[" + tag + "] " + text);
            _logColors.Add(tone);
            while (_log.Count > LogLines)
            {
                _log.RemoveAt(0);
                _logColors.RemoveAt(0);
            }
            _logDirty = true;
        }

        public void ClearLog()
        {
            _log.Clear();
            _logColors.Clear();
            _lastLevel = -1;
            _logDirty = true;
        }

        // Older lines are dimmer; a yellow block blinks after the newest, like a terminal cursor.
        private void DrawLog()
        {
            bool cursor = (int)(Time.unscaledTime * 2f) % 2 == 0;
            if (!_logDirty && cursor == _cursorOn) return;

            _logDirty = false;
            _cursorOn = cursor;
            _text.Clear();
            for (int i = 0; i < _log.Count; i++)
            {
                Color color = _logColors[i];
                color.a = i >= _log.Count - 2 ? 1f : 0.55f;
                _text.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(color)).Append('>').Append(_log[i]).Append("</color>\n");
            }
            _text.Append(cursor ? "<mark=#FFD429> </mark>" : " ");
            Hud.LogText.text = _text.ToString();
        }

        /// <summary>Shows the screen that belongs to the current run state.</summary>
        public void ShowState(bool animate = true)
        {
            RunState state = _game.State;
            if (state != RunState.Start) _galleryOpen = false;
            StartPanel.SetActive(state == RunState.Start && !_galleryOpen);
            GalleryPanel.SetActive(state == RunState.Start && _galleryOpen);
            BoonPanel.SetActive(state == RunState.ChoosingBoon);
            PassivePanel.SetActive(state == RunState.ChoosingPassive);
            RemovePanel.SetActive(state == RunState.Removing);
            PausePanel.SetActive(state == RunState.Paused);
            bool chest = state == RunState.Chest;
            bool chestOpening = chest && !ChestPanel.activeSelf;
            ChestPanel.SetActive(chest);
            if (chestOpening) Chest.Begin(_game);
            OverPanel.SetActive(state == RunState.GameOver);

            if (state == RunState.ChoosingBoon) ShowBoons(animate);
            if (state == RunState.ChoosingPassive) ShowPassives(animate);
            if (state == RunState.Removing) ShowRemove();
            if (state == RunState.Start) ShowStart();
        }

        /// <summary>A new run begins: forget the old log, toast and combo notices.</summary>
        public void ResetRun()
        {
            _messageTime = 0f;
            _deckVersion = -1;
            _activeCombos.Clear();
            ClearLog();
        }

        private bool _galleryOpen;

        public bool GalleryOpen => _galleryOpen;

        public void OpenGallery()
        {
            _galleryOpen = true;
            GalleryPreview.SetActive(false);
            FillGallery();
            ShowState(false);
        }

        public void CloseGallery()
        {
            _galleryOpen = false;
            ShowState(false);
        }

        // One thumbnail per picture. Locked ones show only a dark outline of the picture.
        private void FillGallery()
        {
            for (int i = GalleryGrid.childCount - 1; i >= 0; i--) Destroy(GalleryGrid.GetChild(i).gameObject);

            IReadOnlyList<StageDef> stages = SpecialStages.All;
            int unlocked = 0;
            foreach (StageDef stage in stages)
            {
                bool open = PaddleSave.IsUnlocked(stage.Id);
                if (open) unlocked++;

                GameObject cell = new GameObject(stage.Id, typeof(RectTransform), typeof(Image), typeof(Button));
                cell.transform.SetParent(GalleryGrid, false);
                Image frame = cell.GetComponent<Image>();
                frame.color = new Color32(30, 30, 30, 255);

                GameObject thumbObject = new GameObject("Thumb", typeof(RectTransform), typeof(Image));
                thumbObject.transform.SetParent(cell.transform, false);
                RectTransform thumbRect = (RectTransform)thumbObject.transform;
                thumbRect.anchorMin = Vector2.zero;
                thumbRect.anchorMax = Vector2.one;
                thumbRect.offsetMin = new Vector2(8f, 44f);
                thumbRect.offsetMax = new Vector2(-8f, -8f);
                Image thumb = thumbObject.GetComponent<Image>();
                thumb.sprite = stage.Thumb;
                thumb.preserveAspect = true;
                thumb.color = open ? Color.white : new Color32(22, 22, 22, 255);
                thumb.raycastTarget = false;

                GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                labelObject.transform.SetParent(cell.transform, false);
                RectTransform labelRect = (RectTransform)labelObject.transform;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = new Vector2(1f, 0f);
                labelRect.offsetMin = new Vector2(4f, 4f);
                labelRect.offsetMax = new Vector2(-4f, 40f);
                TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
                label.font = StartHint.font;
                label.fontSize = 20f;
                label.alignment = TextAlignmentOptions.Center;
                label.text = open ? stage.Title : "LOCKED";
                label.color = open ? (Color)new Color32(255, 212, 41, 255) : new Color32(120, 120, 120, 255);
                label.raycastTarget = false;

                StageDef shown = stage;
                cell.GetComponent<Button>().onClick.AddListener(() =>
                {
                    if (!PaddleSave.IsUnlocked(shown.Id)) return;
                    GalleryPreviewImage.sprite = shown.Thumb;
                    GalleryPreviewTitle.text = shown.Title;
                    GalleryPreview.SetActive(true);
                });
            }
            GalleryCount.text = stages.Count == 0
                ? "No pictures yet. Put PNG files in Resources/PaddleSpecial."
                : unlocked + " / " + stages.Count + " UNLOCKED   -   clear a special stage to unlock its picture";
        }

        // The main menu: one card per character, the selected one lit.
        private void ShowStart()
        {
            for (int i = 0; i < CharacterCards.Length; i++)
            {
                HudCard card = CharacterCards[i];
                CharacterDef def = Characters.All[i];
                bool selected = i == _game.CharacterIndex;
                card.Title.text = def.Name.ToUpperInvariant();
                card.Title.color = selected ? Color.white : new Color32(170, 170, 170, 255);
                card.Sub.text = Characters.DeckText(def) + "\n\n" + def.TraitText;
                card.Tag.text = selected ? "SELECTED" : "CHARACTER";
                Tint(card, selected ? def.Color : Color.Lerp(def.Color, new Color32(60, 60, 60, 255), 0.65f));
            }
            GalleryButtonText.text = "GALLERY  " + CountUnlocked() + "/" + SpecialStages.All.Count;
            CharacterDef current = _game.Character;
            CharacterInfo.text = "<color=#" + ColorUtility.ToHtmlStringRGB(current.Color) + ">" + current.Name.ToUpperInvariant() + "</color>   " + current.Tagline;
        }

        public void ShowGameOver(string reason)
        {
            Log("ERR", reason, Tone.Alert);
            OverText.text = "<color=#FF4757>" + reason.ToUpperInvariant() + "</color>\n\n" +
                "TIME      " + Clock(_game.Elapsed) + "\n" +
                "PHASE     " + _game.Phase + "\n" +
                "LEVEL     " + _game.Loadout.Level + "\n" +
                "BRICKS    " + _game.BricksDestroyed;
            ShowState();
        }

        // ---- Layout ----

        // Keeps the HUD clear of notches and rounded corners, and hides the key hints on a phone.
        private void ApplyLayout(bool force)
        {
            Rect safe = Screen.safeArea;
            if (!force && _layoutKnown && safe == _safeArea) return;

            _layoutKnown = true;
            _safeArea = safe;
            RectTransform rect = (RectTransform)Hud.Root.transform;
            rect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            rect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            bool keys = HasKeyboard;
            Transform hints = Hud.Root.transform.Find("Keys");
            if (hints != null) hints.gameObject.SetActive(keys);
            foreach (HudCard[] cards in new[] { BoonCards, PassiveCards, RemoveCards, CharacterCards })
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

        private void ShowBoons(bool animate)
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
                card.Sub.text = boon.IsSkill ? SkillHelp[boon.Type] : BallHelp[boon.Type];
                card.Tag.text = (boon.IsSkill ? "SKILL" : "BALL") + "  /  LV " + level + "  /  IN DECK " + owned;
                Tint(card, boon.IsSkill ? SkillColor : PaddleGameController.BallColors[boon.Type]);
            }
            if (animate) CenterRow(BoonCards, Mathf.Min(BoonCards.Length, _game.Offers.Count));
        }

        private void ShowPassives(bool animate)
        {
            PassiveTitle.text = _game.StartingPick ? "CHOOSE A PASSIVE" : "TARGET ELIMINATED";
            for (int i = 0; i < PassiveCards.Length; i++)
            {
                HudCard card = PassiveCards[i];
                bool has = i < _game.PassiveOffers.Count;
                card.Button.gameObject.SetActive(has);
                if (!has) continue;

                PassiveType type = _game.PassiveOffers[i];
                int level = _game.Loadout.PassiveLevel(type);
                card.Title.text = Loadout.PassiveNames[(int)type].ToUpperInvariant();
                card.Sub.text = PassiveHelp(type, level + 1);
                card.Tag.text = level == 0 ? "PASSIVE  /  NEW" : "PASSIVE  /  LV " + level + " > " + (level + 1);
                Tint(card, PassiveColor);
            }
            if (animate) CenterRow(PassiveCards, Mathf.Min(PassiveCards.Length, _game.PassiveOffers.Count));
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

        // Keeps the cards that are showing in the middle of the row.
        private static void CenterRow(HudCard[] cards, int visible)
        {
            if (cards.Length < 2) return;
            RectTransform first = (RectTransform)cards[0].Button.transform;
            float step = ((RectTransform)cards[1].Button.transform).anchoredPosition.x - first.anchoredPosition.x;
            if (step <= 0f) return;
            // The row was built centred on all slots; move each card as if only `visible` were there.
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform rect = (RectTransform)cards[i].Button.transform;
                // The cards rise in one after another; the resting height is the reveal's, not the moving rect's.
                UiReveal reveal = cards[i].Button.GetComponent<UiReveal>();
                float y = reveal != null ? reveal.Base.y : rect.anchoredPosition.y;
                Vector2 place = new Vector2((i - (visible - 1) * 0.5f) * step, y);
                rect.anchoredPosition = place;
                if (reveal != null) reveal.Play(place);
            }
        }

        private static void Tint(HudCard card, Color color)
        {
            card.Accent.color = color;
            card.Tag.color = color;
            if (card.Stripe != null) card.Stripe.color = color;
        }

        private static int CountUnlocked()
        {
            int n = 0;
            foreach (StageDef stage in SpecialStages.All) if (PaddleSave.IsUnlocked(stage.Id)) n++;
            return n;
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

            RemoveTitle.text = "<color=#FFD429>" + (skills ? "SKILL" : "BALL") + " DECK AT CAPACITY</color>\n<size=70%><color=#999999>Remove one card. The newest may be removed.</color></size>";
            for (int i = 0; i < RemoveCards.Length; i++)
            {
                HudCard card = RemoveCards[i];
                card.Button.gameObject.SetActive(i < count);
                if (i >= count) continue;

                string name = skills ? Loadout.SkillNames[(int)skillDeck[i]] : Loadout.BallNames[(int)ballDeck[i]];
                card.Title.text = name.ToUpperInvariant();
                // The newest card is the last one.
                card.Sub.text = "";
                card.Tag.text = i == count - 1 ? "NEWEST" : "IN DECK";
                Tint(card, RemoveColor);
            }
            CenterRow(RemoveCards, Mathf.Min(RemoveCards.Length, count));
        }

        // ---- Every frame ----

        public void Refresh()
        {
            ApplyLayout(false);
            PaddleConfig config = _game.Config;
            Loadout loadout = _game.Loadout;
            HudView view = Hud;

            float hpRatio = _game.Hp / _game.MaxHp;
            view.HpBar.Set(hpRatio);
            view.HpValue.text = Mathf.CeilToInt(_game.Hp) + " / " + Mathf.RoundToInt(_game.MaxHp);
            int needed = config.XpNeeded(loadout.Level);
            view.XpBar.Set(loadout.Xp / (float)needed);
            view.XpLabel.text = "LV " + loadout.Level;
            view.XpValue.text = loadout.Xp + " / " + needed;
            if (!_game.InSpecial) view.PhaseText.text = "PHASE " + _game.Phase;
            view.CoinText.text = "COIN " + _game.Coins;
            if (_game.InSpecial)
            {
                view.PhaseText.text = "SPECIAL";
                view.TimeText.text = Clock(Mathf.CeilToInt(_game.SpecialTime));
                view.TimeText.color = _game.SpecialTime <= 10f ? new Color32(255, 71, 87, 255) : new Color32(240, 240, 240, 255);
            }
            else
            {
                view.TimeText.text = Clock(_game.Elapsed);
                view.TimeText.color = new Color32(240, 240, 240, 255);
            }

            if (view.StatusLight != null)
            {
                bool critical = hpRatio <= 0.15f, low = hpRatio <= 0.3f;
                view.StatusLight.color = critical ? new Color32(255, 71, 87, 255) : low ? new Color32(255, 165, 2, 255) : new Color32(46, 213, 115, 255);
                view.StatusText.text = critical ? "CRITICAL" : low ? "CAUTION" : "ONLINE";
            }

            if (_deckVersion != loadout.Version)
            {
                _deckVersion = loadout.Version;
                FillDeck(view.Balls, "BALLS", loadout.Balls.Count, loadout.BallLimit, false);
                FillDeck(view.Skills, "SKILLS", loadout.Skills.Count, loadout.SkillLimit, true);
                FillPassives(view.Passives, config.MaxPassives);
            }

            RefreshSkillMeter(config);
            RefreshCombos(loadout);
            RefreshShop();

            _text.Clear();
            if (_game.BlastTime > 0f) _text.Append("BLAST ").Append(Mathf.CeilToInt(_game.BlastTime)).Append("s   ");
            if (_game.WideTime > 0f) _text.Append("WIDE ").Append(Mathf.CeilToInt(_game.WideTime)).Append("s   ");
            if (_game.FreezeTime > 0f) _text.Append("FREEZE ").Append(Mathf.CeilToInt(_game.FreezeTime)).Append("s   ");
            if (_game.FloorTime > 0f) _text.Append("FLOOR ").Append(Mathf.CeilToInt(_game.FloorTime)).Append('s');
            view.EffectsText.text = _text.ToString();

            UpdateToast();

            int level = loadout.Level;
            if (_lastLevel < 0) _lastLevel = level;
            else if (level > _lastLevel)
            {
                _lastLevel = level;
                Log("DAT", "Level " + level + " reached", Tone.Info);
            }
            DrawLog();
        }

        // The price tags and what can be afforded on the choice screens, updated as coins arrive.
        private void RefreshShop()
        {
            RunState state = _game.State;
            int coins = _game.Coins;
            if (state == RunState.ChoosingBoon)
            {
                BoonSubtitle.text = "Select one card to add to the deck.   <color=#FFD429>COIN " + coins + "</color>";
                string price = _game.RerollCost.ToString();
                foreach (HudCard card in BoonCards)
                {
                    card.RerollText.text = "REROLL  " + price;
                    card.Reroll.interactable = coins >= _game.RerollCost;
                }
                SlotButton(BuyBallSlot, BuyBallSlotText, "BALL", false, coins);
                SlotButton(BuySkillSlot, BuySkillSlotText, "SKILL", true, coins);
            }
            else if (state == RunState.ChoosingPassive)
            {
                bool start = _game.StartingPick;
                PassiveSubtitle.text = (start ? "Pick your first passive. Each card can be rerolled once, free." : "Select a passive.") +
                    (start ? "" : "   <color=#FFD429>COIN " + coins + "</color>");
                for (int i = 0; i < PassiveCards.Length; i++)
                {
                    HudCard card = PassiveCards[i];
                    bool used = start && _game.StartRerolled(i);
                    card.RerollText.text = start ? (used ? "REROLLED" : "REROLL  FREE") : "REROLL  " + _game.RerollCost;
                    card.Reroll.interactable = start ? !used : coins >= _game.RerollCost;
                }
            }
            else if (state == RunState.Removing)
            {
                SlotButton(RemoveBuy, RemoveBuyText, _game.RemovingSkill ? "SKILL" : "BALL", _game.RemovingSkill, coins);
            }
        }

        private void SlotButton(Button button, TMP_Text text, string deck, bool skills, int coins)
        {
            int cost = _game.Loadout.SlotCost(skills);
            text.text = cost < 0 ? deck + " DECK MAX" : "+1 " + deck + " SLOT  " + cost;
            button.interactable = cost >= 0 && coins >= cost;
        }

        private readonly System.Collections.Generic.HashSet<int> _activeCombos = new System.Collections.Generic.HashSet<int>();

        // The meter fills as bricks break; once full it shows the skill that will fire and waits for SPACE / the button.
        private void RefreshSkillMeter(PaddleConfig config)
        {
            HudView view = Hud;
            bool has = _game.Loadout.Skills.Count > 0;
            bool ready = _game.SkillReady;
            view.SkillBar.Set(ready ? 1f : _game.SkillCharge / (float)config.SkillMeterBricks);
            view.SkillValue.text = !has ? "NO SKILL" : ready ? "READY" : _game.SkillCharge + " / " + config.SkillMeterBricks;
            view.SkillValue.color = ready ? new Color32(0, 229, 255, 255) : new Color32(255, 212, 41, 255);
            view.SkillHint.text = ready ? "NEXT  " + Loadout.SkillNames[(int)_game.NextSkill].ToUpperInvariant()
                : has ? "BREAK BRICKS TO CHARGE" : "PICK A SKILL AT LEVEL UP";
            view.SkillButton.interactable = ready && _game.State == RunState.Playing;
            view.SkillButtonText.text = HasKeyboard ? "SKILL [SPACE]" : "SKILL";
        }

        // Combos switch on when both parts are in the decks; say so once in the log.
        private void RefreshCombos(Loadout loadout)
        {
            _text.Clear();
            for (int i = 0; i < Loadout.Combos.Length; i++)
            {
                bool on = loadout.ComboActive((ComboType)i);
                if (on)
                {
                    if (_text.Length > 0) _text.Append("  ");
                    _text.Append(Loadout.Combos[i].Name);
                    if (_activeCombos.Add(i))
                    {
                        Log("SYS", "Combo online: " + Loadout.Combos[i].Name, Tone.Good);
                        Message("Combo: " + Loadout.Combos[i].Name, Loadout.Combos[i].Text, Tone.Good);
                    }
                }
                else
                {
                    _activeCombos.Remove(i);
                }
            }
            Hud.ComboText.text = _text.Length > 0 ? "COMBO  " + _text : "";
        }

        // Fades in with a short slide from the right, holds, then fades out. Always a little see-through.
        private void UpdateToast()
        {
            if (_messageTime > 0f && _game.State == RunState.Playing)
            {
                _messageTime -= Time.deltaTime;
                _toastAge += Time.deltaTime;
            }
            float appear = Mathf.Clamp01(_toastAge / 0.25f);
            appear = 1f - (1f - appear) * (1f - appear) * (1f - appear);
            float vanish = Mathf.Clamp01(_messageTime / 0.4f);
            ToastGroup.alpha = 0.82f * appear * vanish;
            ToastRoot.anchoredPosition = _toastBase + new Vector2((1f - appear) * 40f, 0f);
        }

        // The heading with its count, then one row per card type the deck holds.
        private void FillDeck(HudSection section, string title, int count, int limit, bool skills)
        {
            Loadout loadout = _game.Loadout;
            Heading(section, title, count, limit);
            int row = 0;
            int kinds = skills ? Loadout.SkillNames.Length : Loadout.BallNames.Length;
            for (int type = 0; type < kinds && row < section.Rows.Length; type++)
            {
                int copies = Count(new Boon { IsSkill = skills, Type = type });
                if (copies == 0) continue;

                int level = skills ? loadout.SkillLevel((SkillType)type) : loadout.BallLevel((BallType)type);
                string detail = (copies > 1 ? "x" + copies : "") + (level > 1 ? (copies > 1 ? "   " : "") + "LV " + level : "");
                SetRow(section.Rows[row++], skills ? Loadout.SkillNames[type] : Loadout.BallNames[type], detail);
            }
            HideRest(section, row);
        }

        private void FillPassives(HudSection section, int limit)
        {
            Loadout loadout = _game.Loadout;
            Heading(section, "PASSIVES", loadout.Passives.Count, limit);
            int row = 0;
            foreach (PassiveType type in loadout.Passives)
            {
                if (row >= section.Rows.Length) break;

                int level = loadout.PassiveLevel(type);
                SetRow(section.Rows[row++], Loadout.PassiveNames[(int)type], level > 1 ? "LV " + level : "");
            }
            HideRest(section, row);
        }

        private static void Heading(HudSection section, string title, int count, int limit)
        {
            section.Heading.text = title;
            section.Count.text = count.ToString("00") + " / " + limit.ToString("00");
        }

        private static void SetRow(HudRow row, string name, string value)
        {
            row.Root.SetActive(true);
            row.Name.text = name;
            row.Name.color = new Color32(240, 240, 240, 255);
            row.Value.text = value;
        }

        // Unused rows are hidden; an empty list shows one muted line.
        private static void HideRest(HudSection section, int used)
        {
            for (int i = used; i < section.Rows.Length; i++) section.Rows[i].Root.SetActive(false);
            if (used > 0) return;

            HudRow empty = section.Rows[0];
            empty.Root.SetActive(true);
            empty.Name.text = "EMPTY";
            empty.Name.color = new Color32(153, 153, 153, 255);
            empty.Value.text = "";
        }

        private static string Clock(float seconds) => ((int)seconds / 60).ToString("00") + ":" + ((int)seconds % 60).ToString("00");
    }
}
