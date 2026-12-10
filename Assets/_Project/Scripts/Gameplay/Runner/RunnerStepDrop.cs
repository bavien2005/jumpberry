using UnityEngine;

namespace PixelAdventure.Gameplay
{
    // A landing starts the same short countdown on every attempt.
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class RunnerStepDrop : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Rigidbody2D movingBody;
        [SerializeField] private Collider2D surface;
        [SerializeField, Min(.02f)] private float landingGraceSeconds = .2f;
        [SerializeField, Min(.05f)] private float fallSeconds = .35f;
        [SerializeField] private GameObject intactLabel, brokenLabel;
        private Vector2 start;
        private float angle, elapsed;
        public bool HasTriggered { get; private set; }
        private void Awake()
        {
            start = movingBody.position;
            angle = movingBody.rotation;
            if (brokenLabel != null) brokenLabel.SetActive(false);
        }
        private void OnCollisionEnter2D(Collision2D hit) => TryArm(hit);
        private void OnCollisionStay2D(Collision2D hit) => TryArm(hit);
        private void TryArm(Collision2D hit)
        {
            if (HasTriggered || !player.IsReady || hit.gameObject.GetComponentInParent<PlayerController>() != player) return;
            if (player.transform.position.y < surface.bounds.max.y || player.GetComponent<Rigidbody2D>().linearVelocity.y > .1f) return;
            bool landed = false;
            for (int i = 0; i < hit.contactCount; i++)
                if (hit.GetContact(i).point.y >= surface.bounds.max.y - .025f) landed = true;
            if (!landed) return;
            HasTriggered = true;
            if (intactLabel != null) intactLabel.SetActive(false);
            if (brokenLabel != null) brokenLabel.SetActive(true);
        }
        private void FixedUpdate()
        {
            if (!HasTriggered || !player.IsReady) return;
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.Clamp01((elapsed - landingGraceSeconds) / fallSeconds);
            if (elapsed < landingGraceSeconds) return;
            surface.enabled = false;
            movingBody.MovePosition(start + Vector2.down * (t * t));
            movingBody.MoveRotation(angle - 75 * t);
        }
    }
}
