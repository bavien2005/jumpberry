using System;
using System.Linq;
using PixelAdventure.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace PixelAdventure.Editor
{
    public static partial class TrollLevelBuilder
    {
        [MenuItem("Tools/Jumpberry/Add Level 6 Jump Pillar Trap")]
        public static void AddPurpleJumpPillar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Author the pillar outside Play Mode.");
            Scene original = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(PurpleScene);
            bool loaded = scene.IsValid() && scene.isLoaded;
            if (!loaded) scene = EditorSceneManager.OpenScene(PurpleScene, OpenSceneMode.Additive);
            try
            {
                RisingPillarTrap existing = Find<RisingPillarTrap>(scene).SingleOrDefault();
                if (existing != null)
                {
                    UpgradePillarStrips(existing);
                    EditorSceneManager.SaveScene(scene);
                    return; // Preserve Inspector tuning on reruns.
                }
                Tilemap terrain = Find<Tilemap>(scene).Single(m => m.name == "Terrain - paint here");
                var source = new TileBase[2, 4];
                for (int x = 0; x < 2; x++) for (int y = 0; y < 4; y++)
                {
                    source[x, y] = terrain.GetTile(new Vector3Int(6 + x, 1 + y, 0));
                    if (source[x, y] == null) throw new InvalidOperationException("The second pillar must occupy columns 6-7, rows 1-4.");
                }
                var player = Find<PlayerController>(scene).Single();
                Transform parent = Root(scene, "Troll Traps").transform;
                GameObject root = Child("03 - Tru qua thu 2 - Jump Pillar", parent);
                Undo.RegisterCreatedObjectUndo(root, "Add jump pillar trap");
                root.transform.position = terrain.CellToWorld(new Vector3Int(6, 1, 0));
                root.AddComponent<Grid>().cellSize = new Vector3(Cell, Cell, 0);
                Rigidbody2D body = root.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic;
                body.useFullKinematicContacts = true;
                BoxCollider2D solid = root.AddComponent<BoxCollider2D>();
                solid.size = new Vector2(2 * Cell, 4 * Cell); solid.offset = solid.size * 0.5f;
                solid.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/_Project/Settings/PlayerPhysics.physicsMaterial2D");
                Material material = terrain.GetComponent<TilemapRenderer>().sharedMaterial;
                Tilemap baseMap = PillarMap("Fixed Base - paint here", root.transform, material);
                Tilemap capMap = PillarMap("Moving Grass Cap - paint here", root.transform, material);
                capMap.transform.localPosition = Vector3.up * (3 * Cell);
                for (int x = 0; x < 2; x++)
                {
                    for (int y = 0; y < 3; y++) baseMap.SetTile(new Vector3Int(x, y, 0), source[x, y]);
                    capMap.SetTile(new Vector3Int(x, 0, 0), source[x, 3]);
                }
                var strips = new SpriteRenderer[2];
                for (int x = 0; x < 2; x++)
                {
                    var strip = Child(x == 0 ? "Growing Shaft - Left" : "Growing Shaft - Right", root.transform).AddComponent<SpriteRenderer>();
                    strip.sprite = FullRectPillarSprite(((Tile)source[x, 1]).sprite, x);
                    strip.sharedMaterial = material; strip.drawMode = SpriteDrawMode.Tiled;
                    strip.tileMode = SpriteTileMode.Continuous;
                    strip.size = new Vector2(Cell, 0.001f); strip.enabled = false;
                    strip.transform.localPosition = new Vector3((x + 0.5f) * Cell, 3 * Cell, 0);
                    strips[x] = strip;
                }
                Transform ceiling = Child("Ceiling Target - top stops here", root.transform).transform;
                ceiling.position = new Vector3(root.transform.position.x + Cell, terrain.CellToWorld(new Vector3Int(7, 17, 0)).y, 0);
                var zone = Child("Takeoff Zone - first platform", root.transform).AddComponent<BoxCollider2D>();
                zone.transform.position = new Vector3(0.48f, 0.94f, 0); zone.size = new Vector2(0.70f, 0.46f); zone.isTrigger = true;
                var trap = root.AddComponent<RisingPillarTrap>();
                Set(trap, data =>
                {
                    data.FindProperty("description").stringValue = "Ground jump on the first platform makes the second-fruit pillar shoot to the ceiling, hold, and retract once per attempt. Feint vertically on the safe first platform, wait for retraction, then cross. The fruit stays at its original reachable height.";
                    Ref(data, "player", player); Ref(data, "takeoffZone", zone); Ref(data, "pillarCollider", solid);
                    Ref(data, "grassCap", capMap.transform); Ref(data, "ceilingTarget", ceiling);
                    Refs(data, "shaftStrips", strips);
                });
                Undo.RecordObject(terrain, "Extract second pillar into editable trap");
                for (int x = 0; x < 2; x++) for (int y = 0; y < 4; y++) terrain.SetTile(new Vector3Int(6 + x, 1 + y, 0), null);
                terrain.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
                var composite = terrain.GetComponent<CompositeCollider2D>(); if (composite != null) composite.GenerateGeometry();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                if (loaded) Selection.activeGameObject = root;
            }
            finally
            {
                if (!loaded) EditorSceneManager.CloseScene(scene, true);
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            }
        }
        private static Sprite FullRectPillarSprite(Sprite source, int side)
        {
            string path = "Assets/_Project/Art/Tilemaps/Pixel Adventure Maps/Pillar Shaft " + (side == 0 ? "Left" : "Right") + ".asset";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            sprite = UnityEngine.Sprite.Create(source.texture, source.rect, Vector2.one * 0.5f, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = "Pillar Shaft " + (side == 0 ? "Left" : "Right");
            AssetDatabase.CreateAsset(sprite, path);
            return sprite;
        }
        private static void UpgradePillarStrips(RisingPillarTrap trap)
        {
            var references = new SerializedObject(trap).FindProperty("shaftStrips");
            for (int i = 0; i < references.arraySize; i++)
            {
                var strip = (SpriteRenderer)references.GetArrayElementAtIndex(i).objectReferenceValue;
                Sprite replacement = FullRectPillarSprite(strip.sprite, i);
                if (strip.sprite == replacement) continue;
                strip.sprite = replacement; EditorUtility.SetDirty(strip);
            }
        }
        private static Tilemap PillarMap(string name, Transform parent, Material material)
        {
            var map = Child(name, parent).AddComponent<Tilemap>();
            map.gameObject.AddComponent<TilemapRenderer>().sharedMaterial = material;
            return map;
        }
    }
}