using UnityEngine;

namespace PixelAdventure.Gameplay
{
    [CreateAssetMenu(menuName = "Jumpberry/Character Animations")]
    public sealed class CharacterAnimations : ScriptableObject
    {
        public string characterId;
        [Header("Editable Unity animations")]
        public RuntimeAnimatorController animatorController;
        public AnimationClip idleClip;
        public AnimationClip runClip;
        public AnimationClip jumpClip;
        public AnimationClip fallClip;
        public AnimationClip doubleJumpClip;
        public AnimationClip wallJumpClip;
        public AnimationClip hitClip;
        public AnimationClip appearingClip;
        public AnimationClip disappearingClip;

        // Source frames are retained for creating missing clips. Gameplay plays the native clips above.
        [HideInInspector] public Sprite[] idle;
        [HideInInspector] public Sprite[] run;
        [HideInInspector] public Sprite[] jump;
        [HideInInspector] public Sprite[] fall;
        [HideInInspector] public Sprite[] doubleJump;
        [HideInInspector] public Sprite[] wallJump;
        [HideInInspector] public Sprite[] hit;
        [HideInInspector] public Sprite[] appearing;
        [HideInInspector] public Sprite[] disappearing;

        public AnimationClip GetClip(PlayerController.State state) => state switch
        {
            PlayerController.State.Idle => idleClip,
            PlayerController.State.Run => runClip,
            PlayerController.State.Jump => jumpClip,
            PlayerController.State.Fall => fallClip,
            PlayerController.State.DoubleJump => doubleJumpClip,
            PlayerController.State.WallJump => wallJumpClip,
            PlayerController.State.Hit => hitClip,
            PlayerController.State.Appearing => appearingClip,
            _ => disappearingClip
        };
    }
}
