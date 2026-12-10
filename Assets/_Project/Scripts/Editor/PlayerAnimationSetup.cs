using System;
using System.IO;
using System.Linq;
using PixelAdventure.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static class PlayerAnimationSetup
    {
        private const string Root = "Assets/_Project/Animation/Characters";
        private const string CharacterSprites = "Assets/Pixel Adventure 1/Assets/Main Characters/";
        private const string Result = "Logs/PlayerAnimationSetup.result";
        private const float FrameRate = 15;

        [MenuItem("Tools/Jumpberry/Set Up Editable Player Animations")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Set up player animations outside Play Mode.");
            Directory.CreateDirectory("Logs");
            CharacterAnimations[] sets = AssetDatabase.FindAssets("t:CharacterAnimations", new[] { Root })
                .Select(guid => AssetDatabase.LoadAssetAtPath<CharacterAnimations>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(set => set.name).ToArray();
            if (sets.Length != 4) throw new InvalidOperationException("Expected the four existing character animation sets.");
            foreach (CharacterAnimations set in sets) EnsureCharacterAssets(set);
            Scene original = SceneManager.GetActiveScene();
            int players = 0;
            try
            {
                foreach (string path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Project/Scenes/Levels" })
                    .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path))
                {
                    Scene scene = SceneManager.GetSceneByPath(path);
                    bool wasLoaded = scene.IsValid() && scene.isLoaded;
                    if (!wasLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    try
                    {
                        foreach (PlayerController player in scene.GetRootGameObjects()
                            .SelectMany(root => root.GetComponentsInChildren<PlayerController>(true)))
                        {
                            SpriteRenderer renderer = player.GetComponent<SpriteRenderer>();
                            string spritePath = AssetDatabase.GetAssetPath(renderer.sprite);
                            CharacterAnimations preview = sets.FirstOrDefault(set => spritePath.Contains("/" + set.name + "/"))
                                ?? sets.First(set => set.characterId == "mask-dude");
                            ConfigurePlayer(player, preview);
                            players++;
                        }
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                    }
                    finally { if (!wasLoaded) EditorSceneManager.CloseScene(scene, true); }
                }
            }
            finally { if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original); }
            AssetDatabase.SaveAssets();
            File.WriteAllText(Result, $"PASS: 4 character controllers, native clips and {players} scene players configured. Existing clips/controllers are preserved on rerun.\n");
        }

        public static void EnsureCharacterAssets(CharacterAnimations set)
        {
            string folder = Root + "/" + set.name;
            EnsureFolder(folder);
            EnsureFolder(Root + "/Shared");
            set.idleClip = ExistingOrCreate(set.idleClip, folder, "Idle", Frames(set.idle, set.name + "/Idle (32x32).png"), true);
            set.runClip = ExistingOrCreate(set.runClip, folder, "Run", Frames(set.run, set.name + "/Run (32x32).png"), true);
            set.jumpClip = ExistingOrCreate(set.jumpClip, folder, "Jump", Frames(set.jump, set.name + "/Jump (32x32).png"), false);
            set.fallClip = ExistingOrCreate(set.fallClip, folder, "Fall", Frames(set.fall, set.name + "/Fall (32x32).png"), true);
            set.doubleJumpClip = ExistingOrCreate(set.doubleJumpClip, folder, "DoubleJump", Frames(set.doubleJump, set.name + "/Double Jump (32x32).png"), false);
            set.wallJumpClip = ExistingOrCreate(set.wallJumpClip, folder, "WallJump", Frames(set.wallJump, set.name + "/Wall Jump (32x32).png"), true);
            set.hitClip = ExistingOrCreate(set.hitClip, folder, "Hit", Frames(set.hit, set.name + "/Hit (32x32).png"), false);
            set.appearingClip = ExistingOrCreate(set.appearingClip, Root + "/Shared", "Appearing", Frames(set.appearing, "Appearing (96x96).png"), false);
            set.disappearingClip = ExistingOrCreate(set.disappearingClip, Root + "/Shared", "Disappearing", Frames(set.disappearing, "Desappearing (96x96).png"), false);
            if (set.animatorController == null)
            {
                string path = folder + "/" + set.name + ".controller";
                set.animatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path) ?? CreateController(path, set);
            }
            EditorUtility.SetDirty(set);
        }

        public static void ConfigurePlayer(PlayerController player, CharacterAnimations preview)
        {
            Animator animator = player.GetComponent<Animator>();
            if (animator == null) animator = player.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = preview.animatorController;
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            SpriteAnimation legacy = player.GetComponent<SpriteAnimation>();
            if (legacy != null) Object.DestroyImmediate(legacy);
            EditorUtility.SetDirty(animator);
            EditorUtility.SetDirty(player);
        }

        private static AnimatorController CreateController(string path, CharacterAnimations set)
        {
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("State", AnimatorControllerParameterType.Int);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            machine.entryPosition = new Vector3(-240, 40);
            machine.anyStatePosition = new Vector3(-240, 120);
            machine.exitPosition = new Vector3(800, 40);
            int index = 0;
            foreach (PlayerController.State value in Enum.GetValues(typeof(PlayerController.State)))
            {
                AnimatorState state = machine.AddState(value.ToString(), new Vector3((index % 3) * 250, (index / 3) * 110));
                state.motion = set.GetClip(value);
                state.writeDefaultValues = false;
                state.speed = 1;
                if (value == PlayerController.State.Idle) machine.defaultState = state;
                AnimatorStateTransition transition = machine.AddAnyStateTransition(state);
                transition.hasExitTime = false;
                transition.duration = 0;
                transition.canTransitionToSelf = false;
                transition.AddCondition(AnimatorConditionMode.Equals, (int)value, "State");
                index++;
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip ExistingOrCreate(AnimationClip assigned, string folder, string state, Sprite[] frames, bool loop)
        {
            if (assigned != null) return assigned;
            string path = folder + "/" + state + ".anim";
            AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing != null) return existing;
            if (frames.Length == 0 || frames.Any(frame => frame == null))
                throw new InvalidOperationException("Missing source sprite frames for " + path);
            var clip = new AnimationClip { name = state, frameRate = FrameRate };
            var keys = new ObjectReferenceKeyframe[frames.Length];
            for (int index = 0; index < frames.Length; index++)
                keys[index] = new ObjectReferenceKeyframe { time = index / FrameRate, value = frames[index] };
            var binding = new EditorCurveBinding { path = string.Empty, type = typeof(SpriteRenderer), propertyName = "m_Sprite" };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            // Sprite curves include the last frame's sample interval in their duration.
            settings.stopTime = frames.Length / FrameRate;
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static Sprite[] Frames(Sprite[] existing, string path)
        {
            if (existing != null && existing.Length > 0) return existing;
            return AssetDatabase.LoadAllAssetsAtPath(CharacterSprites + path).OfType<Sprite>().OrderBy(sprite => sprite.rect.x).ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }
    }
}
