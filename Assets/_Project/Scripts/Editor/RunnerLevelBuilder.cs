using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using PixelAdventure.Gameplay;
using PixelAdventure.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static partial class RunnerLevelBuilder
    {
        public const string SceneName = "Level 01 - Orchard Run";
        public const string ScenePath = "Assets/_Project/Scenes/Levels/Chapter02/" + SceneName + ".unity";
        public const string PlayerPath = "Assets/_Project/Prefabs/Gameplay/RunnerPlayer.prefab";
        const string Art = "Assets/_Project/Art/Environments/Orchard";
        const string Animations = "Assets/_Project/Animation/Runner";
        const string Pack = "Assets/Pixel Adventure 1/Assets/";
        const float Cell = .16f;
        static Material material;
        static Font font;
        static Dictionary<string, Tile> tiles;
        static Dictionary<string, Sprite> props;
        static CharacterAnimations[] sets;
        static Sprite square;
        static Camera camera;
        static PlayerController player;
        static Scene scene;

        [MenuItem("Tools/Jumpberry/Build Chapter 2 Orchard Run")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Build outside Play Mode.");
            Folder(Art); Folder(Animations); Folder("Assets/_Project/Prefabs/Gameplay"); Folder("Assets/_Project/Scenes/Levels/Chapter02");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) { WireChapter(); return; }
            ImportOrchard();
            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Resources/Fonts & Materials/BeVietnamPro-ExtraBold.ttf");
            material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("9dfc825aed78fcd4ba02077103263b40"));
            tiles = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Tilemaps/Pixel Adventure Maps/Terrain Tiles.asset").OfType<Tile>().ToDictionary(t => t.name);
            props = AssetDatabase.LoadAllAssetsAtPath(Art + "/Orchard Props.png").OfType<Sprite>().ToDictionary(s => s.name);
            sets = AssetDatabase.FindAssets("t:CharacterAnimations", new[] { "Assets/_Project/Animation/Characters" })
                .Select(g => AssetDatabase.LoadAssetAtPath<CharacterAnimations>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            square = WhiteSquare();
            Scene original = SceneManager.GetActiveScene();
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); cam.tag = "MainCamera";
                camera = cam.GetComponent<Camera>(); camera.orthographic = true; camera.orthographicSize = 1.2f;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color32(109, 224, 193, 255);
                camera.allowHDR = false; camera.allowMSAA = false; cam.transform.position = new Vector3(2.23f, .35f, -10);
                GameObject actor = (GameObject)PrefabUtility.InstantiatePrefab(BuildPlayerPrefab(), scene);
                actor.name = "Runner Player"; actor.transform.position = new Vector3(1.28f, .14f, 0); player = actor.GetComponent<PlayerController>();
                var follow = cam.AddComponent<RunnerCamera>(); Set(follow, d => Ref(d, "target", actor.transform));
                BuildScenery();
                Transform terrainRoot = New("Terrain - edit Tilemaps").transform;
                terrainRoot.gameObject.AddComponent<Grid>().cellSize = new Vector3(Cell, Cell, 0);
                Tilemap floor = Map("Running Ground - paint here", terrainRoot);
                var gaps = new[] { new Vector2Int(40, 43), new Vector2Int(140, 143), new Vector2Int(200, 203) };
                bool Gap(int x) => gaps.Any(g => x >= g.x && x <= g.y);
                for (int x = 0; x < 324; x++)
                {
                    if (Gap(x)) continue;
                    int column = x == 0 || Gap(x - 1) ? 6 : x == 323 || Gap(x + 1) ? 8 : 7;
                    for (int y = -5; y < 0; y++)
                        floor.SetTile(new Vector3Int(x, y, 0), tiles[$"Green Grass {column:00}-{(y == -1 ? 0 : y == -5 ? 2 : 1):00}"]);
                }
                var floorBody = floor.gameObject.AddComponent<Rigidbody2D>(); floorBody.bodyType = RigidbodyType2D.Static;
                var floorCollider = floor.gameObject.AddComponent<TilemapCollider2D>(); floorCollider.extrusionFactor = .0005f;
                floorCollider.sharedMaterial = PhysicsMaterial(); floorCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
                var composite = floor.gameObject.AddComponent<CompositeCollider2D>(); composite.geometryType = CompositeCollider2D.GeometryType.Polygons; composite.vertexDistance = .001f;
                Transform obstacles = New("Obstacles and Trolls").transform;
                foreach (Vector2Int g in gaps)
                {
                    Quad("Pit Shadow", obstacles, new Vector2((g.x + g.y + 1) * Cell * .5f, -.4f), new Vector2((g.y - g.x + 1) * Cell, .8f), new Color32(46, 31, 53, 255), -1);
                    for (int x = g.x; x <= g.y; x++)
                    {
                        var spikes = Sprite("Pit Spikes", obstacles, new Vector2((x + .5f) * Cell, -.27f), Frames("Traps/Spikes/Idle.png")[0], 3);
                        var box = spikes.gameObject.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(.15f, .09f);
                        spikes.gameObject.AddComponent<GameplayHazard>();
                    }
                }
                Beam("01 - Practice slide beam", obstacles, new Vector2(10.4f, .16f), 8);
                Sign("Jump lesson", obstacles, new Vector2(5.48f, 0), "NHẢY!");
                Sign("Slide lesson", obstacles, new Vector2(9.35f, 0), "TRƯỢT!");
                GameObject drop = Beam("02 - Troll - The polite beam", obstacles, new Vector2(17.6f, .56f), 8);
                GameObject before = WorldText("Looks clear", obstacles, new Vector2(17.2f, 1.0f), "ĐƯỜNG THOÁNG!", .96f, 34);
                GameObject after = WorldText("Duck warning", obstacles, new Vector2(17.2f, 1.0f), "CÚI XUỐNG!", .96f, 36); after.SetActive(false);
                MovingTroll(drop, obstacles, new Vector2(17.6f, .16f), 15.8f, .28f, false, before, after,
                    "Looks tall, then politely bows into a low beam. The downward move finishes before arrival; slide under it.");
                Beam("03 - Practice slide return", obstacles, new Vector2(35.84f, .16f), 8);
                Prop("Fake finish arch", obstacles, "FinishArch", new Vector2(30.8f, 0), 1.0f, 4);
                GameObject fakeBefore = WorldText("Fake finish promise", obstacles, new Vector2(30.8f, 1.13f), "VỀ ĐÍCH!", .84f, 39);
                GameObject fakeAfter = WorldText("Fake finish joke", obstacles, new Vector2(30.8f, 1.13f), "ĐÍCH GIẢ! :)", .84f, 35); fakeAfter.SetActive(false);
                GameObject confetti = WorldConfetti(obstacles, new Vector2(30.8f, .9f));
                var gag = New("04 - Troll - False finish", obstacles).AddComponent<RunnerCheckpointGag>(); gag.transform.position = new Vector2(30.3f, 0);
                Set(gag, d => { Ref(d, "player", player); Ref(d, "celebration", confetti); Ref(d, "celebrationAnimator", confetti.GetComponent<Animator>()); Ref(d, "beforeLabel", fakeBefore); Ref(d, "afterLabel", fakeAfter); });
                Sign("Keep watching the road", obstacles, new Vector2(31.25f, 0), "CÒN NỮA!");
                var crate = Sprite("05 - Troll - Cowardly crate", obstacles, new Vector2(41.6f, .14f), Frames("Items/Boxes/Box1/Idle.png")[0], 6).gameObject;
                var crateCollider = crate.AddComponent<BoxCollider2D>(); crateCollider.size = new Vector2(.24f, .24f); crateCollider.isTrigger = true;
                crate.AddComponent<GameplayHazard>();
                GameObject crateBefore = WorldText("Crate temptation", obstacles, new Vector2(41.2f, 1.12f), "NHẢY QUA THÙNG?", 1.0f, 30);
                GameObject crateAfter = WorldText("Crate joke", obstacles, new Vector2(41.2f, 1.12f), "THÙNG TỰ NÉ!", 1.0f, 34); crateAfter.SetActive(false);
                MovingTroll(crate, obstacles, new Vector2(41.6f, .80f), 40.4f, .18f, true, crateBefore, crateAfter,
                    "The crate jumps out of your way. Keep running underneath; jumping into it is the joke.");
                Transform fruitRoot = New("Fruit - 20 optional pickups").transform;
                Vector2[] fruit = { new Vector2(2.5f,.18f),new Vector2(3.8f,.18f),new Vector2(6.56f,.65f),new Vector2(7.04f,.35f),
                    new Vector2(10.72f,.08f),new Vector2(11.36f,.08f),new Vector2(13,.18f),new Vector2(14.8f,.18f),
                    new Vector2(17.92f,.08f),new Vector2(18.56f,.08f),new Vector2(22.56f,.65f),new Vector2(23.04f,.35f),
                    new Vector2(24.8f,.18f),new Vector2(27.2f,.18f),new Vector2(29.4f,.18f),new Vector2(32.16f,.65f),new Vector2(32.64f,.35f),
                    new Vector2(36.16f,.08f),new Vector2(36.8f,.08f),new Vector2(44.8f,.18f) };
                for (int i = 0; i < fruit.Length; i++) Fruit(fruitRoot, fruit[i], i);
                GameObject ui = (GameObject)PrefabUtility.InstantiatePrefab(HomeMenuBuilder.BuildRunnerUi(), scene);
                ChapterRun run = ui.GetComponent<ChapterRun>();
                var level = New("Gameplay Level").AddComponent<GameplayLevel>(); level.Configure(player, run, fruit.Length);
                Set(level, d => d.FindProperty("finishAtExit").boolValue = true);
                var course = New("Runner Course - 400m").AddComponent<RunnerCourse>();
                Transform start = New("Start - 0m", course.transform).transform; start.position = new Vector2(1.28f, 0);
                Transform finish = New("Finish - 400m", course.transform).transform; finish.position = new Vector2(49.28f, 0);
                Prop("Real finish arch", finish, "FinishArch", new Vector2(49.28f, 0), 1.1f, 4);
                WorldText("Real finish sign", finish, new Vector2(49.28f, 1.23f), "ĐÍCH THẬT!", 1.0f, 38);
                Set(course, d =>
                {
                    Ref(d, "level", level); Ref(d, "startPoint", start); Ref(d, "finishPoint", finish);
                    Ref(d, "distanceLabel", ui.GetComponentsInChildren<Text>(true).Single(t => t.name == "Distance Label"));
                    Ref(d, "distanceFill", ui.GetComponentsInChildren<Image>(true).Single(t => t.name == "Distance Fill"));
                });
                floorCollider.ProcessTilemapChanges(); composite.GenerateGeometry();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            }
            WireChapter(); AssetDatabase.SaveAssets();
        }
        static GameObject BuildPlayerPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath); if (existing != null) return existing;
            GameObject root = New("Runner Player");
            try
            {
                CharacterAnimations preview = sets.Single(s => s.characterId == "ninja-frog");
                var renderer = root.AddComponent<SpriteRenderer>(); renderer.sprite = preview.idle[0]; renderer.sharedMaterial = material; renderer.sortingOrder = 12;
                var body = root.AddComponent<Rigidbody2D>(); body.gravityScale = 2.2f; body.freezeRotation = true;
                body.interpolation = RigidbodyInterpolation2D.Interpolate; body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                var capsule = root.AddComponent<CapsuleCollider2D>(); capsule.size = new Vector2(.14f, .24f); capsule.offset = new Vector2(0, -.02f); capsule.sharedMaterial = PhysicsMaterial();
                var controller = root.AddComponent<PlayerController>(); controller.Configure(sets, -.8f);
                Set(controller, d => Ref(d, "movementSettings", AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>(
                    "Assets/_Project/Settings/Chapter2PlayerSettings.asset")));
                PlayerAnimationSetup.ConfigurePlayer(controller, preview);
                Set(controller, d => { d.FindProperty("autoRun").boolValue = true; d.FindProperty("moveSpeed").floatValue = 1.8f; d.FindProperty("allowWallJump").boolValue = false; d.FindProperty("allowDoubleJump").boolValue = false; });
                var slide = New("Slide Pose - editable animation", root.transform);
                slide.transform.localPosition = new Vector3(0, -.075f, 0); slide.transform.localScale = new Vector3(1.18f, .5f, 1);
                var slideRenderer = slide.AddComponent<SpriteRenderer>(); slideRenderer.sprite = preview.run[3]; slideRenderer.sharedMaterial = material; slideRenderer.sortingOrder = 12;
                var animator = slide.AddComponent<Animator>(); animator.runtimeAnimatorController = SlideController(preview); animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                slide.SetActive(false);
                var motor = root.AddComponent<RunnerMotor>();
                Set(motor, d =>
                {
                    Ref(d, "player", controller); Ref(d, "capsule", capsule); Ref(d, "standingVisual", renderer); Ref(d, "slideVisual", animator);
                    var entries = d.FindProperty("slidePoses"); entries.arraySize = sets.Length;
                    for (int i = 0; i < sets.Length; i++)
                    {
                        var e = entries.GetArrayElementAtIndex(i); e.FindPropertyRelative("characterId").stringValue = sets[i].characterId;
                        e.FindPropertyRelative("controller").objectReferenceValue = SlideController(sets[i]);
                    }
                });
                return PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
            }
            finally { Object.DestroyImmediate(root); }
        }
        static GameObject Beam(string name, Transform parent, Vector2 position, int width)
        {
            GameObject root = New(name, parent); root.transform.position = position;
            root.AddComponent<Grid>().cellSize = new Vector3(Cell, Cell, 0);
            Tilemap map = Map("Beam tiles - paint here", root.transform);
            for (int x = 0; x < width; x++) for (int y = 0; y < 2; y++)
                map.SetTile(new Vector3Int(x, y, 0), tiles[$"Orange Grass {(x == 0 ? 6 : x == width - 1 ? 8 : 7):00}-{(y == 1 ? 4 : 6):00}"]);
            var solid = root.AddComponent<BoxCollider2D>(); solid.size = new Vector2(width * Cell, 2 * Cell); solid.offset = solid.size * .5f;
            var hit = New("Danger - stand or jump hits beam", root.transform).AddComponent<BoxCollider2D>(); hit.size = solid.size + Vector2.one * .012f; hit.offset = solid.offset; hit.isTrigger = true;
            hit.gameObject.AddComponent<GameplayHazard>(); return root;
        }
        static void MovingTroll(GameObject root, Transform parent, Vector2 destination, float triggerX, float duration, bool returnHome, GameObject before, GameObject after, string text)
        {
            var body = root.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Transform end = New(root.name + " - Destination", parent).transform; end.position = destination;
            Transform trigger = New(root.name + " - Trigger line", parent).transform; trigger.position = new Vector2(triggerX, 0);
            var trap = root.AddComponent<RunnerTroll>();
            Set(trap, d =>
            {
                d.FindProperty("description").stringValue = text; Ref(d, "player", player); Ref(d, "movingBody", body); Ref(d, "destination", end); Ref(d, "triggerLine", trigger);
                d.FindProperty("moveDuration").floatValue = duration; d.FindProperty("returnToStart").boolValue = returnHome;
                Ref(d, "beforeReaction", before); Ref(d, "afterReaction", after);
            });
        }
        static void Fruit(Transform parent, Vector2 p, int index)
        {
            Sprite[] frames = Frames("Items/Fruits/" + (index % 3 == 2 ? "Bananas" : "Strawberry") + ".png");
            var renderer = Sprite("Fruit " + (index + 1).ToString("00"), parent, p, frames[0], 8);
            renderer.gameObject.AddComponent<SpriteAnimation>().Play(frames);
            var collider = renderer.gameObject.AddComponent<CircleCollider2D>(); collider.radius = .075f; collider.isTrigger = true;
            renderer.gameObject.AddComponent<FruitPickup>().Configure(Frames("Items/Fruits/Collected.png"));
        }
        static void WireChapter()
        {
            const string path = "Assets/_Project/Prefabs/UI/HomeMenu.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var controller = root.GetComponent<HomeMenuController>();
                var data = new SerializedObject(controller); var levels = data.FindProperty("chapters").GetArrayElementAtIndex(1).FindPropertyRelative("levelScenes");
                levels.arraySize = 6; levels.GetArrayElementAtIndex(0).stringValue = SceneName;
                if (File.Exists(WindScenePath)) levels.GetArrayElementAtIndex(1).stringValue = WindSceneName;
                if (File.Exists(JamScenePath)) levels.GetArrayElementAtIndex(2).stringValue = JamSceneName;
                if (File.Exists(DoubleScenePath)) levels.GetArrayElementAtIndex(3).stringValue = DoubleSceneName;
                if (File.Exists(TripleScenePath)) levels.GetArrayElementAtIndex(4).stringValue = TripleSceneName;
                if (File.Exists(FinaleScenePath)) levels.GetArrayElementAtIndex(5).stringValue = FinaleSceneName;
                data.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var scenes = EditorBuildSettings.scenes.ToList();
            foreach (string chapterPath in new[] { ScenePath, WindScenePath, JamScenePath, DoubleScenePath, TripleScenePath, FinaleScenePath })
                if (File.Exists(chapterPath) && !scenes.Any(s => s.path == chapterPath)) scenes.Add(new EditorBuildSettingsScene(chapterPath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
        static GameObject New(string name, Transform parent = null)
        { var go = new GameObject(name); if (parent != null) go.transform.SetParent(parent, false); return go; }
        static void Set(Object target, Action<SerializedObject> edit)
        { var d = new SerializedObject(target); edit(d); d.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(target); }
        static void Ref(SerializedObject d, string name, Object value) => d.FindProperty(name).objectReferenceValue = value;
        static Tilemap Map(string name, Transform parent)
        { var map = New(name, parent).AddComponent<Tilemap>(); map.gameObject.AddComponent<TilemapRenderer>().sharedMaterial = material; return map; }
        static PhysicsMaterial2D PhysicsMaterial() => AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/_Project/Settings/PlayerPhysics.physicsMaterial2D");
        static Sprite[] Frames(string relative) => AssetDatabase.LoadAllAssetsAtPath(Pack + relative).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
        static SpriteRenderer Sprite(string name, Transform parent, Vector2 p, Sprite sprite, int order)
        { var r = New(name, parent).AddComponent<SpriteRenderer>(); r.transform.position = p; r.sprite = sprite; r.sharedMaterial = material; r.sortingOrder = order; return r; }
        static void Quad(string name, Transform parent, Vector2 p, Vector2 size, Color color, int order)
        { var r = Sprite(name, parent, p, square, order); r.transform.localScale = new Vector3(size.x, size.y, 1); r.color = color; }
    }
}