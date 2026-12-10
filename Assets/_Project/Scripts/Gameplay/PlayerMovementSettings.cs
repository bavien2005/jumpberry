using UnityEngine;

namespace PixelAdventure.Gameplay
{
    [CreateAssetMenu(menuName = "Jumpberry/Player Movement Settings")]
    public sealed class PlayerMovementSettings : ScriptableObject
    {
        [SerializeField, Min(0)] private float moveSpeed = 1.5f;
        [SerializeField, Min(0)] private float jumpSpeed = 6f;
        [SerializeField, Min(0)] private float acceleration = 18f;

        [Header("Jump and falling")]
        [Tooltip("Gravity multiplier on Rigidbody2D. Lower values make falling slower.")]
        [SerializeField, Range(0.1f, 10f)] private float gravityScale = 2.2f;
        [Tooltip("Maximum downward speed.")]
        [SerializeField, Range(0.1f, 30f)] private float maxFallSpeed = 7f;
        [Tooltip("Remember a jump press shortly before landing, in seconds.")]
        [SerializeField, Range(0f, 0.5f)] private float jumpBufferSeconds = 0.12f;
        [Tooltip("Allow a jump shortly after walking off an edge, in seconds.")]
        [SerializeField, Range(0f, 0.5f)] private float coyoteTimeSeconds = 0.1f;
        [Tooltip("Remaining upward speed when the jump button is released.")]
        [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;
        [Tooltip("Horizontal speed when jumping away from a wall.")]
        [SerializeField, Range(0f, 10f)] private float wallJumpPushSpeed = 2.2f;
        [Tooltip("Time before horizontal steering resumes after a wall jump.")]
        [SerializeField, Range(0f, 1f)] private float wallJumpLockSeconds = 0.16f;
        [Tooltip("Maximum downward speed while sliding on a wall.")]
        [SerializeField, Range(0f, 10f)] private float wallSlideSpeed = 0.9f;
        [Tooltip("Gravity multiplier while sliding on a wall. Zero keeps the existing behavior.")]
        [SerializeField, Range(0f, 10f)] private float wallSlideGravityScale = 0f;
        [Tooltip("Move right automatically without holding a direction.")]
        [SerializeField] private bool autoRun;

        [Header("Jump abilities")]
        [Tooltip("Allow one extra jump in mid-air.")]
        [SerializeField] private bool allowDoubleJump;
        [Tooltip("Allow wall sliding and jumping away from a wall.")]
        [SerializeField] private bool allowWallJump = true;

        public float GravityScale => gravityScale;
        public float MaxFallSpeed => maxFallSpeed;
        public float JumpBufferSeconds => jumpBufferSeconds;
        public float CoyoteTimeSeconds => coyoteTimeSeconds;
        public float JumpCutMultiplier => jumpCutMultiplier;
        public float WallJumpPushSpeed => wallJumpPushSpeed;
        public float WallJumpLockSeconds => wallJumpLockSeconds;
        public float WallSlideSpeed => wallSlideSpeed;
        public float WallSlideGravityScale => wallSlideGravityScale;
        public bool AutoRun => autoRun;
        public bool AllowDoubleJump => allowDoubleJump;
        public bool AllowWallJump => allowWallJump;
        public float MoveSpeed => moveSpeed;
        public float JumpSpeed => jumpSpeed;
        public float Acceleration => acceleration;
    }
}
