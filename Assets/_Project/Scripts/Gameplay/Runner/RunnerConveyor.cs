using System.Collections.Generic;
using UnityEngine;

namespace PixelAdventure.Gameplay
{
    // Runs after PlayerController so the belt affects only supported ground movement, never an airborne jump.
    [DefaultExecutionOrder(100)]
    public sealed class RunnerConveyor : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerMovementSettings movementSettings;
        [SerializeField] private Transform triggerLine;
        [SerializeField] private Transform[] rollers;
        [SerializeField] private SpriteRenderer warningLamp;
        [SerializeField] private GameObject forwardLabel, reverseLabel;
        [SerializeField, Range(.2f, 2)] private float normalMultiplier = 1.08f;
        [SerializeField, Range(-1, .9f)] private float reverseMultiplier = -.3f;
        [SerializeField, Min(.05f)] private float reverseSeconds = .22f;
        private readonly HashSet<Collider2D> contacts = new HashSet<Collider2D>();
        private float elapsed;
        public bool HasTriggered { get; private set; }
        public bool IsReversing => HasTriggered && elapsed < reverseSeconds;
        private void Awake() { if (reverseLabel != null) reverseLabel.SetActive(false); }
        private void FixedUpdate()
        {
            if (!player.IsReady) return;
            if (!HasTriggered && player.transform.position.x >= triggerLine.position.x) HasTriggered = true;
            if (HasTriggered) elapsed += Time.fixedDeltaTime;
            if (warningLamp != null) warningLamp.color = IsReversing ? new Color(1,.2f,.15f) : new Color(1,.72f,.2f);
            if (forwardLabel != null) forwardLabel.SetActive(!IsReversing);
            if (reverseLabel != null) reverseLabel.SetActive(IsReversing);
            float multiplier = IsReversing ? reverseMultiplier : normalMultiplier;
            foreach (Transform roller in rollers) roller.Rotate(0,0,-multiplier*320*Time.fixedDeltaTime);
            contacts.RemoveWhere(c => c == null);
            if (contacts.Count == 0 || !player.IsGrounded) return;
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            if (body.linearVelocity.y > .1f) return;
            float speed = movementSettings != null ? movementSettings.MoveSpeed : 1.8f;
            body.linearVelocity = new Vector2(speed * multiplier, body.linearVelocity.y);
        }
        private void OnCollisionEnter2D(Collision2D collision) { Register(collision); }
        private void OnCollisionStay2D(Collision2D collision) { Register(collision); }
        private void Register(Collision2D collision)
        {
            if (collision.collider.GetComponentInParent<PlayerController>() == player) contacts.Add(collision.collider);
        }
        private void OnCollisionExit2D(Collision2D collision) { contacts.Remove(collision.collider); }
        private void OnDisable() { contacts.Clear(); }
    }
}
