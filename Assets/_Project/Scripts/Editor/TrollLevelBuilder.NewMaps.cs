using System;
using System.Linq;
using PixelAdventure.Gameplay;
using PixelAdventure.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static partial class TrollLevelBuilder
    {
        private sealed class Room
        {
            public Scene scene;
            public Camera camera;
            public Transform grid, traps, fruit;
            public Tilemap terrain;
            public PlayerController player;
            public ChapterRun run;
        }
        private static Room NewRoom(string background, Vector2 spawn)
        {
            var room = new Room();
            room.scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(room.scene);
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); camGo.tag = "MainCamera";
            room.camera = camGo.GetComponent<Camera>(); room.camera.orthographic = true; room.camera.orthographicSize = 1.44f;
            room.camera.transform.position = new Vector3(2.56f, 1.44f, -10); room.camera.backgroundColor = new Color32(34, 29, 49, 255);
            room.camera.clearFlags = CameraClearFlags.SolidColor; room.camera.allowHDR = false; room.camera.allowMSAA = false;
            var bg = new GameObject("Background"); bg.AddComponent<Grid>().cellSize = new Vector3(0.64f, 0.64f, 0);
            Tilemap backdrop = Map(background + " Pattern", bg.transform, false); backdrop.GetComponent<TilemapRenderer>().sortingOrder = -20;
            string tilePath = "Assets/_Project/Art/Tilemaps/Pixel Adventure Maps/" + background + " Background.asset";
            Tile bgTile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (bgTile == null)
            {
                bgTile = ScriptableObject.CreateInstance<Tile>(); bgTile.name = background + " Background";
                bgTile.sprite = Frames("Background/" + background + ".png").Single(); bgTile.colliderType = Tile.ColliderType.None;
                AssetDatabase.CreateAsset(bgTile, tilePath);
            }
            for (int x = 0; x < 8; x++) for (int y = 0; y < 5; y++) backdrop.SetTile(new Vector3Int(x, y, 0), bgTile);
            room.grid = new GameObject("Grid").transform; room.grid.gameObject.AddComponent<Grid>().cellSize = new Vector3(Cell, Cell, 0);
            room.terrain = Map("Terrain - paint here", room.grid);
            Tilemap border = Map("Room Frame", room.grid);
            for (int x = 0; x < 32; x++)
            {
                border.SetTile(new Vector3Int(x, 0, 0), T("Steel Frame " + (x == 0 ? "00" : x == 31 ? "02" : "01") + "-02"));
                border.SetTile(new Vector3Int(x, 17, 0), x == 0 ? T("Terrain Tiles") : T("Steel Frame " + (x == 31 ? "02" : "01") + "-00"));
            }
            for (int y = 1; y < 17; y++)
            {
                border.SetTile(new Vector3Int(0, y, 0), T("Steel Frame 00-01"));
                border.SetTile(new Vector3Int(31, y, 0), T("Steel Frame 02-01"));
            }
            Composite(room.terrain); Composite(border);
            room.traps = new GameObject("Troll Traps").transform;
            room.fruit = new GameObject("Fruit").transform;
            Transform character = new GameObject("Character").transform;
            GameObject actor = Child("Mask Dude", character); actor.transform.position = spawn;
            var sprite = actor.AddComponent<SpriteRenderer>(); sprite.sharedMaterial = spriteMaterial; sprite.sortingOrder = 12;
            CharacterAnimations set = characters.Single(c => c.characterId == "mask-dude"); sprite.sprite = set.idle[0];
            var body = actor.AddComponent<Rigidbody2D>(); body.gravityScale = 2.2f; body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate; body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var capsule = actor.AddComponent<CapsuleCollider2D>(); capsule.size = new Vector2(0.14f, 0.24f); capsule.offset = new Vector2(0, -0.02f);
            capsule.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/_Project/Settings/PlayerPhysics.physicsMaterial2D");
            room.player = actor.AddComponent<PlayerController>(); room.player.Configure(characters, -0.6f);
            PlayerAnimationSetup.ConfigurePlayer(room.player, set);
            var ui = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/GameplayUI.prefab"), room.scene);
            room.run = ui.GetComponent<ChapterRun>();
            return room;
        }
        private static void Composite(Tilemap map)
        {
            var body = map.gameObject.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Static;
            var shape = map.gameObject.AddComponent<CompositeCollider2D>(); shape.geometryType = CompositeCollider2D.GeometryType.Polygons; shape.vertexDistance = 0.001f;
            var source = map.GetComponent<TilemapCollider2D>(); source.compositeOperation = Collider2D.CompositeOperation.Merge; source.extrusionFactor = 0.0005f;
        }
        private static void SaveRoom(Room room, string path)
        {
            var level = new GameObject("Gameplay Level").AddComponent<GameplayLevel>();
            level.Configure(room.player, room.run, room.fruit.GetComponentsInChildren<FruitPickup>().Length);
            SmoothTerrainEdges(room.terrain, path == BlueScene ? "Green" : "Orange");
            ProcessColliders(room.scene);
            EditorSceneManager.SaveScene(room.scene, path);
            EditorSceneManager.CloseScene(room.scene, true);
        }
        private static void SmoothTerrainEdges(Tilemap map, string style)
        {
            foreach (Vector3Int p in map.cellBounds.allPositionsWithin)
            {
                if (!map.HasTile(p)) continue;
                int column = !map.HasTile(p + Vector3Int.left) ? 6 : !map.HasTile(p + Vector3Int.right) ? 8 : 7;
                int row = style == "Green" ? 0 : 4;
                row += !map.HasTile(p + Vector3Int.up) ? 0 : !map.HasTile(p + Vector3Int.down) ? 2 : 1;
                map.SetTile(p, T($"{style} Grass {column:00}-{row:00}"));
            }
        }
        private static void Spikes(Transform parent, int first, int last)
        {
            Transform group = Child("Spike pit", parent).transform;
            for (int x = first; x <= last; x++)
            {
                var sr = Sprite("Spikes " + x, group, At(x + 0.5f, 1.5f), "Traps/Spikes/Idle.png");
                var col = sr.gameObject.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = new Vector2(0.14f, 0.09f); col.offset = new Vector2(0, -0.015f);
                sr.gameObject.AddComponent<GameplayHazard>().Configure(0);
            }
        }
        private static void CreateBlue()
        {
            Room r = NewRoom("Blue", At(2.5f, 5) + Vector2.up * 0.14f);
            Ground(r.terrain, "Green", 1, 1, 4, 4);
            Ground(r.terrain, "Green", 5, 1, 2, 5);
            Ground(r.terrain, "Green", 7, 1, 3, 6);
            Ground(r.terrain, "Green", 11, 6, 2, 1);
            Ground(r.terrain, "Green", 19, 6, 2, 2);
            Ground(r.terrain, "Green", 26, 1, 1, 3);
            Ground(r.terrain, "Green", 27, 1, 1, 5);
            Ground(r.terrain, "Green", 28, 1, 1, 8);
            Ground(r.terrain, "Green", 29, 1, 2, 10);
            Tilemap recovery = Map("Lower recovery stones", r.grid, false);
            string recoveryPath = "Assets/_Project/Art/Tilemaps/Pixel Adventure Maps/Recovery Platform.asset";
            Tile recoveryTile = AssetDatabase.LoadAssetAtPath<Tile>(recoveryPath);
            if (recoveryTile == null)
            {
                recoveryTile = ScriptableObject.CreateInstance<Tile>(); recoveryTile.name = "Recovery Platform";
                recoveryTile.sprite = Frames("Traps/Platforms/Grey Off.png").Single();
                recoveryTile.colliderType = Tile.ColliderType.None;
                recoveryTile.transform = Matrix4x4.Translate(Vector3.up * 0.04f);
                AssetDatabase.CreateAsset(recoveryTile, recoveryPath);
            }
            foreach (var stone in new[] { new Vector2Int(10, 3), new Vector2Int(13, 2), new Vector2Int(16, 3), new Vector2Int(19, 2), new Vector2Int(23, 3), new Vector2Int(21, 4) })
                recovery.SetTile(new Vector3Int(stone.x, stone.y, 0), recoveryTile);
            RecoveryColliders(recovery);
            var retreat = Chunk("01 - San ne chan", r.traps, At(14, 6), "Green", 3, 2);
            ConfigureTrap(retreat, r.traps, At(16, 6), new Rect(At(14, 8).x, At(14, 8).y + 0.01f, Cell * 3, 0.3f), r.camera,
                "The landing warns, moves two tiles right, then returns. Feint from the fixed approach island, retreat, and cross after it settles.", descend: true);
            Tilemap ends = Map("False bridge - fixed ends", r.grid);
            ends.SetTile(new Vector3Int(23, 7, 0), T("Red Brick 17-04")); ends.SetTile(new Vector3Int(25, 7, 0), T("Red Brick 19-04"));
            GameObject middle = Child("02 - Cau gach gia", r.traps); middle.transform.position = At(24, 7);
            middle.AddComponent<Grid>().cellSize = new Vector3(Cell, Cell, 0);
            Map("Vanishing middle brick - paint here", middle.transform).SetTile(Vector3Int.zero, T("Red Brick 18-04"));
            ConfigureTrap(middle, r.traps, At(24, 7), new Rect(At(24, 8).x - 0.025f, At(24, 8).y, Cell + 0.05f, 0.25f), r.camera,
                "Only the center brick disappears. The fixed end tiles remain available for a deliberate single jump.", disappear: true, grounded: true);
            Spikes(r.traps, 10, 25);
            var saw = Hazard(r.traps, "Patrolling Saw", At(17, 5), "Traps/Saw/On (38x38).png", 0.145f);
            saw.GetComponent<GameplayHazard>().Configure(-150);
            var sawBody = saw.AddComponent<Rigidbody2D>(); sawBody.bodyType = RigidbodyType2D.Kinematic; sawBody.interpolation = RigidbodyInterpolation2D.Interpolate;
            Transform a = Child("Saw - Left waypoint", r.traps).transform; a.position = At(15, 5);
            Transform b = Child("Saw - Right waypoint", r.traps).transform; b.position = At(18.4f, 5);
            var motion = saw.AddComponent<TrollHazardMotion>(); Set(motion, data => { Ref(data, "body", sawBody); Ref(data, "pointA", a); Ref(data, "pointB", b); data.FindProperty("period").floatValue = 2.4f; });
            Fruit(r.fruit, "Strawberry", At(3.5f, 6.3f));
            Fruit(r.fruit, "Strawberry", At(6, 7.3f));
            Fruit(r.fruit, "Orange", At(8.5f, 8.3f));
            Fruit(r.fruit, "Strawberry", At(12, 8.3f));
            Fruit(r.fruit, "Orange", At(15.5f, 9.3f), "Bait - retreating platform");
            Fruit(r.fruit, "Strawberry", At(20, 9.3f));
            Fruit(r.fruit, "Orange", At(24.5f, 9.3f), "Bait - disappearing bridge");
            Fruit(r.fruit, "Strawberry", At(10.5f, 5.3f));
            Fruit(r.fruit, "Strawberry", At(19.5f, 4.3f));
            Fruit(r.fruit, "Strawberry", At(27.5f, 7.3f));
            Fruit(r.fruit, "Strawberry", At(29.0f, 12.3f));
            Fruit(r.fruit, "Pineapple", At(30.1f, 12.3f), "Final fruit");
            SaveRoom(r, BlueScene);
        }
        private static void RecoveryColliders(Tilemap map)
        {
            TilemapCollider2D oldTileCollider=map.GetComponent<TilemapCollider2D>();
            if(oldTileCollider!=null)Object.DestroyImmediate(oldTileCollider);
            CompositeCollider2D oldComposite=map.GetComponent<CompositeCollider2D>();
            if(oldComposite!=null)Object.DestroyImmediate(oldComposite);
            Rigidbody2D body=map.GetComponent<Rigidbody2D>();
            if(body==null)body=map.gameObject.AddComponent<Rigidbody2D>();
            body.bodyType=RigidbodyType2D.Static;
            foreach(Vector3Int cell in map.cellBounds.allPositionsWithin)
            {
                if(!map.HasTile(cell))continue;
                string name=$"Recovery surface ({cell.x}, {cell.y})";
                Transform existing=map.transform.Find(name);
                GameObject surface=existing!=null?existing.gameObject:Child(name,map.transform);
                surface.transform.localPosition=map.GetCellCenterLocal(cell)+Vector3.up*0.04f;
                BoxCollider2D box=surface.GetComponent<BoxCollider2D>();
                if(box==null)box=surface.AddComponent<BoxCollider2D>();
                box.size=new Vector2(0.32f,0.04f);
                box.sharedMaterial=AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/_Project/Settings/PlayerPhysics.physicsMaterial2D");
            }
        }
        private static void CreatePurple()
        {
            Room r = NewRoom("Purple", At(2.5f, 5) + Vector2.up * 0.14f);
            Ground(r.terrain, "Orange", 1, 1, 4, 4);
            Ground(r.terrain, "Orange", 6, 1, 2, 4);
            Ground(r.terrain, "Orange", 10, 1, 2, 4);
            Ground(r.terrain, "Orange", 14, 1, 2, 4);
            Ground(r.terrain, "Orange", 16, 1, 2, 5);
            Ground(r.terrain, "Orange", 18, 1, 2, 7);
            Ground(r.terrain, "Orange", 20, 1, 2, 9);
            Ground(r.terrain, "Orange", 22, 1, 2, 10);
            Ground(r.terrain, "Orange", 24, 1, 2, 11);
            Ground(r.terrain, "Orange", 29, 1, 2, 12);
            // The low overhang makes the last landing readable and prevents a full-height skip of the rising floor.
            Ground(r.terrain, "Orange", 26, 16, 5, 1);
            Ground(r.terrain, "Orange", 16, 10, 2, 1);
            Ground(r.terrain, "Orange", 13, 13, 4, 1);
            Spikes(r.traps, 5, 13);
            Pendulum(r.traps, "First pendulum", At(9, 10), Cell * 4, 32, 2.5f);
            Pendulum(r.traps, "Pusher pendulum", At(19.5f, 15.2f), 0.53f, 27, 2.2f);
            var pusher = Chunk("01 - Tuong thich choi xau", r.traps, At(24, 10), "Orange", 3, 2);
            ConfigureTrap(pusher, r.traps, At(21, 10), new Rect(At(22.5f, 11).x, At(22.5f, 11).y + 0.01f, Cell * 2, 0.38f), r.camera,
                "A wall slab pushes the approaching player left toward the pendulum. Wait on the lower step, bait it, and climb after it retracts.",
                returnHome: true, impulse: new Vector2(-2.6f, 0.4f));
            var lift = Chunk("02 - Qua cuoi cung - rising floor", r.traps, At(27, 10), "Orange", 2, 2);
            ConfigureTrap(lift, r.traps, At(27, 11), new Rect(At(27, 12).x, At(27, 12).y, Cell * 2, 0.28f), r.camera,
                "The final landing rises and launches into the overhead ball. The pineapple is on the separate fixed finishing shelf, beyond this trigger.",
                grounded: true, returnHome: true, impulse: new Vector2(1.0f, 4.2f));
            Pendulum(r.traps, "Final fruit pendulum", At(28.8f, 16.5f), 0.30f, 16, 2.4f);
            var rock = Hazard(r.traps, "Rock Head guarding upper branch", At(14.1f, 15), "Traps/Rock Head/Idle.png", 0.145f);
            rock.transform.localScale = Vector3.one * 0.8f;
            Fruit(r.fruit, "Kiwi", At(3.5f, 6.3f));
            Fruit(r.fruit, "Kiwi", At(7, 6.3f));
            Fruit(r.fruit, "Kiwi", At(11, 6.3f));
            Fruit(r.fruit, "Pineapple", At(15, 6.3f));
            Fruit(r.fruit, "Kiwi", At(17, 7.3f));
            Fruit(r.fruit, "Kiwi", At(19, 9.3f));
            Fruit(r.fruit, "Kiwi", At(21, 11.3f));
            Fruit(r.fruit, "Pineapple", At(23, 12.3f), "Bait - wall pusher");
            Fruit(r.fruit, "Kiwi", At(25, 13.3f));
            Fruit(r.fruit, "Kiwi", At(16.3f, 15.3f), "Upper branch fruit");
            Fruit(r.fruit, "Pineapple", At(30.2f, 14.3f), "Final pineapple - beyond rising-floor trap");
            SaveRoom(r, PurpleScene);
        }
        private static void WireChapter()
        {
            const string prefabPath = "Assets/_Project/Prefabs/UI/HomeMenu.prefab";
            GameObject prefab = PrefabUtility.LoadPrefabContents(prefabPath);
            try { SetChapterNames(prefab.GetComponent<HomeMenuController>()); PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath); }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            string home = "Assets/_Project/Scenes/Home.unity";
            Scene scene = SceneManager.GetSceneByPath(home); bool loaded = scene.IsValid() && scene.isLoaded;
            if (!loaded) scene = EditorSceneManager.OpenScene(home, OpenSceneMode.Additive);
            try
            {
                var controller = Find<HomeMenuController>(scene).Single();
                if (SetChapterNames(controller)) { PrefabUtility.RecordPrefabInstancePropertyModifications(controller); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
            }
            finally { if (!loaded) EditorSceneManager.CloseScene(scene, true); }
            var buildScenes = EditorBuildSettings.scenes.ToList();
            foreach (string path in new[] { BlueScene, PurpleScene })
                if (!buildScenes.Any(s => s.path == path)) buildScenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();
        }
        private static bool SetChapterNames(HomeMenuController controller)
        {
            var data = new SerializedObject(controller);
            SerializedProperty levels = data.FindProperty("chapters").GetArrayElementAtIndex(0).FindPropertyRelative("levelScenes");
            bool changed = levels.arraySize != 6;
            if (levels.arraySize < 6) levels.arraySize = 6;
            string[] names = { "Level 05 - Blue", "Level 06 - Purple" };
            for (int i = 0; i < 2; i++)
            {
                var element = levels.GetArrayElementAtIndex(i + 4);
                if (element.stringValue != names[i]) { element.stringValue = names[i]; changed = true; }
            }
            if (changed) data.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }
    }
}
