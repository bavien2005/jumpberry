using UnityEngine;

namespace PixelAdventure.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class TrollTrap : MonoBehaviour
    {
        public enum Action { Move, Disappear }
        private enum Phase { Idle, Waiting, Moving, Holding, Returning, Finished }

        [SerializeField, TextArea] private string description;
        [SerializeField] private Action action;
        [Header("Authored geometry")]
        [SerializeField] private Rigidbody2D movingBody;
        [SerializeField] private Transform destination;
        [SerializeField] private Collider2D[] solidSurfaces;
        [SerializeField] private Renderer[] artwork;
        [Header("Timing (seconds)")]
        [SerializeField, Min(0)] private float delay = 0.04f;
        [SerializeField, Min(0.02f)] private float moveDuration = 0.16f;
        [SerializeField, Min(0)] private float holdDuration = 0.6f;
        [SerializeField, Min(0.02f)] private float returnDuration = 0.35f;
        [SerializeField] private bool returnToStart;
        [SerializeField] private bool singleUse = true;
        [Header("Push on physical contact")]
        [Tooltip("World-space launch velocity. Zero leaves ordinary platform collisions in charge.")]
        [SerializeField] private Vector2 launchVelocity;
        [SerializeField, Min(0)] private float horizontalInputLock = 0.18f;
        [Header("Authored reaction")]
        [SerializeField] private GameObject reaction;
        [SerializeField, Min(0)] private float reactionDuration = 0.7f;

        private Phase phase;
        private Vector2 startPosition;
        private float elapsed;
        private float reactionRemaining;
        private bool launchedPlayer;

        public bool HasTriggered { get; private set; }
        public bool IsFinished => phase == Phase.Finished;
        public bool IsBusy => phase != Phase.Idle && phase != Phase.Finished;
        public int ActivationCount { get; private set; }
        public Vector2 StartPosition => startPosition;
        public Transform Destination => destination;
        public Rigidbody2D MovingBody => movingBody;

        private void Awake()
        {
            if (movingBody != null) startPosition = movingBody.position;
            if (reaction != null) reaction.SetActive(false);
        }

        public bool Activate(PlayerController player)
        {
            if (player == null || !player.IsReady || phase != Phase.Idle || (singleUse && HasTriggered))
                return false;
            if (action == Action.Move && (movingBody == null || destination == null))
            {
                Debug.LogError("Assign the moving body and destination of this trap.", this);
                return false;
            }
            HasTriggered = true;
            ActivationCount++;
            launchedPlayer = false;
            elapsed = 0;
            phase = Phase.Waiting;
            reactionRemaining = reactionDuration;
            if (reaction != null) reaction.SetActive(true);
            return true;
        }

        private void FixedUpdate()
        {
            if (reactionRemaining > 0)
            {
                reactionRemaining -= Time.fixedDeltaTime;
                if (reactionRemaining <= 0 && reaction != null) reaction.SetActive(false);
            }
            elapsed += Time.fixedDeltaTime;
            switch (phase)
            {
                case Phase.Waiting:
                    if (elapsed < delay) break;
                    if (action == Action.Disappear)
                    {
                        foreach (Collider2D surface in solidSurfaces) if (surface != null) surface.enabled = false;
                        foreach (Renderer image in artwork) if (image != null) image.enabled = false;
                        Enter(Phase.Finished);
                    }
                    else Enter(Phase.Moving);
                    break;
                case Phase.Moving:
                    movingBody.MovePosition(Vector2.Lerp(startPosition, destination.position,
                        Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / moveDuration))));
                    if (elapsed >= moveDuration) Enter(Phase.Holding);
                    break;
                case Phase.Holding:
                    movingBody.linearVelocity = Vector2.zero;
                    if (elapsed >= holdDuration) Enter(returnToStart ? Phase.Returning : Phase.Finished);
                    break;
                case Phase.Returning:
                    movingBody.MovePosition(Vector2.Lerp(destination.position, startPosition,
                        Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / returnDuration))));
                    if (elapsed >= returnDuration) Enter(singleUse ? Phase.Finished : Phase.Idle);
                    break;
                case Phase.Finished:
                    if (movingBody != null) movingBody.linearVelocity = Vector2.zero;
                    break;
            }
        }

        private void Enter(Phase next) { phase = next; elapsed = 0; }
        private void OnCollisionEnter2D(Collision2D collision) => Push(collision);
        private void OnCollisionStay2D(Collision2D collision) => Push(collision);

        private void Push(Collision2D collision)
        {
            if (phase != Phase.Moving || launchedPlayer || launchVelocity == Vector2.zero) return;
            PlayerController player = collision.collider.GetComponentInParent<PlayerController>();
            if (player == null || !player.IsReady) return;
            launchedPlayer = true;
            player.ApplyTrapImpulse(launchVelocity, horizontalInputLock);
        }

        private void OnDrawGizmosSelected()
        {
            if (movingBody == null || destination == null) return;
            Gizmos.color = new Color(1, 0.65f, 0.1f, 0.9f);
            Gizmos.DrawLine(movingBody.position, destination.position);
            Gizmos.DrawWireSphere(destination.position, 0.045f);
        }
    }
}
