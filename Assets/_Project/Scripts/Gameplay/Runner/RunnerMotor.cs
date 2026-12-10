using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PixelAdventure.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class RunnerMotor : MonoBehaviour
    {
        [Serializable] public sealed class SlidePose
        {
            public string characterId;
            public RuntimeAnimatorController controller;
        }
        [SerializeField] private PlayerController player;
        [SerializeField] private CapsuleCollider2D capsule;
        [SerializeField] private SpriteRenderer standingVisual;
        [SerializeField] private Animator slideVisual;
        [SerializeField] private SlidePose[] slidePoses;
        [Header("Slide")]
        [SerializeField, Min(.1f)] private float slideDuration = .85f;
        [SerializeField, Min(.04f)] private float slideHeight = .12f;
        [SerializeField] private LayerMask solidLayers = ~0;
        private Vector2 normalSize, normalOffset;
        private CapsuleDirection2D normalDirection;
        private float slideUntil;
        private bool slidePressed, slideHeld, jumpRequested;
        private readonly Collider2D[] overhead = new Collider2D[8];
        public bool IsSliding { get; private set; }
        public int SlideCount { get; private set; }
        private void Awake()
        {
            normalSize = capsule.size; normalOffset = capsule.offset; normalDirection = capsule.direction;
            slideVisual.gameObject.SetActive(false);
        }
        private void Start()
        {
            SlidePose pose = Array.Find(slidePoses, p => p.characterId == player.CharacterId);
            if (pose != null) slideVisual.runtimeAnimatorController = pose.controller;
        }
        public void SetTouchInput(bool jumpPressed, bool jumpHeld, bool crouchPressed, bool crouchHeld)
        {
            player.SetTouchInput(1, jumpPressed, jumpHeld);
            jumpRequested |= jumpPressed;
            slidePressed |= crouchPressed; slideHeld = crouchHeld;
        }
        public void ClearInput() { slidePressed = slideHeld = jumpRequested = false; }
        private void Update()
        {
            if (!player.IsReady)
            {
                if (IsSliding) SetSliding(false);
                ClearInput(); return;
            }
            if (Time.timeScale == 0) return;
            var keys = Keyboard.current; var pad = Gamepad.current;
            bool pressed = slidePressed || (keys != null && (keys.sKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame || keys.leftCtrlKey.wasPressedThisFrame))
                || (pad != null && pad.buttonEast.wasPressedThisFrame);
            bool held = slideHeld || (keys != null && (keys.sKey.isPressed || keys.downArrowKey.isPressed || keys.leftCtrlKey.isPressed))
                || (pad != null && pad.buttonEast.isPressed);
            bool jump = jumpRequested || (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame))
                || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (pressed && player.IsGrounded)
            {
                slideUntil = Time.time + slideDuration;
                if (!IsSliding) { SlideCount++; SetSliding(true); }
            }
            if (IsSliding && (jump || (Time.time >= slideUntil && !held)) && HasHeadroom()) SetSliding(false);
            slidePressed = jumpRequested = false;
        }
        private bool HasHeadroom()
        {
            float top = normalOffset.y + normalSize.y * .5f;
            float crouchTop = normalOffset.y - (normalSize.y - slideHeight) * .5f + slideHeight * .5f;
            Vector2 center = transform.TransformPoint(new Vector3(normalOffset.x, (top + crouchTop) * .5f, 0));
            Vector2 size = new Vector2(normalSize.x + .026f, Mathf.Max(.01f, top - crouchTop - .012f));
            var filter = new ContactFilter2D(); filter.SetLayerMask(solidLayers); filter.useTriggers = false;
            int count = Physics2D.OverlapBox(center, size, 0, filter, overhead);
            for (int i = 0; i < count; i++) if (overhead[i] != null && !overhead[i].transform.IsChildOf(transform)) return false;
            return true;
        }
        private void SetSliding(bool value)
        {
            IsSliding = value;
            capsule.direction = value ? CapsuleDirection2D.Horizontal : normalDirection;
            capsule.size = value ? new Vector2(normalSize.x, slideHeight) : normalSize;
            capsule.offset = value ? normalOffset - Vector2.up * ((normalSize.y - slideHeight) * .5f) : normalOffset;
            standingVisual.enabled = !value;
            slideVisual.gameObject.SetActive(value);
            player.SetJumpSuppressed(value);
            if (value) { slideVisual.Rebind(); slideVisual.Play("Slide", 0, 0); }
        }
    }
}