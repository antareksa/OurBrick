using System.Collections.Generic;
using BrickbreakerBase;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PaddleGame.EditorTools
{
    // Builds the paddle game's prefabs, config asset and scene, so everything is visible and
    // editable in the Editor. Re-running overwrites the prefabs and the scene, not the config.
    public static class PaddleBuilder
    {
        private const string Root = "Assets/PaddleGame";
        private const string PrefabFolder = Root + "/Prefabs";
        private const string ConfigPath = Root + "/PaddleConfig.asset";
        public const string ScenePath = "Assets/Scenes/Paddle.unity";
        private const string ArtFolder = "Assets/BrickbreakerBase/Art";

        private static readonly Color WallColor = new Color(0.14f, 0.14f, 0.15f, 1f);
        private static readonly Color Dim = new Color(0.8f, 0.85f, 0.95f, 1f);

        private static Sprite _square;
        private static Sprite _circle;

        [MenuItem("Tools/Paddle Game/Build Scene and Prefabs")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder(Root, "Prefabs");
            _square = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Square.png");
            _circle = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Circle.png");

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            PaddleConfig config = AssetDatabase.LoadAssetAtPath<PaddleConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<PaddleConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            Brick brick = BuildBrickPrefab();
            SpriteRenderer ball = SavePrefab(Shape("Ball", _circle, Vector2.one * 0.3f, Color.white, 4), "Ball").GetComponent<SpriteRenderer>();
            GameObject[] drops = BuildDropPrefabs();

            // ---- Scene ----
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = config.MinCameraSize;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = ReEndKit.Canvas;

            Transform field = new GameObject("Field").transform;
            float wallX = config.HalfWidth + 0.5f;
            Wall(field, "WallLeft", new Vector2(-wallX, config.TopY - 6f), new Vector2(1f, 12f));
            Wall(field, "WallRight", new Vector2(wallX, config.TopY - 6f), new Vector2(1f, 12f));
            Wall(field, "WallTop", new Vector2(0f, config.TopY + 0.1f), new Vector2(config.HalfWidth * 2f + 2f, 0.2f));

            GameObject floor = Shape("SafetyFloor", _square, new Vector2(config.HalfWidth * 2f, 0.12f), new Color(0.3f, 0.7f, 1f, 0.9f), 3);
            floor.transform.position = new Vector3(0f, config.PaddleY - 0.56f, 0f);

            GameObject paddle = Shape("Paddle", _square, new Vector2(config.PaddleWidth, config.PaddleHeight), new Color(0.9f, 0.93f, 1f, 1f), 3);
            paddle.transform.position = new Vector3(0f, config.PaddleY, 0f);

            PaddleHud hud = BuildHud();

            PaddleGameController game = new GameObject("Game").AddComponent<PaddleGameController>();
            game.Config = config;
            game.Hud = hud;
            game.Camera = camera;
            game.Paddle = paddle.transform;
            game.SafetyFloor = floor.GetComponent<SpriteRenderer>();
            game.PieceRoot = new GameObject("Pieces").transform;
            game.BrickPrefab = brick;
            game.BallPrefab = ball;
            game.DropPrefabs = drops;
            game.Square = _square;
            game.Circle = _circle;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Paddle Game] Scene and prefabs built.");
        }

        // A sprite of the given world size.
        private static GameObject Shape(string name, Sprite sprite, Vector2 size, Color color, int order)
        {
            GameObject go = new GameObject(name);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            go.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
            return go;
        }

        private static void Wall(Transform parent, string name, Vector2 center, Vector2 size)
        {
            GameObject wall = Shape(name, _square, size, WallColor, 0);
            wall.transform.SetParent(parent, false);
            wall.transform.position = center;
        }

        private static GameObject SavePrefab(GameObject go, string name)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + "/" + name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static Brick BuildBrickPrefab()
        {
            GameObject root = new GameObject("Brick");

            GameObject body = Shape("Body", _square, new Vector2(0.94f, 0.44f), Color.green, 1);
            body.transform.SetParent(root.transform, false);

            GameObject textObject = new GameObject("Hp");
            textObject.transform.SetParent(root.transform, false);
            TextMeshPro text = textObject.AddComponent<TextMeshPro>();
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 1f;
            text.fontSizeMax = 3.5f;
            text.rectTransform.sizeDelta = new Vector2(0.9f, 0.42f);
            text.sortingOrder = 2;

            Brick brick = root.AddComponent<Brick>();
            brick.Body = body.GetComponent<SpriteRenderer>();
            brick.HpText = text;
            return SavePrefab(root, "Brick").GetComponent<Brick>();
        }

        // Each drop has its own shape and colour: ball = circle, skill = diamond,
        // HP = plus, chest = box with a lid.
        private static GameObject[] BuildDropPrefabs()
        {
            GameObject ball = new GameObject("DropBall");
            Part(ball, _circle, Vector2.zero, new Vector2(0.4f, 0.4f), new Color(0.3f, 0.75f, 1f), 5, 0f);
            Part(ball, _circle, Vector2.zero, new Vector2(0.18f, 0.18f), Color.white, 6, 0f);

            GameObject skill = new GameObject("DropSkill");
            Part(skill, _square, Vector2.zero, new Vector2(0.3f, 0.3f), new Color(1f, 0.85f, 0.2f), 5, 45f);

            GameObject health = new GameObject("DropHealth");
            Color green = new Color(0.3f, 0.95f, 0.4f);
            Part(health, _square, Vector2.zero, new Vector2(0.42f, 0.14f), green, 5, 0f);
            Part(health, _square, Vector2.zero, new Vector2(0.14f, 0.42f), green, 5, 0f);

            GameObject chest = new GameObject("DropChest");
            Part(chest, _square, new Vector2(0f, -0.04f), new Vector2(0.48f, 0.3f), new Color(0.75f, 0.45f, 0.15f), 5, 0f);
            Part(chest, _square, new Vector2(0f, 0.14f), new Vector2(0.52f, 0.12f), new Color(1f, 0.8f, 0.2f), 6, 0f);
            Part(chest, _square, new Vector2(0f, 0f), new Vector2(0.1f, 0.12f), Color.white, 7, 0f);

            return new[]
            {
                SavePrefab(ball, "DropBall"), SavePrefab(skill, "DropSkill"),
                SavePrefab(health, "DropHealth"), SavePrefab(chest, "DropChest"),
            };
        }

        private static void Part(GameObject parent, Sprite sprite, Vector2 position, Vector2 size, Color color, int order, float angle)
        {
            GameObject part = Shape("Part", sprite, size, color, order);
            part.transform.SetParent(parent.transform, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // ---- HUD (canvas units, 1080 x 1920 portrait reference) in the ReEnd style ----

        private static PaddleHud BuildHud()
        {
            ReEndKit.Load();
            Canvas canvas = UIFactory.CreateCanvas("HUD");
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            PaddleHud hud = canvas.gameObject.AddComponent<PaddleHud>();
            Transform root = canvas.transform;

            hud.Phone = BuildPhoneView(root);
            hud.Desktop = BuildDesktopView(root);

            hud.MessageText = ReEndKit.Label(root, "Message", "", 56f, ReEndKit.Yellow, TextAlignmentOptions.Center, false, 6f, true);
            UIFactory.Anchor(hud.MessageText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(1000f, 260f));

            // Start
            PanelParts start = Overlay(root, "Start", "PADDLE BREAKER", new Vector2(900f, 860f), "READY");
            TMP_Text title = ReEndKit.Label(start.Content, "Title", "PADDLE\nBREAKER", 112f, ReEndKit.Yellow, TextAlignmentOptions.Center, false, 4f, true);
            UIFactory.SetAnchors(title.rectTransform, new Vector2(0f, 0.42f), Vector2.one, Vector2.zero, Vector2.zero);
            hud.StartHint = ReEndKit.Label(start.Content, "Hint", "", 28f, ReEndKit.Muted, TextAlignmentOptions.Center, true);
            UIFactory.SetAnchors(hud.StartHint.rectTransform, new Vector2(0f, 0.22f), new Vector2(1f, 0.42f), Vector2.zero, Vector2.zero);
            hud.StartButton = ReEndKit.MakeButton(start.Content, "StartButton", "START", new Vector2(560f, 120f), ButtonStyle.Primary, out _, 46f);
            UIFactory.Anchor((RectTransform)hud.StartButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(560f, 120f));
            hud.StartPanel = start.Root.parent.gameObject;

            // Boon (level up)
            PanelParts boon = Overlay(root, "Boon", "LEVEL UP", new Vector2(1000f, 1260f), "PICK ONE");
            Subtitle(boon.Content, "Add one card to your deck.");
            hud.BoonCards = BuildCards(boon.Content, 3, new Vector2(944f, 300f), 80f, 328f, false);
            hud.BoonPanel = boon.Root.parent.gameObject;

            // Passive (after a big brick)
            PanelParts passive = Overlay(root, "Passive", "BIG BRICK DOWN", new Vector2(1000f, 1260f), "PASSIVE");
            Subtitle(passive.Content, "Pick a passive. You can hold four.");
            hud.PassiveCards = BuildCards(passive.Content, 3, new Vector2(944f, 300f), 80f, 328f, false);
            hud.PassivePanel = passive.Root.parent.gameObject;

            // Remove (one slot more than the deck limit; spare ones stay hidden)
            PanelParts remove = Overlay(root, "Remove", "DECK FULL", new Vector2(1000f, 1360f), "REMOVE ONE");
            remove.Light.color = ReEndKit.Orange;
            hud.RemoveTitle = ReEndKit.Label(remove.Content, "Subtitle", "", 38f, ReEndKit.Text, TextAlignmentOptions.TopLeft, false, 3f, true);
            UIFactory.SetAnchors(hud.RemoveTitle.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -150f), Vector2.zero);
            hud.RemoveCards = BuildCards(remove.Content, 8, new Vector2(944f, 112f), 170f, 126f, true);
            hud.RemovePanel = remove.Root.parent.gameObject;

            // Pause
            PanelParts pause = Overlay(root, "Pause", "PAUSED", new Vector2(800f, 700f), "STANDBY");
            pause.Light.color = ReEndKit.Cyan;
            hud.ResumeButton = ReEndKit.MakeButton(pause.Content, "Resume", "RESUME", new Vector2(560f, 110f), ButtonStyle.Primary, out _, 42f);
            UIFactory.Anchor((RectTransform)hud.ResumeButton.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(560f, 110f));
            hud.PauseRestartButton = ReEndKit.MakeButton(pause.Content, "Restart", "RESTART", new Vector2(560f, 100f), ButtonStyle.Secondary, out _, 36f);
            UIFactory.Anchor((RectTransform)hud.PauseRestartButton.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(560f, 100f));
            hud.FullscreenButton = ReEndKit.MakeButton(pause.Content, "Fullscreen", "FULLSCREEN", new Vector2(560f, 100f), ButtonStyle.Secondary, out _, 36f);
            UIFactory.Anchor((RectTransform)hud.FullscreenButton.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(560f, 100f));
            hud.PausePanel = pause.Root.parent.gameObject;

            // Game over
            PanelParts over = Overlay(root, "GameOver", "MISSION FAILED", new Vector2(900f, 1000f), "OFFLINE");
            over.Light.color = ReEndKit.Red;
            hud.OverText = ReEndKit.Label(over.Content, "Result", "", 40f, ReEndKit.Text, TextAlignmentOptions.TopLeft, true, 2f);
            UIFactory.SetAnchors(hud.OverText.rectTransform, new Vector2(0f, 0.2f), Vector2.one, new Vector2(20f, 0f), Vector2.zero);
            hud.RestartButton = ReEndKit.MakeButton(over.Content, "Restart", "RESTART", new Vector2(560f, 120f), ButtonStyle.Primary, out _, 46f);
            UIFactory.Anchor((RectTransform)hud.RestartButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(560f, 120f));
            hud.OverPanel = over.Root.parent.gameObject;

            foreach (GameObject panel in new[] { hud.StartPanel, hud.BoonPanel, hud.PassivePanel, hud.RemovePanel, hud.PausePanel, hud.OverPanel })
            {
                panel.SetActive(false);
            }
            return hud;
        }

        // A full-screen dim layer with a centred panel; the layer is Root.parent.
        private static PanelParts Overlay(Transform root, string name, string title, Vector2 size, string status)
        {
            Image dim = UIFactory.CreatePanel(root, name);
            dim.color = new Color(0.02f, 0.02f, 0.025f, 0.93f);
            PanelParts panel = ReEndKit.MakePanel(dim.transform, "Frame", title, size, status);
            UIFactory.Anchor(panel.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return panel;
        }

        private static void Subtitle(RectTransform content, string text)
        {
            TMP_Text label = ReEndKit.Label(content, "Subtitle", text, 28f, ReEndKit.Muted, TextAlignmentOptions.TopLeft, true);
            UIFactory.SetAnchors(label.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -56f), Vector2.zero);
        }

        private static HudCard[] BuildCards(RectTransform content, int count, Vector2 size, float firstY, float step, bool compact)
        {
            HudCard[] cards = new HudCard[count];
            for (int i = 0; i < count; i++)
            {
                cards[i] = ReEndKit.MakeCard(content, "Card" + i, size, compact);
                UIFactory.Anchor((RectTransform)cards[i].Button.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -firstY - i * step), size);
            }
            return cards;
        }

        // Anchors a rect to a band under the top edge: x from left / right insets, y from top offsets.
        private static void Top(RectTransform rect, float anchorLeft, float anchorRight, float left, float right, float yTop, float yBottom)
        {
            UIFactory.SetAnchors(rect, new Vector2(anchorLeft, 1f), new Vector2(anchorRight, 1f), new Vector2(left, yBottom), new Vector2(right, yTop));
        }

        private static HudView BuildPhoneView(Transform canvasRoot)
        {
            HudView view = new HudView();
            RectTransform root = UIFactory.CreateRect("PhoneHud", canvasRoot);
            UIFactory.Stretch(root);
            view.Root = root.gameObject;

            view.PhaseText = ReEndKit.Label(root, "Phase", "PHASE 1", 34f, ReEndKit.Yellow, TextAlignmentOptions.MidlineLeft, false, 6f, true);
            Top(view.PhaseText.rectTransform, 0f, 0.4f, 24f, 0f, -6f, -54f);
            view.TimeText = ReEndKit.Label(root, "Time", "00:00", 34f, ReEndKit.Text, TextAlignmentOptions.Center, true);
            Top(view.TimeText.rectTransform, 0.35f, 0.75f, 0f, 0f, -6f, -54f);
            view.PauseButton = ReEndKit.MakeButton(root, "Pause", "II", new Vector2(64f, 46f), ButtonStyle.Secondary, out _, 28f);
            UIFactory.Anchor((RectTransform)view.PauseButton.transform, Vector2.one, Vector2.one, new Vector2(-20f, -8f), new Vector2(64f, 46f));

            TMP_Text hpLabel = ReEndKit.Label(root, "HpLabel", "HP", 24f, ReEndKit.Muted, TextAlignmentOptions.MidlineLeft, true, 2f);
            Top(hpLabel.rectTransform, 0f, 0f, 24f, 100f, -62f, -94f);
            view.HpBar = ReEndKit.MakeBar(root, "HpBar", 20, ReEndKit.Green, true);
            Top((RectTransform)view.HpBar.transform, 0f, 1f, 104f, -196f, -64f, -92f);
            view.HpValue = ReEndKit.Label(root, "HpValue", "", 26f, ReEndKit.Text, TextAlignmentOptions.MidlineRight, true);
            Top(view.HpValue.rectTransform, 1f, 1f, -188f, -24f, -62f, -94f);

            view.XpLabel = ReEndKit.Label(root, "XpLabel", "LV 1", 24f, ReEndKit.Muted, TextAlignmentOptions.MidlineLeft, true, 2f);
            Top(view.XpLabel.rectTransform, 0f, 0f, 24f, 100f, -100f, -128f);
            view.XpBar = ReEndKit.MakeBar(root, "XpBar", 20, ReEndKit.Purple, false);
            Top((RectTransform)view.XpBar.transform, 0f, 1f, 104f, -196f, -104f, -124f);
            view.XpValue = ReEndKit.Label(root, "XpValue", "", 24f, ReEndKit.Muted, TextAlignmentOptions.MidlineRight, true);
            Top(view.XpValue.rectTransform, 1f, 1f, -188f, -24f, -100f, -128f);

            view.BallsText = ReEndKit.Label(root, "Balls", "", 22f, ReEndKit.Muted, TextAlignmentOptions.MidlineLeft, true);
            Top(view.BallsText.rectTransform, 0f, 1f, 24f, -24f, -134f, -158f);
            view.SkillsText = ReEndKit.Label(root, "Skills", "", 22f, ReEndKit.Muted, TextAlignmentOptions.MidlineLeft, true);
            Top(view.SkillsText.rectTransform, 0f, 1f, 24f, -24f, -158f, -182f);
            foreach (TMP_Text line in new[] { view.BallsText, view.SkillsText })
            {
                line.enableAutoSizing = true;
                line.fontSizeMin = 14f;
                line.fontSizeMax = 22f;
            }

            view.EffectsText = ReEndKit.Label(root, "Effects", "", 30f, ReEndKit.Cyan, TextAlignmentOptions.Center, true, 2f);
            UIFactory.SetAnchors(view.EffectsText.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(24f, 30f), new Vector2(-24f, 80f));
            view.PassivesText = ReEndKit.Label(root, "Passives", "", 24f, ReEndKit.Yellow, TextAlignmentOptions.Center, true);
            UIFactory.SetAnchors(view.PassivesText.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(24f, 90f), new Vector2(-24f, 150f));
            view.PassivesText.enableAutoSizing = true;
            view.PassivesText.fontSizeMin = 14f;
            view.PassivesText.fontSizeMax = 24f;
            return view;
        }

        private static HudView BuildDesktopView(Transform canvasRoot)
        {
            HudView view = new HudView();
            RectTransform root = UIFactory.CreateRect("DesktopHud", canvasRoot);
            UIFactory.Stretch(root);
            view.Root = root.gameObject;

            // Left: status
            PanelParts status = ReEndKit.MakePanel(root, "StatusPanel", "STATUS", new Vector2(520f, 760f), "ONLINE");
            UIFactory.Anchor(status.Root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(520f, 760f));
            view.StatusLight = status.Light;
            view.StatusText = status.Status;
            RectTransform c = status.Content;

            view.PhaseText = ReEndKit.Label(c, "Phase", "PHASE 1", 62f, ReEndKit.Yellow, TextAlignmentOptions.MidlineLeft, false, 6f, true);
            Top(view.PhaseText.rectTransform, 0f, 1f, 0f, 0f, 0f, -90f);
            view.TimeText = ReEndKit.Label(c, "Time", "00:00", 46f, ReEndKit.Text, TextAlignmentOptions.MidlineLeft, true);
            Top(view.TimeText.rectTransform, 0f, 1f, 0f, 0f, -92f, -150f);

            TMP_Text hpLabel = ReEndKit.Label(c, "HpLabel", "HP", 26f, ReEndKit.Muted, TextAlignmentOptions.MidlineLeft, true, 2f);
            Top(hpLabel.rectTransform, 0f, 0.5f, 0f, 0f, -176f, -208f);
            view.HpValue = ReEndKit.Label(c, "HpValue", "", 30f, ReEndKit.Text, TextAlignmentOptions.MidlineRight, true);
            Top(view.HpValue.rectTransform, 0.5f, 1f, 0f, 0f, -176f, -208f);
            view.HpBar = ReEndKit.MakeBar(c, "HpBar", 20, ReEndKit.Green, true);
            Top((RectTransform)view.HpBar.transform, 0f, 1f, 0f, 0f, -214f, -254f);

            view.XpLabel = ReEndKit.Label(c, "XpLabel", "LV 1", 26f, ReEndKit.Muted, TextAlignmentOptions.MidlineLeft, true, 2f);
            Top(view.XpLabel.rectTransform, 0f, 0.5f, 0f, 0f, -286f, -318f);
            view.XpValue = ReEndKit.Label(c, "XpValue", "", 28f, ReEndKit.Muted, TextAlignmentOptions.MidlineRight, true);
            Top(view.XpValue.rectTransform, 0.5f, 1f, 0f, 0f, -286f, -318f);
            view.XpBar = ReEndKit.MakeBar(c, "XpBar", 20, ReEndKit.Purple, false);
            Top((RectTransform)view.XpBar.transform, 0f, 1f, 0f, 0f, -324f, -356f);

            view.EffectsText = ReEndKit.Label(c, "Effects", "", 32f, ReEndKit.Cyan, TextAlignmentOptions.TopLeft, true, 2f);
            Top(view.EffectsText.rectTransform, 0f, 1f, 0f, 0f, -392f, -500f);

            view.PauseButton = ReEndKit.MakeButton(c, "Pause", "PAUSE", new Vector2(240f, 72f), ButtonStyle.Secondary, out _, 30f);
            UIFactory.Anchor((RectTransform)view.PauseButton.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(240f, 72f));

            // Right: loadout
            PanelParts loadout = ReEndKit.MakePanel(root, "LoadoutPanel", "LOADOUT", new Vector2(520f, 900f), "DECK");
            UIFactory.Anchor(loadout.Root, Vector2.one, Vector2.one, new Vector2(-40f, -40f), new Vector2(520f, 900f));
            RectTransform l = loadout.Content;
            view.BallsText = ReEndKit.Label(l, "Balls", "", 30f, ReEndKit.Text, TextAlignmentOptions.TopLeft, true);
            Top(view.BallsText.rectTransform, 0f, 1f, 0f, 0f, 0f, -250f);
            view.SkillsText = ReEndKit.Label(l, "Skills", "", 30f, ReEndKit.Text, TextAlignmentOptions.TopLeft, true);
            Top(view.SkillsText.rectTransform, 0f, 1f, 0f, 0f, -260f, -510f);
            view.PassivesText = ReEndKit.Label(l, "Passives", "", 30f, ReEndKit.Text, TextAlignmentOptions.TopLeft, true);
            Top(view.PassivesText.rectTransform, 0f, 1f, 0f, 0f, -520f, -770f);

            // Bottom left: keys
            TMP_Text keys = ReEndKit.Label(root, "Keys", "MOUSE / A D<pos=58%>MOVE\nESC<pos=58%>PAUSE\n1 2 3<pos=58%>PICK A CARD\nF11<pos=58%>FULLSCREEN",
                22f, ReEndKit.Muted, TextAlignmentOptions.BottomLeft, true, 1f);
            UIFactory.Anchor(keys.rectTransform, Vector2.zero, Vector2.zero, new Vector2(40f, 40f), new Vector2(520f, 150f));
            return view;
        }
    }
}
