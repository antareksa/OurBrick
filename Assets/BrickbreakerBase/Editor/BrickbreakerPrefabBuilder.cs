using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BrickbreakerBase.EditorTools
{
    // Generates the game's prefabs (and the sprites/material they use) from the original factory
    // code, so they look the same as the code-built game did. Edit the prefabs freely afterwards;
    // re-running Build Prefabs overwrites them.
    public static class BrickbreakerPrefabBuilder
    {
        public const string PrefabFolder = "Assets/BrickbreakerBase/Prefabs";
        public const string ArtFolder = "Assets/BrickbreakerBase/Art";

        // Field layout: 6 columns at x = -3..3 (bricks sit at x = -2.5..2.5), top wall at y = 4.
        // There is deliberately no floor -- balls fall out the bottom and are returned.
        private static readonly Color WallColor = new Color(0.18f, 0.2f, 0.28f, 1f);
        private static readonly Color DangerLineColor = new Color(1f, 1f, 1f, 0.25f);
        private static readonly Vector3 CollectPointPosition = new Vector3(-4.6f, -6.4f, 0f);
        private static readonly Color PipColor = new Color(0.9f, 0.25f, 0.3f, 1f);

        // Story 008: 8 brick rows (y -4.5..3.5 centres, breach row at -4.5), danger line at -5, top
        // wall one row higher (centre 5.5). The launcher sits in the strip under the danger line.
        private const float DangerLineY = -5f;
        private const float TopWallY = 5.5f;
        private const float LauncherY = -5.5f;
        private const float AimDotsPerUnit = 4f;
        private const float BallSpeed = 7f;

        // Camera framing the field (orthographic).
        // Shows y -6.2..6.2: top wall (up to 6), launcher strip (down to -6) with margin. Width at
        // 9:16 is 6.98, still more than the 6-wide playfield.
        private const float CameraSize = 6.2f;
        private static readonly Vector3 CameraPosition = new Vector3(0f, 0f, -10f);
        private static readonly Color BackgroundColor = new Color(0.07f, 0.08f, 0.12f, 1f);

        private static Sprite _square;
        private static Sprite _circle;
        private static Material _aimMaterial;

        [MenuItem("Tools/Brickbreaker Base/Build Prefabs")]
        private static void BuildPrefabsFromMenu()
        {
            if (AssetDatabase.IsValidFolder(PrefabFolder) &&
                !EditorUtility.DisplayDialog("Brickbreaker Base",
                    "Rebuild all prefabs in " + PrefabFolder + "? Any edits you made to them will be overwritten.",
                    "Rebuild", "Cancel"))
            {
                return;
            }

            BuildPrefabs();
        }

        public static void BuildPrefabs()
        {
            EnsureFolder(PrefabFolder);
            EnsureFolder(ArtFolder);

            _square = SaveSprite(WorldFactory.Square.texture, "Square", 1f, FilterMode.Point);
            _circle = SaveSprite(WorldFactory.Circle.texture, "Circle", 64f, FilterMode.Bilinear);
            _aimMaterial = SaveAimMaterial();

            Save(WorldFactory.CreateBrick(null).gameObject, "Brick");
            Save(WorldFactory.CreateBall(null, BallSpeed).gameObject, "Ball");
            Save(WorldFactory.CreateCoin(false).gameObject, "SilverCoin");
            Save(WorldFactory.CreateCoin(true).gameObject, "GoldCoin");
            Save(BuildField(), "Field");
            Save(BuildLauncher(), "Launcher");

            GameObject pip = Save(BuildPip(), "HealthPip");
            Save(BuildHud(pip.GetComponent<Image>()), "HUD");

            // Last: it references the Brick, Ball and Coin prefabs saved above.
            Save(BuildManagers(), "Managers");

            AssetDatabase.SaveAssets();
            Debug.Log("[Brickbreaker Base] Prefabs built in " + PrefabFolder + ".");
        }

        // ---- Scene setup ----

        [MenuItem("GameObject/Brickbreaker Base/Game", false, 10)]
        private static void CreateGameFromMenu(MenuCommand command)
        {
            SetupScene();
        }

        // Places Managers, Field, Launcher and HUD prefab instances in the open scene and connects
        // the references between them (scene objects can't be referenced from inside a prefab).
        // Also frames the camera and adds an EventSystem. Builds the prefabs first if needed.
        public static GameManager SetupScene()
        {
            if (Load<GameManager>("Managers") == null) BuildPrefabs();

            GameManager gm = PlaceInstance<GameManager>("Managers");
            GameObject field = PlaceInstance<Transform>("Field").gameObject;
            LauncherController launcher = PlaceInstance<LauncherController>("Launcher");
            GameObject hud = PlaceInstance<Transform>("HUD").gameObject;

            Camera camera = SetupCamera();
            EnsureEventSystem();

            gm.CollectPoint = field.transform.Find("CollectPoint");
            gm.LaunchManager.LauncherController = launcher;
            launcher.Camera = camera;
            launcher.BallCountText = FindChild<TMP_Text>(hud, "BallCount");

            PrefabUtility.RecordPrefabInstancePropertyModifications(gm);
            PrefabUtility.RecordPrefabInstancePropertyModifications(gm.LaunchManager);
            PrefabUtility.RecordPrefabInstancePropertyModifications(launcher);

            EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
            Selection.activeObject = gm.gameObject;
            return gm;
        }

        private static Camera SetupCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                go.tag = "MainCamera";
                Undo.RegisterCreatedObjectUndo(go, "Create Brickbreaker Game");
                camera = go.GetComponent<Camera>();
            }

            Undo.RecordObject(camera, "Frame Brickbreaker Camera");
            Undo.RecordObject(camera.transform, "Frame Brickbreaker Camera");
            camera.orthographic = true;
            camera.orthographicSize = CameraSize;
            camera.transform.SetPositionAndRotation(CameraPosition, Quaternion.identity);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;

            return camera;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;

            GameObject go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
            Undo.RegisterCreatedObjectUndo(go, "Create Brickbreaker Game");
        }

        private static T FindChild<T>(GameObject root, string name) where T : Component
        {
            foreach (T component in root.GetComponentsInChildren<T>(true))
            {
                if (component.name == name) return component;
            }

            return null;
        }

        private static T PlaceInstance<T>(string prefabName) where T : Component
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(prefabName));
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Create Brickbreaker Game");
            return instance.GetComponent<T>();
        }

        private static T Load<T>(string prefabName) where T : Component
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(prefabName));
            return prefab != null ? prefab.GetComponent<T>() : null;
        }

        // ---- Prefab contents ----

        private static GameObject BuildField()
        {
            GameObject go = new GameObject("Field");
            Transform world = go.transform;

            WorldFactory.CreateWall("WallLeft", new Vector2(-3.5f, 0f), new Vector2(1f, 14f), WallColor, world);
            WorldFactory.CreateWall("WallRight", new Vector2(3.5f, 0f), new Vector2(1f, 14f), WallColor, world);
            WorldFactory.CreateWall("WallTop", new Vector2(0f, TopWallY), new Vector2(8f, 1f), WallColor, world);

            // Danger line under the bottom brick row -- visual only.
            WorldFactory.CreateLine("DangerLine", new Vector2(0f, DangerLineY), new Vector2(6f, 0.04f), DangerLineColor, world);

            Transform collectPoint = new GameObject("CollectPoint").transform;
            collectPoint.SetParent(world, false);
            collectPoint.localPosition = CollectPointPosition;

            return go;
        }

        private static GameObject BuildLauncher()
        {
            GameObject go = new GameObject("Launcher");
            go.transform.position = new Vector3(0f, LauncherY, 0f);

            LauncherController launcher = go.AddComponent<LauncherController>();
            launcher.LaunchPosition = go.transform;

            GameObject aimLineGo = new GameObject("AimLine");
            aimLineGo.transform.SetParent(go.transform, false);
            LineRenderer aimLine = aimLineGo.AddComponent<LineRenderer>();
            WorldFactory.ConfigureAimLine(aimLine, AimDotsPerUnit);
            launcher.AimLineRenderer = aimLine;
            launcher.AimEndMarker = WorldFactory.CreateAimMarker(go.transform);

            return go;
        }

        private static GameObject BuildPip()
        {
            Image pip = UIFactory.CreateImage(null, "HealthPip", PipColor);
            pip.rectTransform.sizeDelta = new Vector2(40f, 40f);
            return pip.gameObject;
        }

        private static GameObject BuildHud(Image pipPrefab)
        {
            Canvas canvas = UIFactory.CreateCanvas("HUD");
            HudBuilder.Build(canvas.transform, out TMP_Text ballCountText);
            ballCountText.name = "BallCount";

            canvas.GetComponentInChildren<HealthHUD>().PipPrefab = pipPrefab;

            return canvas.gameObject;
        }

        // Every manager on one object (BrickManager on a child, so spawned bricks group under it).
        // Tune the rules here: MaxHp on GameManager, ball costs/speed on LaunchManager, coin values
        // on CoinManager, sounds on SoundManager.
        private static GameObject BuildManagers()
        {
            GameObject go = new GameObject("Managers");

            GameManager gm = go.AddComponent<GameManager>();
            gm.StateMachine = go.AddComponent<GameStateMachine>();

            SoundManager sound = go.AddComponent<SoundManager>();
            AudioSource audioSource = go.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            sound.AudioSource = audioSource;
            gm.SoundManager = sound;

            CoinManager coins = go.AddComponent<CoinManager>();
            coins.SilverCoinPrefab = Load<CoinPickup>("SilverCoin");
            coins.GoldCoinPrefab = Load<CoinPickup>("GoldCoin");
            gm.CoinManager = coins;

            gm.UpgradeConfig = UpgradeAssetBuilder.EnsureAssets();

            LaunchManager launchManager = go.AddComponent<LaunchManager>();
            launchManager.BallPrefab = Load<BallController>("Ball");
            gm.LaunchManager = launchManager;

            GameObject bricks = new GameObject("Bricks");
            bricks.transform.SetParent(go.transform, false);
            BrickManager brickManager = bricks.AddComponent<BrickManager>();
            brickManager.BrickPrefab = Load<BrickController>("Brick");
            gm.BrickManager = brickManager;

            return go;
        }

        // ---- Assets ----

        // Swaps the runtime-generated sprites/material for the saved assets, saves the prefab and
        // removes the temporary scene object.
        private static GameObject Save(GameObject go, string name)
        {
            go.name = name;

            foreach (SpriteRenderer spriteRenderer in go.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (spriteRenderer.sprite == WorldFactory.Square) spriteRenderer.sprite = _square;
                else if (spriteRenderer.sprite == WorldFactory.Circle) spriteRenderer.sprite = _circle;
            }

            foreach (LineRenderer line in go.GetComponentsInChildren<LineRenderer>(true))
            {
                line.sharedMaterial = _aimMaterial;
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath(name));
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static Sprite SaveSprite(Texture2D source, string name, float pixelsPerUnit, FilterMode filter)
        {
            string path = ArtFolder + "/" + name + ".png";
            File.WriteAllBytes(path, source.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = filter;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // 1 opaque texel then 1 transparent texel, tiled along the aim line.
        private static Material SaveAimMaterial()
        {
            string texturePath = ArtFolder + "/AimDots.png";
            Texture2D dots = new Texture2D(2, 1, TextureFormat.RGBA32, false);
            dots.SetPixel(0, 0, Color.white);
            dots.SetPixel(1, 0, new Color(1f, 1f, 1f, 0f));
            dots.Apply();
            File.WriteAllBytes(texturePath, dots.EncodeToPNG());
            Object.DestroyImmediate(dots);
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

            string materialPath = ArtFolder + "/AimLine.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.shader = shader;
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            material.mainTextureScale = new Vector2(AimDotsPerUnit, 1f);
            EditorUtility.SetDirty(material);

            return material;
        }

        private static string PrefabPath(string name) => PrefabFolder + "/" + name + ".prefab";

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
