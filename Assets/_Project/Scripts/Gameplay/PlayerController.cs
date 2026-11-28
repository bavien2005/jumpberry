using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using PixelAdventure.UI;
using PixelAdventure.Audio;

namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(SpriteAnimation))]
    public sealed class PlayerController : MonoBehaviour
    {
        public enum State { Appearing, Idle, Run, Jump, Fall, DoubleJump, WallJump, Hit, Disappearing }
        [SerializeField] private CharacterAnimations[] characters;
        [SerializeField] private float moveSpeed = 1.5f;
        [SerializeField] private float jumpSpeed = 5.2f;
        [SerializeField] private float acceleration = 18;
        [SerializeField] private float deathY = -4;
        [SerializeField] private bool allowDoubleJump = true;
        [SerializeField] private bool allowWallJump = true;
        [Header("Audio")]
        [SerializeField] private string hurtSound = "Hurt";

        private readonly ContactPoint2D[] contacts = new ContactPoint2D[12];
        private Rigidbody2D body;
        private SpriteRenderer visual;
        private SpriteAnimation animationPlayer;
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
        public event Action DeathFinished;
        public event Action ExitFinished;

        public void Configure(CharacterAnimations[] animationSets, float fallLimit)
        {
            characters = animationSets;
            deathY = fallLimit;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            normalGravityScale = body.gravityScale;
            visual = GetComponent<SpriteRenderer>();
            animationPlayer = GetComponent<SpriteAnimation>();
            string id = PlayerPrefs.GetString(HomeMenuController.SelectedCharacterKey, "mask-dude");
            animations = Array.Find(characters, item => item.characterId == id) ?? characters[0];
            body.simulated = false;
            SetState(State.Appearing, true);
        }

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(animationPlayer.Duration);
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
                jumpBufferUntil = Time.time + 0.12f;
            if (!held && jumpHeldLastFrame && body.linearVelocity.y > 0)
                body.linearVelocity = new Vector2(body.linearVelocity.x, body.linearVelocity.y * 0.5f);
            jumpHeldLastFrame = held;
            if (transform.position.y < deathY)
                Die();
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
            movement = Mathf.Clamp(movement, -1, 1);
            if (Mathf.Abs(movement) > 0.1f && Time.time >= wallLockUntil)
                visual.flipX = movement < 0;

            bool sliding = allowWallJump && !grounded && wallNormal != 0
                && movement * wallNormal < 0 && body.linearVelocity.y < 0;
            body.gravityScale = sliding ? 0 : normalGravityScale;
            if (Time.time >= wallLockUntil)
                body.linearVelocity = new Vector2(Mathf.MoveTowards(body.linearVelocity.x,
                    movement * moveSpeed, acceleration * Time.fixedDeltaTime), body.linearVelocity.y);
            if (sliding)
                body.linearVelocity = new Vector2(body.linearVelocity.x, Mathf.Max(body.linearVelocity.y, -0.9f));
            body.linearVelocity = new Vector2(body.linearVelocity.x, Mathf.Max(body.linearVelocity.y, -7));

            if (Time.time <= jumpBufferUntil)
                TryJump();
            UpdateAnimation(sliding);
        }

        private void ReadContacts()
        {
            grounded = false;
            wallNormal = 0;
            int count = body.GetContacts(contacts);
            for (int index = 0; index < count; index++)
            {
                Vector2 normal = contacts[index].normal;
                grounded |= normal.y > 0.65f && body.linearVelocity.y <= 0.1f;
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
            State jumpState;
            if (grounded || Time.time - lastGrounded <= 0.1f)
            {
                jumpState = State.Jump;
                lastGrounded = -1;
                grounded = false;
            }
            else if (allowWallJump && wallNormal != 0)
            {
                jumpState = State.WallJump;
                body.linearVelocity = new Vector2(wallNormal * 2.2f, body.linearVelocity.y);
                visual.flipX = wallNormal < 0;
                wallLockUntil = Time.time + 0.16f;
                airJumpAvailable = true;
            }
            else if (allowDoubleJump && airJumpAvailable)
            {
                jumpState = State.DoubleJump;
                airJumpAvailable = false;
            }
            else
                return;

            jumpBufferUntil = -1;
            body.linearVelocity = new Vector2(body.linearVelocity.x, jumpSpeed);
            SetState(jumpState, true);
            specialUntil = jumpState == State.Jump ? 0 : Time.time + animationPlayer.Duration;
        }

        private void UpdateAnimation(bool sliding)
        {
            if (grounded)
                specialUntil = 0;
            if (Time.time < specialUntil)
                return;
            SetState(grounded ? (Mathf.Abs(body.linearVelocity.x) > 0.05f ? State.Run : State.Idle)
                : sliding ? State.WallJump : body.linearVelocity.y > 0.05f ? State.Jump : State.Fall);
        }

        public void Die()
        {
            if (!IsReady)
                return;
            IsAlive = false;
            if (AudioManager.Instance != null && !string.IsNullOrEmpty(hurtSound))
                AudioManager.Instance.PlaySound(hurtSound);
            StartCoroutine(DieSequence());
        }

        private IEnumerator DieSequence()
        {
            Freeze();
            SetState(State.Hit, true);
            yield return new WaitForSeconds(animationPlayer.Duration);
            SetState(State.Disappearing, true);
            yield return new WaitForSeconds(animationPlayer.Duration);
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
            yield return new WaitForSeconds(animationPlayer.Duration);
            visual.enabled = false;
            ExitFinished?.Invoke();
        }

        private void SetState(State state, bool restart = false)
        {
            if (!restart && CurrentState == state)
                return;
            CurrentState = state;
            Sprite[] frames = state switch
            {
                State.Appearing => animations.appearing,
                State.Idle => animations.idle,
                State.Run => animations.run,
                State.Jump => animations.jump,
                State.Fall => animations.fall,
                State.DoubleJump => animations.doubleJump,
                State.WallJump => animations.wallJump,
                State.Hit => animations.hit,
                _ => animations.disappearing
            };
            bool repeat = state == State.Idle || state == State.Run || state == State.Fall || state == State.WallJump;
            animationPlayer.Play(frames, repeat, 15);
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
