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

        private static readonly Color WallColor = new Color(0.18f, 0.2f, 0.28f, 1f);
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
            camera.backgroundColor = new Color(0.07f, 0.08f, 0.12f, 1f);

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

        // ---- HUD (layout in 1080 x 1920 portrait reference pixels) ----

        private static PaddleHud BuildHud()
        {
            Canvas canvas = UIFactory.CreateCanvas("HUD");
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            PaddleHud hud = canvas.gameObject.AddComponent<PaddleHud>();
            Transform root = canvas.transform;

            Bar(root, "HpBar", -12f, new Color(0.25f, 0.12f, 0.14f), new Color(0.85f, 0.22f, 0.28f), out hud.HpFill, out hud.HpText);
            Bar(root, "XpBar", -54f, new Color(0.15f, 0.17f, 0.22f), new Color(0.22f, 0.55f, 0.82f), out hud.XpFill, out hud.XpText);
            hud.TimeText = TopText(root, "Time", "00:00", -96f, 40f, 36f, Color.white);
            hud.DeckText = TopText(root, "Deck", "", -138f, 64f, 26f, Dim);

            hud.EffectsText = UIFactory.CreateText(root, "Effects", "", 34f, TextAlignmentOptions.Center, new Color(0.6f, 0.85f, 1f));
            UIFactory.Anchor(hud.EffectsText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1040f, 50f));

            hud.PassiveText = UIFactory.CreateText(root, "Passives", "", 26f, TextAlignmentOptions.Center, new Color(1f, 0.82f, 0.4f));
            UIFactory.Anchor(hud.PassiveText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1040f, 70f));
            hud.PassiveText.enableAutoSizing = true;
            hud.PassiveText.fontSizeMin = 16f;
            hud.PassiveText.fontSizeMax = 26f;

            hud.MessageText = UIFactory.CreateText(root, "Message", "", 52f, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.4f));
            UIFactory.Anchor(hud.MessageText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), new Vector2(1000f, 260f));
            hud.MessageText.fontStyle = FontStyles.Bold;

            // Start
            hud.StartPanel = Panel(root, "Start");
            Title(hud.StartPanel.transform, "PADDLE\nBREAKER\n<size=40%>Drag anywhere to move the paddle</size>", 420f, 110f);
            hud.StartButton = Button(hud.StartPanel.transform, "StartButton", "START", -200f, 560f, 140f, out _);

            // Boons
            hud.BoonPanel = Panel(root, "Boon");
            Title(hud.BoonPanel.transform, "LEVEL UP\n<size=55%>Add one to your deck</size>", 620f, 84f);
            hud.BoonButtons = new Button[3];
            hud.BoonLabels = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                hud.BoonButtons[i] = Button(hud.BoonPanel.transform, "Boon" + i, "", 240f - i * 300f, 920f, 270f, out hud.BoonLabels[i]);
            }

            // Passive reward
            hud.PassivePanel = Panel(root, "Passive");
            Title(hud.PassivePanel.transform, "BIG BRICK DOWN\n<size=55%>Pick a passive</size>", 620f, 84f);
            hud.PassiveButtons = new Button[3];
            hud.PassiveLabels = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                hud.PassiveButtons[i] = Button(hud.PassivePanel.transform, "Passive" + i, "", 240f - i * 300f, 920f, 270f, out hud.PassiveLabels[i]);
            }

            // Remove (one button more than the deck limit; spare ones stay hidden)
            hud.RemovePanel = Panel(root, "Remove");
            hud.RemoveTitle = Title(hud.RemovePanel.transform, "", 640f, 72f);
            hud.RemoveButtons = new Button[8];
            hud.RemoveLabels = new TMP_Text[8];
            for (int i = 0; i < 8; i++)
            {
                hud.RemoveButtons[i] = Button(hud.RemovePanel.transform, "Remove" + i, "", 420f - i * 150f, 760f, 130f, out hud.RemoveLabels[i]);
            }

            // Game over
            hud.OverPanel = Panel(root, "GameOver");
            hud.OverText = Title(hud.OverPanel.transform, "", 200f, 90f);
            hud.OverText.rectTransform.sizeDelta = new Vector2(1000f, 1000f);
            hud.RestartButton = Button(hud.OverPanel.transform, "Restart", "RESTART", -420f, 560f, 140f, out _);

            hud.BoonPanel.SetActive(false);
            hud.PassivePanel.SetActive(false);
            hud.RemovePanel.SetActive(false);
            hud.OverPanel.SetActive(false);
            return hud;
        }

        private static void Bar(Transform root, string name, float y, Color back, Color fill, out RectTransform fillRect, out TMP_Text text)
        {
            Image image = UIFactory.CreateImage(root, name, back);
            UIFactory.Anchor(image.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1000f, 38f));

            Image front = UIFactory.CreateImage(image.transform, "Fill", fill);
            UIFactory.SetAnchors(front.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fillRect = front.rectTransform;

            text = UIFactory.CreateText(image.transform, "Text", "", 30f, TextAlignmentOptions.Center, Color.white);
            UIFactory.Stretch(text.rectTransform);
        }

        private static TMP_Text TopText(Transform root, string name, string value, float y, float height, float size, Color color)
        {
            TMP_Text text = UIFactory.CreateText(root, name, value, size, TextAlignmentOptions.Top, color);
            UIFactory.Anchor(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(1040f, height));
            text.enableAutoSizing = true;
            text.fontSizeMin = 16f;
            text.fontSizeMax = size;
            return text;
        }

        private static GameObject Panel(Transform root, string name)
        {
            Image panel = UIFactory.CreatePanel(root, name);
            panel.color = new Color(0f, 0f, 0f, 0.9f);
            return panel.gameObject;
        }

        private static TMP_Text Title(Transform parent, string value, float y, float size)
        {
            TMP_Text text = UIFactory.CreateText(parent, "Title", value, size, TextAlignmentOptions.Center, Color.white);
            UIFactory.Anchor(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1000f, 560f));
            return text;
        }

        private static Button Button(Transform parent, string name, string label, float y, float width, float height, out TMP_Text text)
        {
            Button button = UIFactory.CreateButton(parent, name, label, new Vector2(width, height), out text);
            UIFactory.Anchor((RectTransform)button.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(width, height));
            text.fontSize = 52f;
            return button;
        }
    }
}
