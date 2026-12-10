using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PixelAdventure.Gameplay;
using PixelAdventure.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static partial class TrollLevelBuilder
    {
        public const string Levels = "Assets/_Project/Scenes/Levels/Chapter01/";
        public const string BlueScene = Levels + "Level 05 - Blue.unity";
        public const string PurpleScene = Levels + "Level 06 - Purple.unity";
        private const string Palette = "Assets/_Project/Art/Tilemaps/Pixel Adventure Maps/Terrain Tiles.asset";
        private const string Pack = "Assets/Pixel Adventure 1/Assets/";
        private const float Cell = 0.16f;
        private static Dictionary<string, Tile> tiles;
        private static Material spriteMaterial;
        private static CharacterAnimations[] characters;

        [MenuItem("Tools/Jumpberry/Build Chapter 1 Troll Levels")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Build outside Play Mode.");
            tiles = AssetDatabase.LoadAllAssetsAtPath(Palette).OfType<Tile>().ToDictionary(tile => tile.name);
            characters = AssetDatabase.FindAssets("t:CharacterAnimations", new[] { "Assets/_Project/Animation/Characters" })
                .Select(g => AssetDatabase.LoadAssetAtPath<CharacterAnimations>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            // World sprites use the same SRP-compatible material as the existing player.
            Scene original = SceneManager.GetActiveScene();
            EditScene(Levels + "Level 03 - Green.unity", AddGreenTraps);
            EditScene(Levels + "Level 04 - Pink.unity", AddPinkTraps);
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BlueScene) == null) CreateBlue();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PurpleScene) == null) CreatePurple();
            WireChapter();
            ReviewFairness();
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/TrollLevelBuild.result", "PASS: troll traps authored in levels 3/4; new levels 5/6 created and chapter/build settings connected. Existing authored levels are retained on rerun.\n");
        }

        private static void EditScene(string path, Action<Scene> edit)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool loaded = scene.IsValid() && scene.isLoaded;
            if (!loaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var player = Find<PlayerController>(scene).Single();
                spriteMaterial = player.GetComponent<SpriteRenderer>().sharedMaterial;
                edit(scene);
                Find<GameplayLevel>(scene).Single().Configure(player, Find<ChapterRun>(scene).Single(),
                    Find<FruitPickup>(scene).Count(fruit => fruit.isActiveAndEnabled));
                ProcessColliders(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally { if (!loaded) EditorSceneManager.CloseScene(scene, true); }
        }

        private static IEnumerable<T> Find<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
        private static GameObject Root(Scene scene, string name) => scene.GetRootGameObjects().FirstOrDefault(root => root.name == name);
        private static GameObject Child(string name, Transform parent, Vector3 local = default)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = local; return go;
        }
        private static T Set<T>(T target, Action<SerializedObject> set) where T : Object
        {
            var data = new SerializedObject(target); set(data); data.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(target); return target;
        }
        private static void Ref(SerializedObject data, string name, Object value) => data.FindProperty(name).objectReferenceValue = value;
        private static void Refs(SerializedObject data, string name, IEnumerable<Object> values)
        {
            var list = values.ToArray(); var prop = data.FindProperty(name); prop.arraySize = list.Length;
            for (int i = 0; i < list.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        }
        private static Tile T(string name) => tiles[name];
        private static Vector2 At(float x, float y) => new Vector2(x * Cell, y * Cell);

        private static Tilemap Map(string name, Transform parent, bool collision = true)
        {
            GameObject go = Child(name, parent);
            var map = go.AddComponent<Tilemap>(); var render = go.AddComponent<TilemapRenderer>();
            render.sharedMaterial = spriteMaterial;
            render.sortingOrder = 0;
            if (collision)
            {
                var collider = go.AddComponent<TilemapCollider2D>();
                collider.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/_Project/Settings/PlayerPhysics.physicsMaterial2D");
            }
            return map;
        }
        private static Tile GroundTile(string style, int x, int y, int width, int height)
        {
            int row = style == "Green" ? 0 : style == "Orange" ? 4 : 8;
            int column = x == 0 ? 6 : x == width - 1 ? 8 : 7;
            int dy = y == height - 1 ? 0 : y == 0 ? 2 : 1;
            return T($"{style} Grass {column:00}-{row + dy:00}");
        }
        private static void Ground(Tilemap map, string style, int x, int y, int width, int height)
        {
            for (int dx = 0; dx < width; dx++) for (int dy = 0; dy < height; dy++)
                map.SetTile(new Vector3Int(x + dx, y + dy, 0), GroundTile(style, dx, dy, width, height));
        }
        private static Sprite[] Frames(string relative) => AssetDatabase.LoadAllAssetsAtPath(Pack + relative).OfType<Sprite>().OrderBy(sprite => sprite.rect.x).ToArray();
        private static SpriteRenderer Sprite(string name, Transform parent, Vector2 position, string asset, int order = 5)
        {
            GameObject go = Child(name, parent); go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = Frames(asset).First(); renderer.sharedMaterial = spriteMaterial; renderer.sortingOrder = order;
            return renderer;
        }
        private static FruitPickup Fruit(Transform parent, string kind, Vector2 position, string name = null)
        {
            var sr = Sprite(name ?? kind, parent, position, "Items/Fruits/" + kind + ".png", 8);
            sr.gameObject.AddComponent<SpriteAnimation>().Play(Frames("Items/Fruits/" + kind + ".png"));
            var col = sr.gameObject.AddComponent<CircleCollider2D>(); col.radius = 0.065f; col.isTrigger = true;
            var pickup = sr.gameObject.AddComponent<FruitPickup>(); pickup.Configure(Frames("Items/Fruits/Collected.png"));
            return pickup;
        }
        private static GameObject Hazard(Transform parent, string name, Vector2 position, string asset, float radius = 0.12f)
        {
            var sr = Sprite(name, parent, position, asset, 6);
            var circle = sr.gameObject.AddComponent<CircleCollider2D>(); circle.isTrigger = true; circle.radius = radius;
            sr.gameObject.AddComponent<GameplayHazard>().Configure(0);
            return sr.gameObject;
        }
        private static GameObject Reaction(Transform parent, Vector2 position, Camera camera)
        {
            var go = new GameObject("?! Reaction - editable", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(parent, false); go.transform.position = position; go.transform.localScale = Vector3.one * 0.006f;
            var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = camera; canvas.overrideSorting = true; canvas.sortingOrder = 40;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(70, 50);
            var textGo = new GameObject("Reaction Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)); textGo.transform.SetParent(go.transform, false);
            var rect = textGo.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = textGo.GetComponent<Text>(); text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Resources/Fonts & Materials/BeVietnamPro-ExtraBold.ttf");
            text.text = "?!"; text.fontSize = 38; text.alignment = TextAnchor.MiddleCenter; text.color = new Color32(255, 244, 197, 255); text.raycastTarget = false;
            var outline = textGo.AddComponent<Outline>(); outline.effectColor = new Color32(71, 28, 50, 255); outline.effectDistance = new Vector2(2, -2);
            go.SetActive(false); return go;
        }
        private static TrollTrap ConfigureTrap(GameObject moving, Transform trapParent, Vector2 end, Rect triggerBounds,
            Camera camera, string description, bool disappear = false, bool grounded = false, bool descend = false,
            bool returnHome = false, Vector2 impulse = default)
        {
            Rigidbody2D body = moving.GetComponent<Rigidbody2D>();
            if (body == null) body = moving.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic; body.interpolation = RigidbodyInterpolation2D.Interpolate; body.freezeRotation = true;
            Transform target = Child(moving.name + " - Destination", trapParent).transform; target.position = end;
            var trap = moving.AddComponent<TrollTrap>();
            Collider2D[] surfaces = moving.GetComponentsInChildren<Collider2D>().Where(c => !c.isTrigger).ToArray();
            Renderer[] images = moving.GetComponentsInChildren<Renderer>();
            var reaction = Reaction(trapParent, triggerBounds.center + Vector2.up * 0.25f, camera);
            Set(trap, data =>
            {
                data.FindProperty("description").stringValue = description;
                data.FindProperty("action").enumValueIndex = disappear ? 1 : 0;
                Ref(data, "movingBody", body); Ref(data, "destination", target); Refs(data, "solidSurfaces", surfaces); Refs(data, "artwork", images);
                data.FindProperty("delay").floatValue = disappear ? 0.25f : impulse == Vector2.zero ? 0.2f : 0.35f;
                data.FindProperty("moveDuration").floatValue = impulse == Vector2.zero ? 0.1f : 0.14f;
                data.FindProperty("holdDuration").floatValue = 0.65f;
                data.FindProperty("returnDuration").floatValue = 0.35f;
                data.FindProperty("returnToStart").boolValue = returnHome;
                data.FindProperty("launchVelocity").vector2Value = impulse;
                Ref(data, "reaction", reaction);
            });
            var zone = Child(moving.name + " - Trigger", trapParent); zone.transform.position = triggerBounds.center;
            var col = zone.AddComponent<BoxCollider2D>(); col.size = triggerBounds.size; col.isTrigger = true;
            var trigger = zone.AddComponent<TrollTrigger>();
            Set(trigger, data => { Ref(data, "trap", trap); data.FindProperty("requireGrounded").boolValue = grounded; data.FindProperty("descendingOnly").boolValue = descend;
                if (grounded && impulse.y > 0) Ref(data, "landingSurface", surfaces.FirstOrDefault()); });
            return trap;
        }
        private static GameObject Chunk(string name, Transform parent, Vector2 position, string style, int width, int height)
        {
            var root = Child(name, parent); root.transform.position = position;
            var grid = root.AddComponent<Grid>(); grid.cellSize = new Vector3(Cell, Cell, 0);
            var map = Map("Moving tiles - paint here", root.transform); Ground(map, style, 0, 0, width, height);
            return root;
        }
        private static void ProcessColliders(Scene scene)
        {
            foreach (TilemapCollider2D collider in Find<TilemapCollider2D>(scene)) collider.ProcessTilemapChanges();
            Physics2D.SyncTransforms();
        }
    }
}
