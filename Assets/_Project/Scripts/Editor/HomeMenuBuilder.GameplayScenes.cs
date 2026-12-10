using System;
using System.Linq;
using PixelAdventure.Gameplay;
using PixelAdventure.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static partial class HomeMenuBuilder
    {
        private const string CharacterAnimationPath = ProjectPath + "/Animation/Characters/";

        private static Sprite[] GameplayFrames(string path)
        {
            Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(sprite => sprite.rect.x).ToArray();
            Require(frames.Length > 0, "Missing animation: " + path);
            return frames;
        }

        private static CharacterAnimations[] BuildCharacterAnimations()
        {
            string[] names = { "Mask Dude", "Ninja Frog", "Pink Man", "Virtual Guy" };
            string[] ids = { "mask-dude", "ninja-frog", "pink-man", "virtual-guy" };
            var sets = new CharacterAnimations[names.Length];
            Sprite[] appearing = GameplayFrames(CharacterPath + "Appearing (96x96).png");
            Sprite[] disappearing = GameplayFrames(CharacterPath + "Desappearing (96x96).png");
            for (int index = 0; index < names.Length; index++)
            {
                string path = CharacterAnimationPath + names[index] + ".asset";
                CharacterAnimations set = AssetDatabase.LoadAssetAtPath<CharacterAnimations>(path);
                if (set == null)
                {
                    set = ScriptableObject.CreateInstance<CharacterAnimations>();
                    AssetDatabase.CreateAsset(set, path);
                }
                string character = CharacterPath + names[index] + "/";
                set.characterId = ids[index];
                set.idle = GameplayFrames(character + "Idle (32x32).png");
                set.run = GameplayFrames(character + "Run (32x32).png");
                set.jump = GameplayFrames(character + "Jump (32x32).png");
                set.fall = GameplayFrames(character + "Fall (32x32).png");
                set.doubleJump = GameplayFrames(character + "Double Jump (32x32).png");
                set.wallJump = GameplayFrames(character + "Wall Jump (32x32).png");
                set.hit = GameplayFrames(character + "Hit (32x32).png");
                set.appearing = appearing;
                set.disappearing = disappearing;
                PlayerAnimationSetup.EnsureCharacterAssets(set);
                EditorUtility.SetDirty(set);
                sets[index] = set;
            }
            return sets;
        }

        private static T Component<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        private static void ConfigureGameplayScene(Scene scene, CharacterAnimations[] sets, ChapterRun run)
        {
            SceneManager.SetActiveScene(scene);
            GameObject[] roots = scene.GetRootGameObjects();
            SpriteRenderer[] renderers = roots.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true)).ToArray();
            Transform character = roots.Single(root => root.name == "Character").transform;
            SpriteRenderer actor = character.GetComponentInChildren<SpriteRenderer>();
            Rigidbody2D body = Component<Rigidbody2D>(actor.gameObject);
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 2.2f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            CapsuleCollider2D capsule = Component<CapsuleCollider2D>(actor.gameObject);
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = new Vector2(0.14f, 0.24f);
            capsule.offset = new Vector2(0, -0.02f);
            PhysicsMaterial2D material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(ProjectPath + "/Settings/PlayerPhysics.physicsMaterial2D");
            if (material == null)
            {
                material = new PhysicsMaterial2D("Player Physics") { friction = 0, bounciness = 0 };
                AssetDatabase.CreateAsset(material, ProjectPath + "/Settings/PlayerPhysics.physicsMaterial2D");
            }
            capsule.sharedMaterial = material;
            capsule.enabled = false;
            Physics2D.SyncTransforms();
            Vector2 start = (Vector2)actor.transform.position + Vector2.up * 0.2f;
            RaycastHit2D[] below = Physics2D.RaycastAll(start, Vector2.down, 5);
            RaycastHit2D floor = below.FirstOrDefault(hit => hit.collider != null && !hit.collider.isTrigger
                && hit.distance > 0.01f && hit.normal.y > 0.65f && hit.collider.attachedRigidbody != body);
            if (floor.collider != null)
                actor.transform.position = new Vector3(start.x, floor.point.y + 0.15f, actor.transform.position.z);
            capsule.enabled = true;
            PlayerController player = Component<PlayerController>(actor.gameObject);
            PlayerAnimationSetup.ConfigurePlayer(player, sets[0]);
            Camera camera = roots.SelectMany(root => root.GetComponentsInChildren<Camera>()).First();
            player.Configure(sets, camera.transform.position.y - camera.orthographicSize - 0.7f);
            actor.sortingOrder = 12;
            actor.sprite = sets[0].idle[0];

            Transform fruitRoot = roots.Single(root => root.name == "Fruit").transform;
            SpriteRenderer[] fruits = fruitRoot.GetComponentsInChildren<SpriteRenderer>();
            Sprite[] collected = GameplayFrames("Assets/Pixel Adventure 1/Assets/Items/Fruits/Collected.png");
            foreach (SpriteRenderer fruit in fruits)
            {
                string path = AssetDatabase.GetAssetPath(fruit.sprite);
                Component<SpriteAnimation>(fruit.gameObject).Play(GameplayFrames(path));
                CircleCollider2D trigger = Component<CircleCollider2D>(fruit.gameObject);
                trigger.isTrigger = true;
                trigger.radius = 0.075f;
                Component<FruitPickup>(fruit.gameObject).Configure(collected);
            }
            foreach (SpriteRenderer renderer in renderers)
            {
                if (renderer.name == "Saw" || renderer.name == "Spiked Ball" || renderer.name == "Rock Head")
                {
                    if (renderer.name == "Rock Head")
                    {
                        BoxCollider2D collider = Component<BoxCollider2D>(renderer.gameObject);
                        collider.size = new Vector2(0.32f, 0.32f);
                        collider.isTrigger = true;
                    }
                    else
                    {
                        CircleCollider2D collider = Component<CircleCollider2D>(renderer.gameObject);
                        collider.radius = renderer.name == "Saw" ? 0.16f : 0.12f;
                        collider.isTrigger = true;
                    }
                    Component<GameplayHazard>(renderer.gameObject).Configure(renderer.name == "Saw" ? -150 : 0);
                }
                if (renderer.name == "Falling Platform")
                {
                    Rigidbody2D platformBody = Component<Rigidbody2D>(renderer.gameObject);
                    platformBody.bodyType = RigidbodyType2D.Kinematic;
                    platformBody.freezeRotation = true;
                    BoxCollider2D collider = Component<BoxCollider2D>(renderer.gameObject);
                    collider.size = new Vector2(0.32f, 0.06f);
                    collider.usedByEffector = true;
                    Component<PlatformEffector2D>(renderer.gameObject).useOneWay = true;
                    Component<SpriteAnimation>(renderer.gameObject).Play(
                        GameplayFrames("Assets/Pixel Adventure 1/Assets/Traps/Falling Platforms/On (32x10).png"));
                    Component<FallingPlatform>(renderer.gameObject).Configure(GameplayFrames(
                        "Assets/Pixel Adventure 1/Assets/Traps/Falling Platforms/Off.png")[0]);
                }
            }
            GameObject dust = roots.FirstOrDefault(root => root.name == "Dust");
            if (dust != null)
                dust.SetActive(false);
            GameplayLevel level = roots.Select(root => root.GetComponent<GameplayLevel>()).FirstOrDefault(item => item != null);
            if (level == null)
                level = new GameObject("Gameplay Level").AddComponent<GameplayLevel>();
            ChapterRun sceneUi = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ChapterRun>(true)).FirstOrDefault();
            if (sceneUi == null)
                sceneUi = ((GameObject)PrefabUtility.InstantiatePrefab(run.gameObject, scene)).GetComponent<ChapterRun>();
            level.Configure(player, sceneUi, fruits.Length);
        }
    }
}
