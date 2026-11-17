using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BrickbreakerBase
{
    // Used by the editor prefab builder (Tools > Brickbreaker Base > Build Prefabs) to generate
    // the HUD prefab. Builds the whole UI and wires the HUD components to it: the in-game HUD (score,
    // wave, HP pips, coin + buy-ball buttons, skip buttons), the main menu, and the game-over
    // screen. Layout is in 1920x1080 reference pixels.
    public static class HudBuilder
    {
        private static readonly Color Light = Color.white;
        private static readonly Color Dim = new Color(0.8f, 0.85f, 0.95f, 1f);

        // ballCountText is handed back because the launcher (not a HUD) owns that label.
        public static void Build(Transform canvasRoot, out TMP_Text ballCountText)
        {
            // HUD components live on this always-active object, NOT on the panels below -- the
            // game HUD is switched off behind the main menu, and a disabled component can't react
            // to anything.
            GameObject controllers = new GameObject("HudControllers");
            controllers.transform.SetParent(canvasRoot, false);

            RectTransform gameHud = UIFactory.CreateRect("GameHUD", canvasRoot);
            UIFactory.Stretch(gameHud);

            ScoreHUD scoreHud = controllers.AddComponent<ScoreHUD>();
            HealthHUD healthHud = controllers.AddComponent<HealthHUD>();
            BallHUD ballHud = controllers.AddComponent<BallHUD>();

            // ---- Top-left: score + wave ----
            scoreHud.ScoreText = UIFactory.CreateText(gameHud, "Score", "SCORE 0", 44f, TextAlignmentOptions.TopLeft, Light);
            UIFactory.Anchor(scoreHud.ScoreText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(700f, 60f));

            scoreHud.WaveText = UIFactory.CreateText(gameHud, "Wave", "WAVE 1", 36f, TextAlignmentOptions.TopLeft, Dim);
            UIFactory.Anchor(scoreHud.WaveText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -90f), new Vector2(700f, 50f));

            // ---- Top-right: HP pips ----
            RectTransform pips = UIFactory.CreateRect("HealthPips", gameHud);
            UIFactory.Anchor(pips, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -35f), new Vector2(500f, 50f));

            HorizontalLayoutGroup pipLayout = pips.gameObject.AddComponent<HorizontalLayoutGroup>();
            pipLayout.spacing = 10f;
            pipLayout.childAlignment = TextAnchor.UpperRight;
            pipLayout.childControlWidth = false;
            pipLayout.childControlHeight = false;
            pipLayout.childForceExpandWidth = false;
            pipLayout.childForceExpandHeight = false;

            healthHud.PipContainer = pips;

            // ---- Bottom-left: coins + buy-ball buttons (stacked, so they stay clear of the field on 4:3 tablets) ----
            ballHud.CoinCountText = UIFactory.CreateText(gameHud, "Coin", "COIN 0", 40f, TextAlignmentOptions.BottomLeft, new Color(1f, 0.84f, 0.1f, 1f));
            UIFactory.Anchor(ballHud.CoinCountText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 280f), new Vector2(500f, 50f));

            ballHud.AddOneBallButton = UIFactory.CreateButton(gameHud, "BuyOne", "BUY 1", new Vector2(260f, 70f), out ballHud.AddOneBallLabel);
            UIFactory.Anchor((RectTransform)ballHud.AddOneBallButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 100f), new Vector2(260f, 70f));

            ballHud.AddSixBallButton = UIFactory.CreateButton(gameHud, "BuySix", "BUY 6", new Vector2(260f, 70f), out ballHud.AddSixBallLabel);
            UIFactory.Anchor((RectTransform)ballHud.AddSixBallButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 190f), new Vector2(260f, 70f));

            // ---- Bottom-right: skip buttons ----
            scoreHud.SkipWaveButton = UIFactory.CreateButton(gameHud, "SkipWave", "SKIP WAVE", new Vector2(260f, 70f), out TMP_Text skipWaveLabel);
            UIFactory.Anchor((RectTransform)scoreHud.SkipWaveButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 190f), new Vector2(260f, 70f));

            scoreHud.SkipShotButton = UIFactory.CreateButton(gameHud, "SkipShot", "SKIP SHOT", new Vector2(260f, 70f), out TMP_Text skipShotLabel);
            UIFactory.Anchor((RectTransform)scoreHud.SkipShotButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 100f), new Vector2(260f, 70f));

            // ---- Bottom-center: "xN" balls left to fire ----
            ballCountText = UIFactory.CreateText(gameHud, "BallCount", "x0", 44f, TextAlignmentOptions.Center, Light);
            UIFactory.Anchor(ballCountText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(300f, 60f));

            // ---- Top, under score/wave: XP bar + level (Story 006) ----
            XpHUD xpHud = controllers.AddComponent<XpHUD>();

            xpHud.LevelText = UIFactory.CreateText(gameHud, "XpLevel", "LV 1", 34f, TextAlignmentOptions.MidlineLeft, Light);
            UIFactory.Anchor(xpHud.LevelText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -150f), new Vector2(150f, 42f));

            xpHud.BackImage = UIFactory.CreateImage(gameHud, "XpBar", Color.white);
            UIFactory.SetAnchors(xpHud.BackImage.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(200f, -192f), new Vector2(-40f, -150f));

            xpHud.FillImage = UIFactory.CreateImage(xpHud.BackImage.transform, "Fill", Color.white);
            UIFactory.SetAnchors(xpHud.FillImage.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            xpHud.ProgressText = UIFactory.CreateText(xpHud.BackImage.transform, "Progress", "", 26f, TextAlignmentOptions.Center, Light);
            UIFactory.Stretch(xpHud.ProgressText.rectTransform);

            // ---- Top, under the XP bar: owned skills (4) and passives (3) ----
            UpgradesHUD upgradesHud = controllers.AddComponent<UpgradesHUD>();
            upgradesHud.SkillContainer = CreateSlotRow(gameHud, "SkillSlots", -205f);
            upgradesHud.PassiveContainer = CreateSlotRow(gameHud, "PassiveSlots", -279f);

            // ---- Top, under the slots: boss danger warning and chest / evolution banner (hidden until needed) ----
            BossWarningHUD bossWarningHud = controllers.AddComponent<BossWarningHUD>();
            bossWarningHud.WarningRoot = CreateBanner(gameHud, "BossWarning", -360f, 64f, 34f, out bossWarningHud.WarningText);

            ChestHUD chestHud = controllers.AddComponent<ChestHUD>();
            chestHud.BannerRoot = CreateBanner(gameHud, "ChestBanner", -440f, 110f, 38f, out chestHud.BannerText);

            // ---- Main menu (drawn above the game HUD) ----
            Image menuPanel = UIFactory.CreatePanel(canvasRoot, "MainMenu");

            TMP_Text title = UIFactory.CreateText(menuPanel.transform, "Title", "BRICK BREAKER", 110f, TextAlignmentOptions.Center, Light);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1400f, 140f));

            Button startButton = UIFactory.CreateButton(menuPanel.transform, "Start", "START", new Vector2(380f, 90f), out TMP_Text startLabel);
            UIFactory.Anchor((RectTransform)startButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(380f, 90f));

            Button quitButton = UIFactory.CreateButton(menuPanel.transform, "Quit", "QUIT", new Vector2(380f, 90f), out TMP_Text quitLabel);
            UIFactory.Anchor((RectTransform)quitButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(380f, 90f));

            // ---- Game over ----
            Image overPanel = UIFactory.CreatePanel(canvasRoot, "GameOver");

            TMP_Text overTitle = UIFactory.CreateText(overPanel.transform, "Title", "GAME OVER", 100f, TextAlignmentOptions.Center, Light);
            UIFactory.Anchor(overTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1400f, 130f));

            TMP_Text score = CreateStatLine(overPanel.transform, "Score", 170f);
            TMP_Text wave = CreateStatLine(overPanel.transform, "Wave", 110f);
            TMP_Text time = CreateStatLine(overPanel.transform, "Time", 50f);
            TMP_Text bricks = CreateStatLine(overPanel.transform, "Bricks", -10f);

            // Story 006: saved bests and the new-unlock message, between the run stats and the buttons.
            TMP_Text bestScore = CreateStatLine(overPanel.transform, "BestScore", -90f);
            TMP_Text bestWave = CreateStatLine(overPanel.transform, "BestWave", -150f);

            TMP_Text newUnlock = UIFactory.CreateText(overPanel.transform, "NewUnlock", "", 52f, TextAlignmentOptions.Center, new Color(1f, 0.84f, 0.1f, 1f));
            UIFactory.Anchor(newUnlock.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -225f), new Vector2(1000f, 70f));
            newUnlock.enableAutoSizing = true;
            newUnlock.fontSizeMin = 28f;
            newUnlock.fontSizeMax = 52f;
            newUnlock.fontStyle = FontStyles.Bold;

            Button restartButton = UIFactory.CreateButton(overPanel.transform, "Restart", "RESTART", new Vector2(340f, 90f), out TMP_Text restartLabel);
            UIFactory.Anchor((RectTransform)restartButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-200f, -340f), new Vector2(340f, 90f));

            Button menuButton = UIFactory.CreateButton(overPanel.transform, "Menu", "MENU", new Vector2(340f, 90f), out TMP_Text menuLabel);
            UIFactory.Anchor((RectTransform)menuButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(200f, -340f), new Vector2(340f, 90f));

            // ---- Level-up draft (Story 006): three tall cards stacked vertically so they fit portrait and landscape ----
            Image draftPanel = UIFactory.CreatePanel(canvasRoot, "LevelUpDraft");

            DraftHUD draftHud = controllers.AddComponent<DraftHUD>();
            draftHud.PopupRoot = draftPanel.gameObject;
            draftHud.TitleText = UIFactory.CreateText(draftPanel.transform, "Title", "", 70f, TextAlignmentOptions.Center, Light);
            UIFactory.Anchor(draftHud.TitleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 440f), new Vector2(1000f, 100f));
            draftHud.TitleText.enableAutoSizing = true;
            draftHud.TitleText.fontSizeMin = 36f;
            draftHud.TitleText.fontSizeMax = 70f;

            draftHud.Cards = new DraftCard[3];
            for (int i = 0; i < 3; i++)
            {
                draftHud.Cards[i] = CreateDraftCard(draftPanel.transform, i, (1 - i) * 250f);
            }

            draftPanel.gameObject.SetActive(false);

            // ---- Menu + game-over controllers ----
            MainMenuHUD mainMenuHud = controllers.AddComponent<MainMenuHUD>();
            mainMenuHud.PopupRoot = menuPanel.gameObject;
            mainMenuHud.GameHudRoot = gameHud.gameObject;
            mainMenuHud.StartButton = startButton;
            mainMenuHud.QuitButton = quitButton;

            GameOverHUD gameOverHud = controllers.AddComponent<GameOverHUD>();
            gameOverHud.PopupRoot = overPanel.gameObject;
            gameOverHud.RestartButton = restartButton;
            gameOverHud.MenuButton = menuButton;
            gameOverHud.MainMenuHUD = mainMenuHud;
            gameOverHud.TotalScoreText = score;
            gameOverHud.TotalWaveText = wave;
            gameOverHud.DurationText = time;
            gameOverHud.TotalBricksDestroyedText = bricks;
            gameOverHud.BestScoreText = bestScore;
            gameOverHud.BestWaveText = bestWave;
            gameOverHud.NewUnlockText = newUnlock;

            overPanel.gameObject.SetActive(false);
        }

        // A left-aligned row of upgrade slot chips; UpgradesHUD fills it.
        private static RectTransform CreateSlotRow(Transform parent, string name, float y)
        {
            RectTransform row = UIFactory.CreateRect(name, parent);
            UIFactory.Anchor(row, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, y), new Vector2(1000f, 64f));

            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return row;
        }

        // A top-center text banner on a dark backdrop, inactive until its HUD shows it. Returns the backdrop.
        private static GameObject CreateBanner(Transform parent, string name, float y, float height, float fontSize, out TMP_Text text)
        {
            Image backdrop = UIFactory.CreateImage(parent, name, new Color(0f, 0f, 0f, 0.65f));
            UIFactory.Anchor(backdrop.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1000f, height));

            text = UIFactory.CreateText(backdrop.transform, "Text", "", fontSize, TextAlignmentOptions.Center, Light);
            UIFactory.SetAnchors(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 4f), new Vector2(-12f, -4f));
            text.enableAutoSizing = true;
            text.fontSizeMin = 20f;
            text.fontSizeMax = fontSize;
            text.fontStyle = FontStyles.Bold;

            backdrop.gameObject.SetActive(false);
            return backdrop.gameObject;
        }

        // One draft card (880x230): accent stripe on the left; name on top, kind + level below it,
        // then what the next level changes. The Button's own empty label is left unused.
        private static DraftCard CreateDraftCard(Transform parent, int index, float y)
        {
            DraftCard card = new DraftCard();
            card.Button = UIFactory.CreateButton(parent, "Card" + index, "", new Vector2(880f, 230f), out TMP_Text unusedLabel);
            UIFactory.Anchor((RectTransform)card.Button.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(880f, 230f));
            Transform cardRoot = card.Button.transform;

            card.Accent = UIFactory.CreateImage(cardRoot, "Accent", Color.white);
            UIFactory.SetAnchors(card.Accent.rectTransform, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(16f, 0f));

            card.NameText = UIFactory.CreateText(cardRoot, "Name", "", 44f, TextAlignmentOptions.MidlineLeft, Light);
            UIFactory.SetAnchors(card.NameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(40f, -64f), new Vector2(-24f, -8f));
            card.NameText.enableAutoSizing = true;
            card.NameText.fontSizeMin = 24f;
            card.NameText.fontSizeMax = 44f;
            card.NameText.fontStyle = FontStyles.Bold;

            card.KindText = UIFactory.CreateText(cardRoot, "Kind", "", 28f, TextAlignmentOptions.MidlineLeft, Dim);
            UIFactory.SetAnchors(card.KindText.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(40f, -104f), new Vector2(0f, -66f));
            card.KindText.fontStyle = FontStyles.Bold;

            card.LevelText = UIFactory.CreateText(cardRoot, "Level", "", 28f, TextAlignmentOptions.MidlineRight, Light);
            UIFactory.SetAnchors(card.LevelText.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(0f, -104f), new Vector2(-24f, -66f));

            card.ChangeText = UIFactory.CreateText(cardRoot, "Change", "", 28f, TextAlignmentOptions.TopLeft, Dim);
            UIFactory.SetAnchors(card.ChangeText.rectTransform, Vector2.zero, new Vector2(1f, 1f), new Vector2(40f, 8f), new Vector2(-24f, -110f));
            card.ChangeText.enableAutoSizing = true;
            card.ChangeText.fontSizeMin = 18f;
            card.ChangeText.fontSizeMax = 28f;

            return card;
        }

        private static TMP_Text CreateStatLine(Transform parent, string name, float y)
        {
            TMP_Text line = UIFactory.CreateText(parent, name, "", 48f, TextAlignmentOptions.Center, Dim);
            UIFactory.Anchor(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1000f, 60f));
            return line;
        }
    }
}
