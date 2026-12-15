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

        private static readonly Color WallColor = new Color32(34, 34, 34, 255);
        private static readonly Color Dim = new Color(0.8f, 0.85f, 0.95f, 1f);

        private static Sprite _square;
        private static Sprite _circle;

        [MenuItem("Tools/Paddle Game/Build Scene and Prefabs")]
        public static void Build()
        {
            ReEndKit.Load();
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
            SpriteRenderer ball = BuildBallPrefab();
            GameObject[] drops = BuildDropPrefabs();

            // ---- Scene ----
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = config.MinCameraSize;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(34, 34, 34, 255);

            Transform field = new GameObject("Field").transform;
            BuildBackground(config);
            float wallX = config.HalfWidth + 0.1f;
            Wall(field, "WallLeft", new Vector2(-wallX, config.TopY - 15f), new Vector2(0.2f, 30f));
            Wall(field, "WallRight", new Vector2(wallX, config.TopY - 15f), new Vector2(0.2f, 30f));
            Wall(field, "WallTop", new Vector2(0f, config.TopY + 0.1f), new Vector2(config.HalfWidth * 2f + 0.4f, 0.2f));

            GameObject floor = Shape("SafetyFloor", _square, new Vector2(config.HalfWidth * 2f, 0.12f), new Color(ReEndKit.Blue.r, ReEndKit.Blue.g, ReEndKit.Blue.b, 0.9f), 3);
            floor.transform.position = new Vector3(0f, config.PaddleY - 0.56f, 0f);

            // The paddle: a cut-corner plate with a soft cyan glow under it. The controller sets its width.
            GameObject paddle = new GameObject("Paddle");
            SpriteRenderer paddleBody = paddle.AddComponent<SpriteRenderer>();
            paddleBody.sprite = ReEndKit.CutFill;
            paddleBody.drawMode = SpriteDrawMode.Sliced;
            paddleBody.size = new Vector2(config.PaddleWidth, config.PaddleHeight);
            paddleBody.color = ReEndKit.Text;
            paddleBody.sortingOrder = 3;
            GameObject paddleGlow = new GameObject("Glow");
            paddleGlow.transform.SetParent(paddle.transform, false);
            SpriteRenderer paddleGlowRenderer = paddleGlow.AddComponent<SpriteRenderer>();
            paddleGlowRenderer.sprite = ReEndKit.Glow;
            paddleGlowRenderer.color = new Color(ReEndKit.Cyan.r, ReEndKit.Cyan.g, ReEndKit.Cyan.b, 0.3f);
            paddleGlowRenderer.sortingOrder = 2;
            paddleGlow.transform.localScale = new Vector3(config.PaddleWidth * 1.9f, 1.1f, 1f);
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
            game.Ring = ReEndKit.RingRound;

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

        // A dark panel with a bright cut-corner border; the controller sets its size and colours.
        private static Brick BuildBrickPrefab()
        {
            GameObject root = new GameObject("Brick");

            // Their meshes come from the brick's shape at runtime (octagon, or several cells joined).
            Material material = BrickMaterial();
            MeshRenderer body = NewMesh(root.transform, "Body", material, 1);
            MeshRenderer ring = NewMesh(root.transform, "Ring", material, 2);
            // The scrolling fire / virus layer: over the panel, under the border and number (same order as the panel,
            // a hair closer to the camera so it draws after it).
            MeshRenderer fx = NewMesh(root.transform, "Fx", BrickFxMaterial(), 1);
            fx.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            fx.enabled = false;

            GameObject textObject = new GameObject("Hp");
            textObject.transform.SetParent(root.transform, false);
            TextMeshPro text = textObject.AddComponent<TextMeshPro>();
            text.font = ReEndKit.Mono;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 1f;
            text.fontSizeMax = 3.5f;
            text.rectTransform.sizeDelta = new Vector2(0.9f, 0.42f);
            text.sortingOrder = 3;

            Brick brick = root.AddComponent<Brick>();
            brick.Body = body;
            brick.Ring = ring;
            brick.Fx = fx;
            brick.HpText = text;
            return SavePrefab(root, "Brick").GetComponent<Brick>();
        }

        // The flat, tintable material the brick meshes share (the sprite shader reads _Color).
        private static Material BrickMaterial()
        {
            string path = PrefabFolder + "/BrickMesh.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static Material BrickFxMaterial()
        {
            string path = PrefabFolder + "/BrickFx.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("PaddleGame/ScrollingFx"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static MeshRenderer NewMesh(Transform parent, string name, Material material, int order)
        {
            GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        // A sliced sprite child, drawn at the size the owner sets.
        private static SpriteRenderer NewPlate(Transform parent, string name, Sprite sprite, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = Vector2.one;
            renderer.sortingOrder = order;
            return renderer;
        }

        // A ball: a bright dot, a soft glow behind it and a fading trail line.
        private static SpriteRenderer BuildBallPrefab()
        {
            GameObject go = Shape("Ball", _circle, Vector2.one * 0.3f, Color.white, 4);

            GameObject glow = new GameObject("Glow");
            glow.transform.SetParent(go.transform, false);
            SpriteRenderer glowRenderer = glow.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = ReEndKit.Glow;
            glowRenderer.color = new Color(1f, 1f, 1f, 0.35f);
            glowRenderer.sortingOrder = 3;
            glow.transform.localScale = Vector3.one * 3.5f * _circle.bounds.size.x / ReEndKit.Glow.bounds.size.x;

            TrailRenderer trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = TrailMaterial();
            trail.time = 0.28f;
            trail.minVertexDistance = 0.03f;
            trail.widthMultiplier = 0.24f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.alignment = LineAlignment.View;
            trail.numCapVertices = 3;
            trail.sortingOrder = 3;
            return SavePrefab(go, "Ball").GetComponent<SpriteRenderer>();
        }

        private static Material TrailMaterial()
        {
            const string path = PrefabFolder + "/Trail.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            material = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // The ReEnd hero background: faint topography contour lines across the whole picture, under a
        // slightly see-through field panel. (Scanlines and a thin top glow are on the HUD canvas.)
        private static void BuildBackground(PaddleConfig config)
        {
            Transform parent = new GameObject("Background").transform;
            float half = config.HalfWidth;
            float top = config.TopY + 15f;
            float bottom = config.MissY - 15f;

            GameObject topo = new GameObject("Topography");
            topo.transform.SetParent(parent, false);
            topo.transform.position = new Vector3(0f, 0f, 0f);
            SpriteRenderer topoRenderer = topo.AddComponent<SpriteRenderer>();
            topoRenderer.sprite = ReEndKit.Topo;
            topoRenderer.drawMode = SpriteDrawMode.Tiled;
            topoRenderer.size = new Vector2(60f, 40f);
            topoRenderer.color = new Color(1f, 1f, 1f, 0.02f);
            topoRenderer.sortingOrder = -20;

            Plate(parent, "Panel", new Color(ReEndKit.Surface0.r, ReEndKit.Surface0.g, ReEndKit.Surface0.b, 0.9f), new Vector2(0f, (top + bottom) * 0.5f), new Vector2(half * 2f, top - bottom), -18);
        }

        private static void Plate(Transform parent, string name, Color color, Vector2 center, Vector2 size, int order)
        {
            GameObject go = Shape(name, _square, size, color, order);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
        }

        // Each drop has its own shape and colour: ball = circle, skill = diamond,
        // HP = plus, chest = box with a lid.
        private static GameObject[] BuildDropPrefabs()
        {
            GameObject ball = new GameObject("DropBall");
            Part(ball, ReEndKit.Glow, Vector2.zero, Vector2.one * 1.1f, new Color(0.3f, 0.75f, 1f, 0.4f), 4, 0f);
            Part(ball, _circle, Vector2.zero, new Vector2(0.4f, 0.4f), new Color(0.3f, 0.75f, 1f), 5, 0f);
            Part(ball, _circle, Vector2.zero, new Vector2(0.18f, 0.18f), Color.white, 6, 0f);

            GameObject skill = new GameObject("DropSkill");
            Part(skill, ReEndKit.Glow, Vector2.zero, Vector2.one * 1.1f, new Color(1f, 0.85f, 0.2f, 0.4f), 4, 0f);
            Part(skill, _square, Vector2.zero, new Vector2(0.3f, 0.3f), new Color(1f, 0.85f, 0.2f), 5, 45f);

            GameObject health = new GameObject("DropHealth");
            Part(health, ReEndKit.Glow, Vector2.zero, Vector2.one * 1.1f, new Color(0.3f, 0.95f, 0.4f, 0.4f), 4, 0f);
            Color green = new Color(0.3f, 0.95f, 0.4f);
            Part(health, _square, Vector2.zero, new Vector2(0.42f, 0.14f), green, 5, 0f);
            Part(health, _square, Vector2.zero, new Vector2(0.14f, 0.42f), green, 5, 0f);

            GameObject chest = new GameObject("DropChest");
            Part(chest, ReEndKit.Glow, Vector2.zero, Vector2.one * 1.3f, new Color(1f, 0.65f, 0.1f, 0.4f), 4, 0f);
            Part(chest, _square, new Vector2(0f, -0.04f), new Vector2(0.48f, 0.3f), new Color(0.75f, 0.45f, 0.15f), 5, 0f);
            Part(chest, _square, new Vector2(0f, 0.14f), new Vector2(0.52f, 0.12f), new Color(1f, 0.8f, 0.2f), 6, 0f);
            Part(chest, _square, new Vector2(0f, 0f), new Vector2(0.1f, 0.12f), Color.white, 7, 0f);

            GameObject coin = new GameObject("DropCoin");
            Color gold = new Color(1f, 0.83f, 0.16f);
            Part(coin, ReEndKit.Glow, Vector2.zero, Vector2.one * 0.9f, new Color(1f, 0.83f, 0.16f, 0.4f), 4, 0f);
            Part(coin, _circle, Vector2.zero, new Vector2(0.34f, 0.34f), gold, 5, 0f);
            Part(coin, _circle, Vector2.zero, new Vector2(0.22f, 0.22f), new Color(1f, 0.93f, 0.55f), 6, 0f);
            Part(coin, _square, Vector2.zero, new Vector2(0.06f, 0.14f), new Color(0.75f, 0.55f, 0.05f), 7, 0f);

            return new[]
            {
                SavePrefab(ball, "DropBall"), SavePrefab(skill, "DropSkill"),
                SavePrefab(health, "DropHealth"), SavePrefab(chest, "DropChest"), SavePrefab(coin, "DropCoin"),
            };
        }

        private static void Part(GameObject parent, Sprite sprite, Vector2 position, Vector2 size, Color color, int order, float angle)
        {
            GameObject part = Shape("Part", sprite, size, color, order);
            part.transform.SetParent(parent.transform, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // ---- HUD (canvas units, 1920 x 1080 landscape reference) in the ReEnd style ----

        private static PaddleHud BuildHud()
        {
            ReEndKit.Load();
            Canvas canvas = UIFactory.CreateCanvas("HUD");
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            PaddleHud hud = canvas.gameObject.AddComponent<PaddleHud>();
            hud.CardFill = ReEndKit.CutFill;
            hud.CardRing = ReEndKit.CutRing;
            Transform root = canvas.transform;

            // A vignette over the background (the world), under the panels.
            Image vignette = ReEndKit.Box(root, "Vignette", Color.black);
            vignette.sprite = ReEndKit.Vignette;
            vignette.raycastTarget = false;
            UIFactory.Stretch(vignette.rectTransform);

            hud.Hud = BuildHudView(root);

            BuildToast(root, hud);
            BuildBossBanner(root, hud);

            // Main menu: three buttons. PLAY goes on to the deck screen.
            PanelParts start = Overlay(root, "Start", "PADDLE BREAKER", new Vector2(1640f, 900f), "READY", true);
            TMP_Text title = ReEndKit.Label(start.Content, "Title", "PADDLE BREAKER", 120f, ReEndKit.Yellow, TextAlignmentOptions.Center, false, 8f, true);
            Top(title.rectTransform, 0f, 1f, 0f, 0f, -40f, -190f);
            hud.StartHint = ReEndKit.Label(start.Content, "Hint", "", 24f, ReEndKit.Muted, TextAlignmentOptions.Center, true);
            Top(hud.StartHint.rectTransform, 0f, 1f, 0f, 0f, -200f, -272f);
            // No welcome text on the menu. The label stays (hidden) because other runtime text copies its font.
            hud.StartHint.gameObject.SetActive(false);
            hud.PlayButton = ReEndKit.MakeButton(start.Content, "PlayButton", "PLAY", new Vector2(640f, 130f), ButtonStyle.Primary, out _, 56f);
            UIFactory.Anchor((RectTransform)hud.PlayButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(640f, 130f));
            hud.TreeButton = ReEndKit.MakeButton(start.Content, "TreeButton", "SKILL TREE", new Vector2(640f, 100f), ButtonStyle.Secondary, out hud.TreeButtonText, 34f);
            UIFactory.Anchor((RectTransform)hud.TreeButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -220f), new Vector2(640f, 100f));
            hud.GalleryButton = ReEndKit.MakeButton(start.Content, "GalleryButton", "GALLERY", new Vector2(640f, 100f), ButtonStyle.Secondary, out hud.GalleryButtonText, 34f);
            UIFactory.Anchor((RectTransform)hud.GalleryButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -340f), new Vector2(640f, 100f));
            hud.StartPanel = start.Root.parent.gameObject;

            // Deck screen (after PLAY): pick a character, then START.
            PanelParts decks = Overlay(root, "Decks", "SELECT DECK", new Vector2(1640f, 900f), "DECK", true);
            hud.CharacterCards = BuildCards(decks.Content, 6, new Vector2(250f, 380f), 50f, 262f, true);
            hud.CharacterInfo = ReEndKit.Label(decks.Content, "CharacterInfo", "", 30f, ReEndKit.Text, TextAlignmentOptions.Center, true);
            Top(hud.CharacterInfo.rectTransform, 0f, 1f, 0f, 0f, -470f, -520f);
            hud.StartButton = ReEndKit.MakeButton(decks.Content, "StartButton", "START", new Vector2(520f, 100f), ButtonStyle.Primary, out _, 44f);
            UIFactory.Anchor((RectTransform)hud.StartButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(520f, 100f));
            hud.DeckBack = ReEndKit.MakeButton(decks.Content, "Back", "BACK", new Vector2(300f, 90f), ButtonStyle.Secondary, out _, 34f);
            UIFactory.Anchor((RectTransform)hud.DeckBack.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 4f), new Vector2(300f, 90f));
            hud.DeckPanel = decks.Root.parent.gameObject;

            BuildTreePanel(root, hud);

            // Gallery: the special-stage pictures.
            PanelParts gallery = Overlay(root, "Gallery", "GALLERY", new Vector2(1640f, 900f), "SPECIAL STAGES", true);
            hud.GalleryCount = Subtitle(gallery.Content, "");
            RectTransform grid = UIFactory.CreateRect("Grid", gallery.Content);
            UIFactory.SetAnchors(grid, Vector2.zero, Vector2.one, new Vector2(0f, 120f), new Vector2(0f, -70f));
            GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(190f, 330f);
            layout.spacing = new Vector2(20f, 20f);
            layout.childAlignment = TextAnchor.UpperLeft;
            hud.GalleryGrid = grid;
            hud.GalleryBack = ReEndKit.MakeButton(gallery.Content, "Back", "BACK", new Vector2(400f, 90f), ButtonStyle.Primary, out _, 36f);
            UIFactory.Anchor((RectTransform)hud.GalleryBack.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(400f, 90f));
            hud.GalleryPanel = gallery.Root.parent.gameObject;

            // Full-size view of one picture; a click anywhere closes it.
            Image shade = ReEndKit.Box(hud.GalleryPanel.transform, "Preview", new Color(0f, 0f, 0f, 0.96f));
            UIFactory.Stretch(shade.rectTransform);
            hud.GalleryPreviewClose = shade.gameObject.AddComponent<Button>();
            hud.GalleryPreviewClose.targetGraphic = shade;
            hud.GalleryPreviewClose.transition = Selectable.Transition.None;
            Image picture = ReEndKit.Box(shade.transform, "Picture", Color.white);
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            UIFactory.Anchor(picture.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(620f, 960f));
            hud.GalleryPreviewImage = picture;
            hud.GalleryPreviewTitle = ReEndKit.Label(shade.transform, "PreviewTitle", "", 36f, ReEndKit.Yellow, TextAlignmentOptions.Center, false, 6f, true);
            UIFactory.Anchor(hud.GalleryPreviewTitle.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(800f, 50f));
            hud.GalleryPreview = shade.gameObject;

            // Boon (level up)
            PanelParts boon = Overlay(root, "Boon", "LEVEL UP", new Vector2(1640f, 800f), "PICK ONE");
            hud.BoonSubtitle = Subtitle(boon.Content, "Select one card to add to the deck.");
            hud.BoonCards = BuildCards(boon.Content, 3, new Vector2(480f, 560f), 70f, 510f, false);
            foreach (HudCard card in hud.BoonCards) AddReroll(card, 480f);
            hud.BuySkillSlot = SlotButton(boon.Content, "BuySkillSlot", 0f, out hud.BuySkillSlotText);
            hud.BuyBallSlot = SlotButton(boon.Content, "BuyBallSlot", -340f, out hud.BuyBallSlotText);
            hud.BoonPanel = boon.Root.parent.gameObject;

            // Passive (after a big brick)
            PanelParts passive = Overlay(root, "Passive", "TARGET ELIMINATED", new Vector2(1640f, 800f), "PASSIVE");
            hud.PassiveSubtitle = Subtitle(passive.Content, "Select a passive.");
            hud.PassiveCards = BuildCards(passive.Content, 3, new Vector2(480f, 560f), 70f, 510f, false);
            foreach (HudCard card in hud.PassiveCards) AddReroll(card, 480f);
            hud.PassiveTitle = passive.Title;
            hud.PassivePanel = passive.Root.parent.gameObject;

            // Remove (one slot more than the deck limit; spare ones stay hidden)
            PanelParts remove = Overlay(root, "Remove", "DECK FULL", new Vector2(1800f, 800f), "REMOVE ONE");
            remove.Light.color = ReEndKit.Orange;
            hud.RemoveTitle = ReEndKit.Label(remove.Content, "Subtitle", "", 38f, ReEndKit.Text, TextAlignmentOptions.TopLeft, false, 3f, true);
            UIFactory.SetAnchors(hud.RemoveTitle.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -130f), Vector2.zero);
            // The cards sit in a sideways scroll area, so a deck bigger than the screen can still be reached.
            hud.RemoveCards = BuildCards(remove.Content, 12, new Vector2(204f, 400f), 150f, 212f, true);
            RectTransform viewport = UIFactory.CreateRect("Scroll", remove.Content);
            UIFactory.SetAnchors(viewport, Vector2.zero, Vector2.one, new Vector2(0f, 100f), Vector2.zero);
            viewport.SetSiblingIndex(1);
            Image catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = new Color(0f, 0f, 0f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform strip = UIFactory.CreateRect("Strip", viewport);
            strip.anchorMin = new Vector2(0.5f, 0f);
            strip.anchorMax = new Vector2(0.5f, 1f);
            strip.pivot = new Vector2(0.5f, 0.5f);
            strip.anchoredPosition = Vector2.zero;
            strip.sizeDelta = new Vector2(1700f, 0f);
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            scroll.viewport = viewport;
            scroll.content = strip;
            foreach (HudCard card in hud.RemoveCards) card.Button.transform.SetParent(strip, false);
            hud.RemoveScroll = scroll;
            hud.RemoveBuy = ReEndKit.MakeButton(remove.Content, "BuySlot", "", new Vector2(480f, 64f), ButtonStyle.Secondary, out hud.RemoveBuyText, 26f);
            UIFactory.Anchor((RectTransform)hud.RemoveBuy.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(480f, 64f));
            hud.RemovePanel = remove.Root.parent.gameObject;

            // Pause
            PanelParts pause = Overlay(root, "Pause", "PAUSED", new Vector2(760f, 720f), "STANDBY");
            pause.Light.color = ReEndKit.Cyan;
            hud.ResumeButton = ReEndKit.MakeButton(pause.Content, "Resume", "RESUME", new Vector2(560f, 110f), ButtonStyle.Primary, out _, 42f);
            UIFactory.Anchor((RectTransform)hud.ResumeButton.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(560f, 110f));
            hud.PauseRestartButton = ReEndKit.MakeButton(pause.Content, "Restart", "RESTART", new Vector2(560f, 100f), ButtonStyle.Secondary, out _, 36f);
            UIFactory.Anchor((RectTransform)hud.PauseRestartButton.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(560f, 100f));
            hud.FullscreenButton = ReEndKit.MakeButton(pause.Content, "Fullscreen", "FULLSCREEN", new Vector2(560f, 100f), ButtonStyle.Secondary, out _, 36f);
            UIFactory.Anchor((RectTransform)hud.FullscreenButton.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(560f, 100f));
            hud.PauseMenuButton = ReEndKit.MakeButton(pause.Content, "Menu", "MAIN MENU", new Vector2(560f, 100f), ButtonStyle.Secondary, out _, 36f);
            UIFactory.Anchor((RectTransform)hud.PauseMenuButton.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -430f), new Vector2(560f, 100f));
            hud.PausePanel = pause.Root.parent.gameObject;

            // Game over
            PanelParts over = Overlay(root, "GameOver", "MISSION FAILED", new Vector2(900f, 760f), "OFFLINE");
            over.Light.color = ReEndKit.Red;
            hud.OverText = ReEndKit.Label(over.Content, "Result", "", 40f, ReEndKit.Text, TextAlignmentOptions.TopLeft, true, 2f);
            UIFactory.SetAnchors(hud.OverText.rectTransform, new Vector2(0f, 0.2f), Vector2.one, new Vector2(20f, 0f), Vector2.zero);
            hud.RestartButton = ReEndKit.MakeButton(over.Content, "Restart", "RESTART", new Vector2(480f, 120f), ButtonStyle.Primary, out _, 46f);
            UIFactory.Anchor((RectTransform)hud.RestartButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 10f), new Vector2(480f, 120f));
            hud.OverMenuButton = ReEndKit.MakeButton(over.Content, "Menu", "MENU", new Vector2(320f, 120f), ButtonStyle.Secondary, out _, 40f);
            UIFactory.Anchor((RectTransform)hud.OverMenuButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 10f), new Vector2(320f, 120f));
            hud.OverPanel = over.Root.parent.gameObject;

            BuildChestWindow(root, hud);

            // Faint scanlines over everything, last so they sit on top; they take no clicks.
            Image scan = ReEndKit.Box(root, "Scanlines", new Color(1f, 1f, 1f, 0.012f));
            scan.sprite = ReEndKit.Scanline;
            scan.type = Image.Type.Tiled;
            scan.raycastTarget = false;
            UIFactory.Stretch(scan.rectTransform);
            scan.rectTransform.SetAsLastSibling();

            foreach (GameObject panel in new[] { hud.StartPanel, hud.DeckPanel, hud.TreePanel, hud.GalleryPanel, hud.GalleryPreview, hud.BoonPanel, hud.PassivePanel, hud.RemovePanel, hud.PausePanel, hud.OverPanel, hud.ChestPanel })
            {
                panel.SetActive(false);
            }
            return hud;
        }

                // The notice: dark see-through box, a 5 unit edge in the tone colour, a title and a line under it.
        // Skill tree: a view you can drag and zoom, a detail bar and the BUY, RESET, NAMES and BACK buttons.
        private static void BuildTreePanel(Transform root, PaddleHud hud)
        {
            PanelParts tree = Overlay(root, "SkillTree", "SKILL TREE", new Vector2(1760f, 980f), "UPGRADES", true);
            SkillTreeScreen screen = tree.Content.gameObject.AddComponent<SkillTreeScreen>();

            RectTransform viewport = UIFactory.CreateRect("Viewport", tree.Content);
            UIFactory.SetAnchors(viewport, Vector2.zero, Vector2.one, new Vector2(0f, 200f), new Vector2(0f, -44f));
            Image back = viewport.gameObject.AddComponent<Image>();
            back.color = new Color(0.035f, 0.04f, 0.055f, 1f);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform world = UIFactory.CreateRect("World", viewport);
            world.anchorMin = world.anchorMax = world.pivot = new Vector2(0.5f, 0.5f);
            world.sizeDelta = Vector2.zero;
            screen.Viewport = viewport;
            screen.World = world;

            screen.PointsText = ReEndKit.Label(tree.Content, "Points", "", 24f, ReEndKit.Muted, TextAlignmentOptions.TopLeft, false);
            UIFactory.SetAnchors(screen.PointsText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -40f), Vector2.zero);
            screen.Font = screen.PointsText.font;

            screen.DetailTitle = ReEndKit.Label(tree.Content, "DetailTitle", "", 40f, ReEndKit.Yellow, TextAlignmentOptions.TopLeft, false, 4f, true);
            UIFactory.SetAnchors(screen.DetailTitle.rectTransform, Vector2.zero, new Vector2(0.62f, 0f), new Vector2(0f, 120f), new Vector2(0f, 190f));
            screen.DetailText = ReEndKit.Label(tree.Content, "DetailText", "", 26f, ReEndKit.Text, TextAlignmentOptions.TopLeft, true);
            UIFactory.SetAnchors(screen.DetailText.rectTransform, Vector2.zero, new Vector2(0.62f, 0f), new Vector2(0f, 0f), new Vector2(0f, 118f));

            screen.Buy = ReEndKit.MakeButton(tree.Content, "Buy", "BUY", new Vector2(520f, 90f), ButtonStyle.Primary, out screen.BuyText, 38f);
            UIFactory.Anchor((RectTransform)screen.Buy.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 100f), new Vector2(520f, 90f));
            screen.Reset = ReEndKit.MakeButton(tree.Content, "Reset", "RESET", new Vector2(170f, 70f), ButtonStyle.Secondary, out _, 28f);
            UIFactory.Anchor((RectTransform)screen.Reset.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(170f, 70f));
            screen.Names = ReEndKit.MakeButton(tree.Content, "Names", "NAMES", new Vector2(190f, 70f), ButtonStyle.Secondary, out screen.NamesText, 24f);
            UIFactory.Anchor((RectTransform)screen.Names.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-185f, 0f), new Vector2(190f, 70f));
            screen.Back = ReEndKit.MakeButton(tree.Content, "Back", "BACK", new Vector2(160f, 70f), ButtonStyle.Primary, out _, 28f);
            UIFactory.Anchor((RectTransform)screen.Back.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-390f, 0f), new Vector2(160f, 70f));

            hud.Tree = screen;
            hud.TreePanel = tree.Root.parent.gameObject;
        }

        // The big brick's entrance: a dark strip with red edges across the field, a name and a line about what it does.
        private static void BuildBossBanner(Transform root, PaddleHud hud)
        {
            Color red = new Color32(255, 71, 87, 255);
            Image box = ReEndKit.Box(root, "BossBanner", new Color(0.04f, 0.015f, 0.02f, 0.9f));
            box.raycastTarget = false;
            UIFactory.Anchor(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1500f, 200f));
            hud.BossBanner = box.rectTransform;
            hud.BossBannerGroup = box.gameObject.AddComponent<CanvasGroup>();
            hud.BossBannerGroup.alpha = 0f;
            hud.BossBannerGroup.blocksRaycasts = false;

            foreach (bool top in new[] { true, false })
            {
                Image edge = ReEndKit.Box(box.transform, top ? "EdgeTop" : "EdgeBottom", red);
                edge.raycastTarget = false;
                UIFactory.SetAnchors(edge.rectTransform, new Vector2(0f, top ? 1f : 0f), new Vector2(1f, top ? 1f : 0f), new Vector2(0f, top ? -6f : 0f), new Vector2(0f, top ? 0f : 6f));
            }

            TMP_Text tag = ReEndKit.Label(box.transform, "Tag", "WARNING  //  BIG BRICK", 28f, red, TextAlignmentOptions.Center, false, 8f, true);
            tag.raycastTarget = false;
            UIFactory.SetAnchors(tag.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -52f), new Vector2(0f, -12f));
            hud.BossBannerName = ReEndKit.Label(box.transform, "Name", "", 92f, Color.white, TextAlignmentOptions.Center, false, 10f, true);
            hud.BossBannerName.raycastTarget = false;
            UIFactory.SetAnchors(hud.BossBannerName.rectTransform, new Vector2(0f, 0.25f), new Vector2(1f, 0.82f), Vector2.zero, Vector2.zero);
            hud.BossBannerText = ReEndKit.Label(box.transform, "Text", "", 28f, ReEndKit.Muted, TextAlignmentOptions.Center, true);
            hud.BossBannerText.raycastTarget = false;
            UIFactory.SetAnchors(hud.BossBannerText.rectTransform, Vector2.zero, new Vector2(1f, 0.27f), new Vector2(0f, 8f), Vector2.zero);
        }

        private static void BuildToast(Transform root, PaddleHud hud)
        {
            Image box = ReEndKit.Box(root, "Toast", new Color(ReEndKit.Surface1.r, ReEndKit.Surface1.g, ReEndKit.Surface1.b, 0.9f));
            box.raycastTarget = false;
            UIFactory.Anchor(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(430f, 84f));
            hud.ToastRoot = box.rectTransform;
            hud.ToastGroup = box.gameObject.AddComponent<CanvasGroup>();
            hud.ToastGroup.alpha = 0f;
            hud.ToastGroup.blocksRaycasts = false;

            Image edge = ReEndKit.Box(box.transform, "Edge", ReEndKit.Yellow);
            edge.raycastTarget = false;
            UIFactory.SetAnchors(edge.rectTransform, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(5f, 0f));
            hud.ToastBar = edge;

            hud.ToastTitle = ReEndKit.Label(box.transform, "Title", "", 28f, ReEndKit.Yellow, TextAlignmentOptions.MidlineLeft, false, 4f, true);
            hud.ToastTitle.raycastTarget = false;
            UIFactory.SetAnchors(hud.ToastTitle.rectTransform, new Vector2(0f, 0.5f), Vector2.one, new Vector2(24f, 0f), new Vector2(-16f, -4f));
            hud.ToastBody = ReEndKit.Label(box.transform, "Body", "", 22f, ReEndKit.Muted, TextAlignmentOptions.MidlineLeft, true);
            hud.ToastBody.raycastTarget = false;
            UIFactory.SetAnchors(hud.ToastBody.rectTransform, Vector2.zero, new Vector2(1f, 0.5f), new Vector2(24f, 4f), new Vector2(-16f, 0f));
        }

        private static void Place(Transform parent, string name, Color color, float x, float y, float width, float height)
        {
            Image part = ReEndKit.Box(parent, name, color);
            UIFactory.Anchor(part.rectTransform, Vector2.zero, Vector2.zero, new Vector2(x, y), new Vector2(width, height));
        }

        private static void Middle(RectTransform rect, Vector2 position, Vector2 size)
        {
            UIFactory.Anchor(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
        }

        // The treasure window: light beams, a chest drawn from boxes, a row of upgrade slots, OPEN and DONE.
        private static void BuildChestWindow(Transform root, PaddleHud hud)
        {
            PanelParts panel = Overlay(root, "Chest", "TREASURE", new Vector2(1100f, 960f), "SEALED");
            GameObject layer = panel.Root.parent.gameObject;
            ChestWindow window = layer.AddComponent<ChestWindow>();
            window.Frame = panel.Root;
            RectTransform content = panel.Content;
            Vector2 chestAt = new Vector2(0f, -170f);

            // Beams fan out of the chest and sit behind everything else.
            Color[] beamColors =
            {
                new Color(ReEndKit.Yellow.r, ReEndKit.Yellow.g, ReEndKit.Yellow.b, 0.5f),
                new Color(ReEndKit.Purple.r, ReEndKit.Purple.g, ReEndKit.Purple.b, 0.4f),
                new Color(ReEndKit.Purple.r, ReEndKit.Purple.g, ReEndKit.Purple.b, 0.4f),
                new Color(ReEndKit.Cyan.r, ReEndKit.Cyan.g, ReEndKit.Cyan.b, 0.28f),
                new Color(ReEndKit.Cyan.r, ReEndKit.Cyan.g, ReEndKit.Cyan.b, 0.28f),
            };
            float[] beamWidths = { 260f, 200f, 200f, 160f, 160f };
            window.Beams = new Image[beamColors.Length];
            for (int i = 0; i < beamColors.Length; i++)
            {
                Image beam = ReEndKit.Box(content, "Beam" + i, beamColors[i]);
                beam.sprite = ReEndKit.Beam;
                beam.raycastTarget = false;
                UIFactory.Anchor(beam.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), chestAt + new Vector2(0f, 40f), new Vector2(beamWidths[i], 640f));
                window.Beams[i] = beam;
            }

            Image glow = ReEndKit.Box(content, "Glow", new Color(ReEndKit.Yellow.r, ReEndKit.Yellow.g, ReEndKit.Yellow.b, 0.25f));
            glow.sprite = ReEndKit.Glow;
            glow.raycastTarget = false;
            Middle(glow.rectTransform, chestAt, new Vector2(680f, 680f));
            window.Glow = glow;

            // The chest.
            RectTransform chest = UIFactory.CreateRect("Chest", content);
            Middle(chest, chestAt, new Vector2(340f, 230f));
            window.ChestRoot = chest;
            Color wood = new Color32(123, 74, 29, 255), woodDark = new Color32(78, 45, 16, 255), goldDark = new Color32(217, 162, 27, 255);
            Place(chest, "Body", wood, 0f, 0f, 340f, 140f);
            Place(chest, "BodyShade", woodDark, 0f, 0f, 340f, 18f);
            Place(chest, "BandLeft", goldDark, 30f, 0f, 26f, 140f);
            Place(chest, "BandRight", goldDark, 284f, 0f, 26f, 140f);
            Image light = ReEndKit.Box(chest, "Light", ReEndKit.YellowBright);
            UIFactory.Anchor(light.rectTransform, Vector2.zero, Vector2.zero, new Vector2(12f, 124f), new Vector2(316f, 16f));
            window.Light = light;
            Place(chest, "Lock", ReEndKit.Yellow, 145f, 88f, 50f, 56f);
            Place(chest, "Keyhole", woodDark, 165f, 100f, 10f, 22f);

            RectTransform lid = UIFactory.CreateRect("Lid", chest);
            UIFactory.Anchor(lid, Vector2.zero, Vector2.zero, new Vector2(0f, 140f), new Vector2(340f, 80f));
            Image lidFill = lid.gameObject.AddComponent<Image>();
            lidFill.color = new Color32(154, 97, 41, 255);
            Place(lid, "LidTop", new Color32(185, 122, 56, 255), 0f, 62f, 340f, 18f);
            Place(lid, "LidBandLeft", goldDark, 30f, 0f, 26f, 80f);
            Place(lid, "LidBandRight", goldDark, 284f, 0f, 26f, 80f);
            Place(lid, "LidRim", goldDark, 0f, 0f, 340f, 12f);
            window.Lid = lid;

            // Sparks and coins are made at run time into this layer.
            RectTransform fx = UIFactory.CreateRect("Fx", content);
            UIFactory.Stretch(fx);
            window.Fx = fx;
            window.PixelFront = fx.gameObject.AddComponent<PixelFx.PixelFxUi>();

            // Pixel effects behind everything else (the rays behind the chest).
            RectTransform pixelBack = UIFactory.CreateRect("PixelBack", content);
            UIFactory.Stretch(pixelBack);
            pixelBack.SetAsFirstSibling();
            window.PixelBack = pixelBack.gameObject.AddComponent<PixelFx.PixelFxUi>();

            // Upgrade slots.
            window.Slots = new ChestSlot[3];
            for (int i = 0; i < 3; i++)
            {
                Image slotFill = ReEndKit.Box(content, "Slot" + i, ReEndKit.Surface1);
                slotFill.sprite = ReEndKit.CutFill;
                slotFill.type = Image.Type.Sliced;
                slotFill.raycastTarget = false;
                Middle(slotFill.rectTransform, new Vector2(0f, 130f), new Vector2(300f, 230f));
                Image ring = ReEndKit.Box(slotFill.transform, "Ring", ReEndKit.BorderStrong);
                ring.sprite = ReEndKit.CutRing;
                ring.type = Image.Type.Sliced;
                ring.raycastTarget = false;
                UIFactory.Stretch(ring.rectTransform);
                Image stripe = ReEndKit.Box(slotFill.transform, "Stripe", ReEndKit.Yellow);
                stripe.raycastTarget = false;
                UIFactory.SetAnchors(stripe.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(30f, -14f), new Vector2(-30f, -8f));
                Image icon = ReEndKit.Diamond(slotFill.transform, "Icon", 76f, ReEndKit.Yellow);
                icon.raycastTarget = false;
                UIFactory.Anchor(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -88f), Vector2.one * 76f);
                icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                TMP_Text slotName = ReEndKit.Label(slotFill.transform, "Name", "", 30f, ReEndKit.Text, TextAlignmentOptions.Center, false, 2f, true);
                slotName.raycastTarget = false;
                slotName.enableAutoSizing = true;
                slotName.fontSizeMin = 18f;
                slotName.fontSizeMax = 30f;
                UIFactory.SetAnchors(slotName.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 56f), new Vector2(-12f, -150f));
                TMP_Text slotLevel = ReEndKit.Label(slotFill.transform, "Level", "", 26f, ReEndKit.Yellow, TextAlignmentOptions.Center, true, 1f);
                slotLevel.raycastTarget = false;
                UIFactory.SetAnchors(slotLevel.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(12f, 14f), new Vector2(-12f, 54f));
                window.Slots[i] = new ChestSlot { Root = slotFill.rectTransform, Icon = icon, Stripe = stripe, Name = slotName, Level = slotLevel };
            }

            fx.SetAsLastSibling();

            TMP_Text title = ReEndKit.Label(content, "Title", "TREASURE FOUND!", 64f, ReEndKit.Yellow, TextAlignmentOptions.Center, false, 6f, true);
            title.raycastTarget = false;
            UIFactory.SetAnchors(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -110f), new Vector2(0f, -10f));
            window.Title = title;

            window.OpenButton = ReEndKit.MakeButton(content, "Open", "OPEN", new Vector2(460f, 104f), ButtonStyle.Primary, out _, 48f);
            UIFactory.Anchor((RectTransform)window.OpenButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(460f, 104f));
            window.DoneButton = ReEndKit.MakeButton(content, "Done", "DONE", new Vector2(460f, 104f), ButtonStyle.Primary, out _, 48f);
            UIFactory.Anchor((RectTransform)window.DoneButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(460f, 104f));

            // A white flash over the whole screen.
            Image flash = ReEndKit.Box(layer.transform, "Flash", new Color(1f, 1f, 1f, 0f));
            flash.raycastTarget = false;
            UIFactory.Stretch(flash.rectTransform);
            window.Flash = flash;

            hud.ChestPanel = layer;
            hud.Chest = window;
        }

        // A full-screen dim layer with a centred panel; the layer is Root.parent.
        // solid: a full-screen opaque backdrop (menu screens) that hides the game behind it; otherwise a dark see-through shade.
        private static PanelParts Overlay(Transform root, string name, string title, Vector2 size, string status, bool solid = false)
        {
            Image dim = UIFactory.CreatePanel(root, name);
            dim.color = solid ? new Color(0.032f, 0.036f, 0.048f, 1f) : new Color(0.02f, 0.02f, 0.025f, 0.93f);
            PanelParts panel = ReEndKit.MakePanel(dim.transform, "Frame", title, size, status);
            if (solid)
            {
                // Faint contour lines and dark corners, behind the frame.
                Image topo = ReEndKit.Box(dim.transform, "Topography", new Color(1f, 0.83f, 0.16f, 0.07f));
                topo.sprite = ReEndKit.Topo;
                topo.type = Image.Type.Tiled;
                topo.raycastTarget = false;
                UIFactory.Stretch(topo.rectTransform);
                Image shade = ReEndKit.Box(dim.transform, "Vignette", Color.black);
                shade.sprite = ReEndKit.Vignette;
                shade.raycastTarget = false;
                UIFactory.Stretch(shade.rectTransform);
                shade.rectTransform.SetAsFirstSibling();
                topo.rectTransform.SetAsFirstSibling();
            }
            UIFactory.Anchor(panel.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            // scaleIn
            UiReveal reveal = panel.Root.gameObject.AddComponent<UiReveal>();
            reveal.Offset = Vector2.zero;
            reveal.FromScale = 0.96f;
            reveal.Duration = 0.25f;
            return panel;
        }

        private static TMP_Text Subtitle(RectTransform content, string text)
        {
            TMP_Text label = ReEndKit.Label(content, "Subtitle", text, 28f, ReEndKit.Muted, TextAlignmentOptions.TopLeft, true);
            UIFactory.SetAnchors(label.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -56f), Vector2.zero);
            return label;
        }

        // A small REROLL button inside the bottom of a card; it buys a new card in this one's place.
        private static void AddReroll(HudCard card, float cardWidth)
        {
            Vector2 size = new Vector2(cardWidth - 60f, 58f);
            card.Reroll = ReEndKit.MakeButton(card.Button.transform, "Reroll", "REROLL", size, ButtonStyle.Secondary, out card.RerollText, 24f);
            UIFactory.Anchor((RectTransform)card.Reroll.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), size);
        }

        private static Button SlotButton(RectTransform content, string name, float x, out TMP_Text text)
        {
            Vector2 size = new Vector2(330f, 50f);
            Button button = ReEndKit.MakeButton(content, name, "", size, ButtonStyle.Secondary, out text, 22f);
            UIFactory.Anchor((RectTransform)button.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(x, 0f), size);
            return button;
        }

        // A row of cards centred in the content area, one step apart. `top` is the gap under the content's top edge.
        private static HudCard[] BuildCards(RectTransform content, int count, Vector2 size, float top, float step, bool compact)
        {
            HudCard[] cards = new HudCard[count];
            for (int i = 0; i < count; i++)
            {
                cards[i] = ReEndKit.MakeCard(content, "Card" + i, size, compact);
                UiReveal reveal = cards[i].Button.gameObject.AddComponent<UiReveal>();
                reveal.Delay = 0.12f * i;
                reveal.Duration = 0.35f;
                UIFactory.Anchor((RectTransform)cards[i].Button.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2((i - (count - 1) * 0.5f) * step, -top), size);
            }
            return cards;
        }

        // Anchors a rect to a band under the top edge: x from left / right insets, y from top offsets.
        private static void Top(RectTransform rect, float anchorLeft, float anchorRight, float left, float right, float yTop, float yBottom)
        {
            UIFactory.SetAnchors(rect, new Vector2(anchorLeft, 1f), new Vector2(anchorRight, 1f), new Vector2(left, yBottom), new Vector2(right, yTop));
        }

        // A tall hold-to-move button.
        private static HoldButton Arrow(Transform parent, string name, string label, Vector2 anchor, Vector2 position)
        {
            Vector2 size = new Vector2(80f, 115f);
            Button button = ReEndKit.MakeButton(parent, name, label, size, ButtonStyle.Secondary, out TMP_Text text, 52f);
            text.characterSpacing = 0f;
            UIFactory.Anchor((RectTransform)button.transform, anchor, anchor, position, size);
            return button.gameObject.AddComponent<HoldButton>();
        }

        // A section of the loadout list: heading and count over a hairline, then rows with a diamond bullet.
        private static HudSection BuildSection(RectTransform parent, string name, float yTop, int rows)
        {
            HudSection section = new HudSection { Rows = new HudRow[rows] };
            section.Heading = ReEndKit.Label(parent, name + "Heading", "", 24f, ReEndKit.Muted, TextAlignmentOptions.MidlineLeft, false, 5f, true);
            Top(section.Heading.rectTransform, 0f, 0.6f, 0f, 0f, yTop, yTop - 40f);
            section.Count = ReEndKit.Label(parent, name + "Count", "", 26f, ReEndKit.Yellow, TextAlignmentOptions.MidlineRight, false, 2f, true);
            Top(section.Count.rectTransform, 0.6f, 1f, 0f, 0f, yTop, yTop - 40f);
            Image line = ReEndKit.Divider(parent, name + "Rule");
            Top(line.rectTransform, 0f, 1f, 0f, 0f, yTop - 42f, yTop - 44f);

            for (int i = 0; i < rows; i++)
            {
                float y = yTop - 50f - i * 34f;
                HudRow row = new HudRow();
                RectTransform rect = UIFactory.CreateRect(name + "Row" + i, parent);
                Top(rect, 0f, 1f, 0f, 0f, y, y - 32f);
                row.Root = rect.gameObject;
                Image bullet = ReEndKit.Diamond(rect, "Bullet", 9f, ReEndKit.Yellow);
                bullet.raycastTarget = false;
                UIFactory.Anchor(bullet.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), Vector2.one * 9f);
                row.Name = ReEndKit.Label(rect, "Name", "", 28f, ReEndKit.Text, TextAlignmentOptions.MidlineLeft, false, 1f);
                row.Name.raycastTarget = false;
                UIFactory.SetAnchors(row.Name.rectTransform, Vector2.zero, Vector2.one, new Vector2(28f, 0f), new Vector2(-170f, 0f));
                row.Value = ReEndKit.Label(rect, "Value", "", 24f, ReEndKit.Yellow, TextAlignmentOptions.MidlineRight, true, 1f, true);
                row.Value.raycastTarget = false;
                UIFactory.SetAnchors(row.Value.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(-170f, 0f), Vector2.zero);
                section.Rows[i] = row;
            }
            return section;
        }

        // The strip under a deck heading where its cards are laid out.
        private static RectTransform BuildStackArea(RectTransform parent, string name, float yTop)
        {
            RectTransform area = UIFactory.CreateRect(name, parent);
            Top(area, 0f, 1f, 0f, 0f, yTop, yTop - 190f);
            return area;
        }

        private static HudView BuildHudView(Transform canvasRoot)
        {
            HudView view = new HudView();
            RectTransform root = UIFactory.CreateRect("Hud", canvasRoot);
            UIFactory.Stretch(root);
            view.Root = root.gameObject;

            // Left: status
            PanelParts status = ReEndKit.MakePanel(root, "StatusPanel", "STATUS", new Vector2(520f, 560f), "ONLINE", 64f, 26f);
            UIFactory.Anchor(status.Root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -90f), new Vector2(520f, 560f));
            view.StatusLight = status.Light;
            view.StatusText = status.Status;
            RectTransform c = status.Content;

            view.PhaseText = ReEndKit.Label(c, "Phase", "PHASE 1", 52f, ReEndKit.Yellow, TextAlignmentOptions.MidlineLeft, false, 5f, true);
            Top(view.PhaseText.rectTransform, 0f, 1f, 0f, 0f, 0f, -70f);
            view.TimeText = ReEndKit.Label(c, "Time", "00:00", 38f, ReEndKit.Text, TextAlignmentOptions.MidlineLeft, true);
            Top(view.TimeText.rectTransform, 0f, 0.5f, 0f, 0f, -72f, -122f);
            view.CoinText = ReEndKit.Label(c, "Coins", "COIN 0", 30f, ReEndKit.Yellow, TextAlignmentOptions.MidlineRight, false, 2f, true);
            Top(view.CoinText.rectTransform, 0.5f, 1f, 0f, 0f, -72f, -122f);

            // A tech glow rule under the clock.
            Image rule = ReEndKit.TechDivider(c, "Rule");
            Top(rule.rectTransform, 0f, 1f, 0f, 0f, -130f, -133f);

            TMP_Text hpLabel = ReEndKit.Label(c, "HpLabel", "HP", 24f, ReEndKit.Muted, TextAlignmentOptions.MidlineLeft, true, 2f);
            Top(hpLabel.rectTransform, 0f, 0.5f, 0f, 0f, -148f, -178f);
            view.HpValue = ReEndKit.Label(c, "HpValue", "", 28f, ReEndKit.Yellow, TextAlignmentOptions.MidlineRight, false, 2f, true);
            Top(view.HpValue.rectTransform, 0.5f, 1f, 0f, 0f, -148f, -178f);
            view.HpBar = ReEndKit.MakeBar(c, "HpBar", ReEndKit.Green, true);
            Top((RectTransform)view.HpBar.transform, 0f, 1f, 0f, 0f, -184f, -194f);

            view.XpLabel = ReEndKit.Label(c, "XpLabel", "LV 1", 24f, ReEndKit.Muted, TextAlignmentOptions.MidlineLeft, true, 2f);
            Top(view.XpLabel.rectTransform, 0f, 0.5f, 0f, 0f, -222f, -252f);
            view.XpValue = ReEndKit.Label(c, "XpValue", "", 26f, ReEndKit.Yellow, TextAlignmentOptions.MidlineRight, false, 2f, true);
            Top(view.XpValue.rectTransform, 0.5f, 1f, 0f, 0f, -222f, -252f);
            view.XpBar = ReEndKit.MakeBar(c, "XpBar", ReEndKit.Purple, false);
            Top((RectTransform)view.XpBar.transform, 0f, 1f, 0f, 0f, -258f, -268f);

            // The skill meter: charges as bricks break, then waits to be fired.
            view.SkillLabel = ReEndKit.Label(c, "SkillLabel", "SKILL", 24f, ReEndKit.Muted, TextAlignmentOptions.MidlineLeft, true, 2f);
            Top(view.SkillLabel.rectTransform, 0f, 0.5f, 0f, 0f, -274f, -298f);
            view.SkillValue = ReEndKit.Label(c, "SkillValue", "", 26f, ReEndKit.Yellow, TextAlignmentOptions.MidlineRight, false, 2f, true);
            Top(view.SkillValue.rectTransform, 0.5f, 1f, 0f, 0f, -274f, -298f);
            view.SkillBar = ReEndKit.MakeBar(c, "SkillBar", ReEndKit.Cyan, false);
            Top((RectTransform)view.SkillBar.transform, 0f, 1f, 0f, 0f, -302f, -310f);
            view.SkillHint = ReEndKit.Label(c, "SkillHint", "", 20f, ReEndKit.Muted, TextAlignmentOptions.MidlineLeft, true, 1f);
            view.SkillHint.enableAutoSizing = true;
            view.SkillHint.fontSizeMin = 11f;
            view.SkillHint.fontSizeMax = 20f;
            view.SkillHint.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            Top(view.SkillHint.rectTransform, 0f, 0.5f, 0f, 0f, -314f, -336f);

            view.EffectsText = ReEndKit.Label(c, "Effects", "", 20f, ReEndKit.Cyan, TextAlignmentOptions.TopRight, true, 1f);
            view.EffectsText.enableAutoSizing = true;
            view.EffectsText.fontSizeMin = 12f;
            view.EffectsText.fontSizeMax = 20f;
            Top(view.EffectsText.rectTransform, 0.5f, 1f, 0f, 0f, -314f, -336f);
            view.ComboText = ReEndKit.Label(c, "Combos", "", 20f, ReEndKit.Green, TextAlignmentOptions.TopLeft, true, 1f);
            view.ComboText.enableAutoSizing = true;
            view.ComboText.fontSizeMin = 12f;
            view.ComboText.fontSizeMax = 20f;
            Top(view.ComboText.rectTransform, 0f, 1f, 0f, 0f, -338f, -360f);

            view.PauseButton = ReEndKit.MakeButton(c, "Pause", "PAUSE", new Vector2(200f, 60f), ButtonStyle.Secondary, out _, 26f);
            UIFactory.Anchor((RectTransform)view.PauseButton.transform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(200f, 60f));
            view.SkillButton = ReEndKit.MakeButton(c, "SkillButton", "SKILL", new Vector2(260f, 60f), ButtonStyle.Primary, out view.SkillButtonText, 24f);
            UIFactory.Anchor((RectTransform)view.SkillButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(260f, 60f));

            // Under it: the event log (what the player did and what happened), like the library's data stream.
            PanelParts log = ReEndKit.MakePanel(root, "LogPanel", "EVENT LOG", new Vector2(520f, 316f), "LIVE", 52f, 22f);
            UIFactory.Anchor(log.Root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -674f), new Vector2(520f, 316f));
            UIFactory.SetAnchors(log.Content, Vector2.zero, Vector2.one, new Vector2(20f, 14f), new Vector2(-20f, -52f - 12f));
            log.Content.gameObject.AddComponent<RectMask2D>();
            view.LogText = ReEndKit.Label(log.Content, "Lines", "", 18f, ReEndKit.Text, TextAlignmentOptions.BottomLeft, true);
            view.LogText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            view.LogText.raycastTarget = false;
            view.LogText.lineSpacing = 6f;
            UIFactory.Stretch(view.LogText.rectTransform);

            // Right: loadout
            PanelParts loadout = ReEndKit.MakePanel(root, "LoadoutPanel", "LOADOUT", new Vector2(520f, 900f), "DECK");
            UIFactory.Anchor(loadout.Root, Vector2.one, Vector2.one, new Vector2(-40f, -90f), new Vector2(520f, 900f));
            RectTransform l = loadout.Content;
            view.Balls = BuildSection(l, "Balls", 0f, 0);
            view.Skills = BuildSection(l, "Skills", -252f, 0);
            view.Passives = BuildSection(l, "Passives", -504f, 4);
            view.Balls.Stack = BuildStackArea(l, "BallStack", -52f);
            view.Skills.Stack = BuildStackArea(l, "SkillStack", -304f);
            view.ShuffleButton = ReEndKit.MakeButton(l, "Shuffle", "SHUFFLE", new Vector2(464f, 60f), ButtonStyle.Secondary, out view.ShuffleText, 26f);
            UIFactory.Anchor((RectTransform)view.ShuffleButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(464f, 60f));

            // Left and right arrows in the gaps beside the field, for thumbs.
            view.Left = Arrow(root, "ArrowLeft", "<", new Vector2(0f, 1f), new Vector2(575f, -950f));
            view.Right = Arrow(root, "ArrowRight", ">", new Vector2(1f, 1f), new Vector2(-575f, -950f));

            return view;
        }
    }
}
