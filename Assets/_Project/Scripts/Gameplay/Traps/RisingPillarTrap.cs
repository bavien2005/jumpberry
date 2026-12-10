using UnityEngine;
using PixelAdventure.Monetization;

namespace PixelAdventure.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D), typeof(Rigidbody2D))]
    public sealed class RisingPillarTrap : MonoBehaviour
    {
        private enum Phase { Ready, Extending, Holding, Retracting, Spent }
        [SerializeField, TextArea] private string description;
        [Header("Authored scene references")]
        [SerializeField] private PlayerController player;
        [SerializeField] private BoxCollider2D takeoffZone;
        [SerializeField] private BoxCollider2D pillarCollider;
        [SerializeField] private Transform grassCap;
        [SerializeField] private SpriteRenderer[] shaftStrips;
        [Tooltip("World-space height reached by the TOP of the pillar. Keep this at the underside of the ceiling.")]
        [SerializeField] private Transform ceilingTarget;
        [Header("Growth settings")]
        [Tooltip("World units per second. Higher values make the pillar shoot up faster.")]
        [SerializeField, Min(0.01f)] private float extendSpeed = 7.5f;
        [Tooltip("Seconds spent at full height before automatically retracting, even if the player has died.")]
        [SerializeField, Min(0)] private float holdDuration = 0.55f;
        [SerializeField, Min(0.01f)] private float retractSpeed = 3.2f;
        [Tooltip("Contact with the newly raised section is lethal while extending or holding. The original base stays an ordinary platform.")]
        [SerializeField] private bool lethalWhileRaised = true;

        private Phase phase;
        private Vector2 closedSize, closedOffset;
        private Vector3 capPosition;
        private float normalTop, maximumExtension, height, elapsed;
        public bool HasTriggered => ActivationCount > 0;
        public bool IsFinished => phase == Phase.Spent;
        public float Extension => height;
        public float MaximumExtension => maximumExtension;
        public int ActivationCount { get; private set; }

        private void Awake()
        {
            if (player == null || takeoffZone == null || pillarCollider == null || grassCap == null || ceilingTarget == null
                || shaftStrips == null || shaftStrips.Length == 0)
            {
                Debug.LogError("Assign the player, takeoff zone, pillar collider, grass cap, shaft strips and ceiling target.", this);
                enabled = false;
                return;
            }
            closedSize = pillarCollider.size;
            closedOffset = pillarCollider.offset;
            capPosition = grassCap.localPosition;
            normalTop = transform.TransformPoint(closedOffset + Vector2.up * closedSize.y * 0.5f).y;
            maximumExtension = Mathf.Max(0, (ceilingTarget.position.y - normalTop) / transform.lossyScale.y);
            ApplyHeight(0);
        }
        private void OnEnable() { if (player != null) player.Jumped += OnPlayerJumped; }
        private void OnDisable() { if (player != null) player.Jumped -= OnPlayerJumped; }
        private void OnPlayerJumped(PlayerController actor)
        {
            // Successful ground jumps share one event for touch, keyboard and gamepad input.
            // A vertical feint on the safe first platform can spend this one-shot trap.
            if (phase != Phase.Ready || !actor.IsReady || actor.CurrentState != PlayerController.State.Jump
                || !takeoffZone.bounds.Contains(actor.transform.position)) return;
            ActivationCount++;
            phase = Phase.Extending;
            elapsed = 0;
        }
        private void FixedUpdate()
        {
            switch (phase)
            {
                case Phase.Extending:
                    ApplyHeight(Mathf.MoveTowards(height, maximumExtension, extendSpeed * Time.fixedDeltaTime));
                    if (height >= maximumExtension) { phase = Phase.Holding; elapsed = 0; }
                    break;
                case Phase.Holding:
                    elapsed += Time.fixedDeltaTime;
                    if (elapsed >= holdDuration) phase = Phase.Retracting;
                    break;
                case Phase.Retracting:
                    ApplyHeight(Mathf.MoveTowards(height, 0, retractSpeed * Time.fixedDeltaTime));
                    if (height <= 0) phase = Phase.Spent;
                    break;
            }
        }
        private void ApplyHeight(float value)
        {
            height = value;
            pillarCollider.size = closedSize + Vector2.up * height;
            pillarCollider.offset = closedOffset + Vector2.up * (height * 0.5f);
            grassCap.localPosition = capPosition + Vector3.up * height;
            foreach (SpriteRenderer strip in shaftStrips)
            {
                if (strip == null) continue;
                Vector3 p = strip.transform.localPosition;
                p.y = capPosition.y + height * 0.5f;
                strip.transform.localPosition = p;
                strip.size = new Vector2(strip.size.x, Mathf.Max(height, 0.001f));
                strip.enabled = height > 0.0001f;
            }
        }
        private void OnCollisionEnter2D(Collision2D hit) => CheckCrush(hit);
        private void OnCollisionStay2D(Collision2D hit) => CheckCrush(hit);
        private void CheckCrush(Collision2D hit)
        {
            if (!lethalWhileRaised || height <= 0.01f || (phase != Phase.Extending && phase != Phase.Holding)) return;
            PlayerController actor = hit.collider.GetComponentInParent<PlayerController>();
            if (actor != player || !actor.IsReady) return;
            for (int i = 0; i < hit.contactCount; i++)
                if (hit.GetContact(i).point.y >= normalTop - 0.025f) { actor.DieFrom(JumpberryRunTelemetry.HazardId(transform)); return; }
        }
        private void OnDrawGizmosSelected()
        {
            if (takeoffZone != null)
            {
                Gizmos.color = new Color(1, 0.65f, 0.1f, 0.3f);
                Gizmos.DrawCube(takeoffZone.bounds.center, takeoffZone.bounds.size);
            }
            if (ceilingTarget == null || pillarCollider == null) return;
            Gizmos.color = Color.yellow;
            Vector3 p = ceilingTarget.position;
            Gizmos.DrawLine(p - Vector3.right * pillarCollider.bounds.extents.x, p + Vector3.right * pillarCollider.bounds.extents.x);
            Gizmos.DrawLine(pillarCollider.bounds.center, p);
        }
    }
}