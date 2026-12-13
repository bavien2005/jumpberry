using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PixelAdventure.UI;
using PixelAdventure.Audio;
using PixelAdventure.Monetization;
using PixelAdventure.Services;

namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(Animator))]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PlayerController : MonoBehaviour
    {
        public enum State { Appearing, Idle, Run, Jump, Fall, DoubleJump, WallJump, Hit, Disappearing }
        [SerializeField] private CharacterAnimations[] characters;
        [SerializeField] private PlayerMovementSettings movementSettings;
        [SerializeField] private float moveSpeed = 1.5f;
        [SerializeField] private float jumpSpeed = 6f;
        [SerializeField] private float acceleration = 18;
        [SerializeField] private float deathY = -4;
        [SerializeField] private bool allowDoubleJump = false;
        [SerializeField] private bool allowWallJump = true;
        [Header("Runner mode")]
        [SerializeField] private bool autoRun;
        private bool jumpSuppressed;
        public void SetJumpSuppressed(bool value) => jumpSuppressed = value;
        [Header("Animation")]
        [Tooltip("Keep Idle/Run through brief gaps in ground contact at tile seams. Does not delay an intentional jump.")]
        [SerializeField, Range(0, 0.12f)] private float groundedAnimationGrace = 0.08f;
        [Header("Audio")]
        [SerializeField] private string hurtSound = "Hurt";

        [Header("Gravity direction")]
        [SerializeField] private bool gravityInverted;
        [SerializeField] private float deathUpperY=1000f;
        private CapsuleCollider2D capsule;
        private Vector2 normalColliderOffset;
        private bool normalVisualFlipY;
        public bool IsGravityInverted=>gravityInverted;
        public float UpSign=>GravityMotion.UpSign(gravityInverted);
        public event Action<bool> GravityChanged;
        public bool SetGravityInverted(bool inverted)
        {
            if(body==null||gravityInverted==inverted)return false;
            gravityInverted=inverted;
            body.linearVelocity=new Vector2(body.linearVelocity.x,0);
            grounded=false;lastGrounded=-1000;wallNormal=0;wallLockUntil=0;
            jumpQueued=false;jumpBufferUntil=-1;specialUntil=0;airJumpAvailable=false;
            ApplyGravityOrientation();
            if(active&&animations!=null)SetState(State.Fall,true);
            GravityChanged?.Invoke(inverted);return true;
        }
        private void ApplyGravityOrientation()
        {
            body.gravityScale=GravityScale*UpSign;
            visual.flipY=normalVisualFlipY^gravityInverted;
            capsule.offset=new Vector2(normalColliderOffset.x,normalColliderOffset.y*UpSign);
        }

        private bool? remoteAutoRun;
        private bool AutoRun => remoteAutoRun ?? (movementSettings != null ? movementSettings.AutoRun : autoRun);
        private bool? remoteAllowDoubleJump;
        private bool? remoteAllowWallJump;
        private bool AllowDoubleJump => remoteAllowDoubleJump
            ?? (movementSettings != null ? movementSettings.AllowDoubleJump : allowDoubleJump);
        private bool AllowWallJump => remoteAllowWallJump
            ?? (movementSettings != null ? movementSettings.AllowWallJump : allowWallJump);

        private readonly Dictionary<string, float> remoteMovementValues = new Dictionary<string, float>();
        private float MoveSpeed => MovementValue(JumpberryRemoteParameters.MoveSpeed,
            movementSettings != null ? movementSettings.MoveSpeed : moveSpeed);
        private float JumpSpeed => MovementValue(JumpberryRemoteParameters.JumpSpeed,
            movementSettings != null ? movementSettings.JumpSpeed : jumpSpeed);
        private float Acceleration => MovementValue(JumpberryRemoteParameters.Acceleration,
            movementSettings != null ? movementSettings.Acceleration : acceleration);
        private float GravityScale => MovementValue(JumpberryRemoteParameters.GravityScale,
            movementSettings != null ? movementSettings.GravityScale : normalGravityScale);
        private float MaxFallSpeed => MovementValue(JumpberryRemoteParameters.MaxFallSpeed,
            movementSettings != null ? movementSettings.MaxFallSpeed : 7f);
        private float JumpBufferSeconds => MovementValue(JumpberryRemoteParameters.JumpBufferSeconds,
            movementSettings != null ? movementSettings.JumpBufferSeconds : 0.12f);
        private float CoyoteTimeSeconds => MovementValue(JumpberryRemoteParameters.CoyoteTimeSeconds,
            movementSettings != null ? movementSettings.CoyoteTimeSeconds : 0.1f);
        private float JumpCutMultiplier => MovementValue(JumpberryRemoteParameters.JumpCutMultiplier,
            movementSettings != null ? movementSettings.JumpCutMultiplier : 0.5f);
        private float WallJumpPushSpeed => MovementValue(JumpberryRemoteParameters.WallJumpPushSpeed,
            movementSettings != null ? movementSettings.WallJumpPushSpeed : 2.2f);
        private float WallJumpLockSeconds => MovementValue(JumpberryRemoteParameters.WallJumpLockSeconds,
            movementSettings != null ? movementSettings.WallJumpLockSeconds : 0.16f);
        private float WallSlideSpeed => MovementValue(JumpberryRemoteParameters.WallSlideSpeed,
            movementSettings != null ? movementSettings.WallSlideSpeed : 0.9f);
        private float WallSlideGravityScale => MovementValue(JumpberryRemoteParameters.WallSlideGravityScale,
            movementSettings != null ? movementSettings.WallSlideGravityScale : 0f);

        private float MovementValue(string key, float fallback) =>
            remoteMovementValues.TryGetValue(key, out float value) ? value : fallback;

        private readonly ContactPoint2D[] contacts = new ContactPoint2D[12];
        private Rigidbody2D body;
        private SpriteRenderer visual;
        private static readonly int AnimationState = Animator.StringToHash("State");
        private Animator animationPlayer;
        private float AnimationDuration => animations.GetClip(CurrentState).length / Mathf.Max(animationPlayer.speed, 0.01f);
        private CharacterAnimations animations;
        private float normalGravityScale;
        private float touchMove;
        private bool touchJumpHeld;
        private bool jumpQueued;
        private float jumpBufferUntil = -1;
        private float lastGrounded = -1;
        private float wallNormal;
        private float specialUntil;
        private float wallLockUntil;
        private bool airJumpAvailable;
        private bool jumpHeldLastFrame;
        private bool inputEnabled;
        private bool active;
        private bool grounded;

        public State CurrentState { get; private set; }
        public bool IsAlive { get; private set; } = true;
        public bool IsReady => active && IsAlive && inputEnabled;
        public bool IsGrounded => grounded;
        public string CharacterId => animations.characterId;
        public string LastDeathCause { get; private set; } = "unknown";
        public Vector2 LastDeathPosition { get; private set; }
        private float protectedUntil;
        public void ProtectFromHazards(float seconds) => protectedUntil = Time.time + seconds;
        public bool TryDieFrom(string trapId) { if (Time.time < protectedUntil || !IsReady) return false; LastDeathCause=trapId; Die(); return true; }
        public void DieFrom(string trapId) => TryDieFrom(trapId);
        public event Action DeathFinished;
        public event Action ExitFinished;
        public event Action<PlayerController> Jumped;

        public void Configure(CharacterAnimations[] animationSets, float fallLimit)
        {
            characters = animationSets;
            deathY = fallLimit;
        }

        private void Awake()
        {
            JumpberryRemoteConfig remote = JumpberryRemoteConfig.Instance;
            if (remote != null && remote.UsesMovementSettings(movementSettings))
            {
                if (remote.TryGetBool(JumpberryRemoteParameters.AllowDoubleJump, out bool doubleJump)) remoteAllowDoubleJump = doubleJump;
                if (remote.TryGetBool(JumpberryRemoteParameters.AllowWallJump, out bool wallJump)) remoteAllowWallJump = wallJump;
                if (remote.TryGetBool(JumpberryRemoteParameters.AutoRun, out bool run)) remoteAutoRun = run;
                foreach (var parameter in JumpberryRemoteParameters.Floats)
                    if (remote.TryGetFloat(parameter.Key, out float value)) remoteMovementValues[parameter.Key] = value;
            }
            else if (remote != null && remote.UsesChapter2MovementSettings(movementSettings)
                && remote.TryGetBool(JumpberryRemoteParameters.Chapter2AllowDoubleJump, out bool chapter2DoubleJump))
            {
                remoteAllowDoubleJump = chapter2DoubleJump;
            }
            body = GetComponent<Rigidbody2D>();
            normalGravityScale = body.gravityScale;
            body.gravityScale = GravityScale;
            visual = GetComponent<SpriteRenderer>();
            normalVisualFlipY=visual.flipY;
            capsule=GetComponent<CapsuleCollider2D>();normalColliderOffset=capsule.offset;
            ApplyGravityOrientation();
            animationPlayer = GetComponent<Animator>();
            string id = JumpberryTrialCharacter.Resolve(gameObject.scene.name, PlayerPrefs.GetString(HomeMenuController.SelectedCharacterKey, "mask-dude"));
            animations = Array.Find(characters, item => item.characterId == id) ?? characters[0];
            if (animations.animatorController == null)
            {
                Debug.LogError("Assign a character Animator Controller and animation clips in Character Animations.", this);
                enabled = false;
                return;
            }
            animationPlayer.runtimeAnimatorController = animations.animatorController;
            body.simulated = false;
            SetState(State.Appearing, true);
        }

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(AnimationDuration);
            body.simulated = true;
            active = inputEnabled = true;
            SetState(State.Idle);
        }

        public void SetTouchInput(float movement, bool pressed, bool held)
        {
            touchMove = movement;
            touchJumpHeld = held;
            jumpQueued |= pressed;
        }

        public void ClearInput()
        {
            touchMove = 0;
            touchJumpHeld = jumpQueued = jumpHeldLastFrame = false;
            jumpBufferUntil = -1;
        }

        public void Freeze()
        {
            inputEnabled = false;
            ClearInput();
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }

        private void Update()
        {
            if (!IsReady || Time.timeScale == 0)
                return;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool pressed = jumpQueued || (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame
                || keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame))
                || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            bool held = touchJumpHeld || (keyboard != null && (keyboard.spaceKey.isPressed
                || keyboard.upArrowKey.isPressed || keyboard.wKey.isPressed))
                || (pad != null && pad.buttonSouth.isPressed);
            jumpQueued = false;
            if (pressed)
                jumpBufferUntil = Time.time + JumpBufferSeconds;
            if (!AutoRun && !held && jumpHeldLastFrame && body.linearVelocity.y * UpSign > 0)
                body.linearVelocity = new Vector2(body.linearVelocity.x, body.linearVelocity.y * JumpCutMultiplier);
            jumpHeldLastFrame = held;
            if (transform.position.y < deathY || transform.position.y > deathUpperY) { LastDeathCause="fall"; Die(); }
        }

        private void FixedUpdate()
        {
            if (!IsReady)
                return;
            ReadContacts();
            float movement = touchMove;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
                movement += (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                    - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
            Gamepad pad = Gamepad.current;
            if (pad != null)
                movement += pad.leftStick.x.ReadValue() + pad.dpad.x.ReadValue();
            movement = AutoRun ? 1 : Mathf.Clamp(movement, -1, 1);
            if (Mathf.Abs(movement) > 0.1f && Time.time >= wallLockUntil)
                visual.flipX = movement < 0;

            bool sliding = AllowWallJump && !grounded && wallNormal != 0
                && movement * wallNormal < 0 && body.linearVelocity.y * UpSign < 0;
            body.gravityScale = (sliding ? WallSlideGravityScale : GravityScale) * UpSign;
            if (Time.time >= wallLockUntil)
                body.linearVelocity = new Vector2(Mathf.MoveTowards(body.linearVelocity.x,
                    movement * MoveSpeed, Acceleration * Time.fixedDeltaTime), body.linearVelocity.y);
            if (sliding)
                body.linearVelocity = new Vector2(body.linearVelocity.x, GravityMotion.ClampFall(body.linearVelocity.y, WallSlideSpeed, gravityInverted));
            body.linearVelocity = new Vector2(body.linearVelocity.x, GravityMotion.ClampFall(body.linearVelocity.y, MaxFallSpeed, gravityInverted));

            if (Time.time <= jumpBufferUntil)
                TryJump();
            UpdateAnimation(sliding, movement);
        }

        private void ReadContacts()
        {
            grounded = false;
            wallNormal = 0;
            int count = body.GetContacts(contacts);
            for (int index = 0; index < count; index++)
            {
                Vector2 normal = contacts[index].normal;
                grounded |= GravityMotion.IsSupport(normal.y, body.linearVelocity.y, gravityInverted);
                if (Mathf.Abs(normal.x) > 0.8f)
                    wallNormal = Mathf.Sign(normal.x);
            }
            if (grounded)
            {
                lastGrounded = Time.time;
                airJumpAvailable = true;
            }
        }

        private void TryJump()
        {
            if (jumpSuppressed) { jumpBufferUntil = -1; return; }
            State jumpState;
            if (grounded || Time.time - lastGrounded <= CoyoteTimeSeconds)
            {
                jumpState = State.Jump;
                lastGrounded = -1;
                grounded = false;
            }
            else if (AllowWallJump && wallNormal != 0)
            {
                jumpState = State.WallJump;
                body.linearVelocity = new Vector2(wallNormal * WallJumpPushSpeed, body.linearVelocity.y);
                visual.flipX = wallNormal < 0;
                wallLockUntil = Time.time + WallJumpLockSeconds;
                airJumpAvailable = true;
            }
            else if (AllowDoubleJump && airJumpAvailable)
            {
                jumpState = State.DoubleJump;
                airJumpAvailable = false;
            }
            else
                return;

            jumpBufferUntil = -1;
            body.linearVelocity = new Vector2(body.linearVelocity.x, JumpSpeed * UpSign);
            SetState(jumpState, true);
            specialUntil = jumpState == State.Jump ? 0 : Time.time + AnimationDuration;
            Jumped?.Invoke(this);
        }

        private void UpdateAnimation(bool sliding, float movement)
        {
            bool groundAnimation = grounded || ((CurrentState == State.Idle || CurrentState == State.Run)
                && Time.time - lastGrounded <= groundedAnimationGrace);
            if (groundAnimation)
                specialUntil = 0;
            if (Time.time < specialUntil)
                return;
            bool running = Mathf.Abs(body.linearVelocity.x) > 0.05f || Mathf.Abs(movement) > 0.1f;
            SetState(groundAnimation ? (running ? State.Run : State.Idle)
                : sliding ? State.WallJump : body.linearVelocity.y * UpSign > 0.05f ? State.Jump : State.Fall);
        }

        public void ApplyTrapImpulse(Vector2 velocity, float horizontalLockSeconds)
        {
            if (!IsReady) return;
            ClearInput();
            grounded = false;
            lastGrounded = -1;
            wallNormal = 0;
            body.gravityScale = GravityScale * UpSign;
            body.linearVelocity = velocity;
            wallLockUntil = Time.time + Mathf.Max(0, horizontalLockSeconds);
            specialUntil = 0;
            SetState(velocity.y * UpSign > 0 ? State.Jump : State.Fall, true);
        }

        public void Die()
        {
            if (!IsReady)
                return;
            LastDeathPosition = transform.position;
            IsAlive = false;
            if (AudioManager.Instance != null && !string.IsNullOrEmpty(hurtSound))
                AudioManager.Instance.PlaySound(hurtSound);
            StartCoroutine(DieSequence());
        }

        private IEnumerator DieSequence()
        {
            Freeze();
            SetState(State.Hit, true);
            yield return new WaitForSeconds(AnimationDuration);
            SetState(State.Disappearing, true);
            yield return new WaitForSeconds(AnimationDuration);
            visual.enabled = false;
            DeathFinished?.Invoke();
        }

        public void ExitLevel()
        {
            if (!IsReady)
                return;
            StartCoroutine(ExitSequence());
        }

        private IEnumerator ExitSequence()
        {
            active = false;
            Freeze();
            SetState(State.Disappearing, true);
            yield return new WaitForSeconds(AnimationDuration);
            visual.enabled = false;
            ExitFinished?.Invoke();
        }

        private void SetState(State state, bool restart = false)
        {
            if (!restart && CurrentState == state)
                return;
            CurrentState = state;
            animationPlayer.SetInteger(AnimationState, (int)state);
            if (restart)
                animationPlayer.Play("Base Layer." + state, 0, 0);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                ClearInput();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                ClearInput();
        }
    }
}
