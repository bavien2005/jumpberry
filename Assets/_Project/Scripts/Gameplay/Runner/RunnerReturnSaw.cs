using UnityEngine;

namespace PixelAdventure.Gameplay
{
    // Outward pass, brief pause, faster return, then retract. No attempt counter.
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class RunnerReturnSaw : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Rigidbody2D movingBody;
        [SerializeField] private Collider2D danger;
        [SerializeField] private Transform triggerLine, turnaround, retractPoint, blade;
        [SerializeField, Min(.05f)] private float outwardSeconds = 1.2f;
        [SerializeField, Min(0)] private float pauseSeconds = .06f;
        [SerializeField, Min(.05f)] private float returnSeconds = .5f;
        [SerializeField, Min(.05f)] private float retractSeconds = .16f;
        [SerializeField] private GameObject outwardLabel, returnLabel;
        private Vector2 start;
        private float elapsed;
        private int phase;
        public bool HasTriggered { get; private set; }
        public bool HasReturned => phase >= 3;
        private void Awake()
        {
            start = movingBody.position;
            if (returnLabel != null) returnLabel.SetActive(false);
        }
        private void FixedUpdate()
        {
            if (!player.IsReady) return;
            if (!HasTriggered)
            {
                if (player.transform.position.x < triggerLine.position.x) return;
                HasTriggered = true;
                phase = 1;
            }
            elapsed += Time.fixedDeltaTime;
            if (blade != null) blade.Rotate(0, 0, -650 * Time.fixedDeltaTime);
            if (phase == 1)
            {
                movingBody.MovePosition(Vector2.Lerp(start, turnaround.position, elapsed / outwardSeconds));
                if (elapsed >= outwardSeconds) { phase = 2; elapsed = 0; }
            }
            else if (phase == 2 && elapsed >= pauseSeconds)
            {
                phase = 3; elapsed = 0;
                if (outwardLabel != null) outwardLabel.SetActive(false);
                if (returnLabel != null) returnLabel.SetActive(true);
            }
            else if (phase == 3)
            {
                movingBody.MovePosition(Vector2.Lerp(turnaround.position, start, elapsed / returnSeconds));
                if (elapsed >= returnSeconds) { phase = 4; elapsed = 0; danger.enabled = false; }
            }
            else if (phase == 4)
            {
                movingBody.MovePosition(Vector2.Lerp(start, retractPoint.position, elapsed / retractSeconds));
                if (elapsed >= retractSeconds) { phase = 5; movingBody.linearVelocity = Vector2.zero; }
            }
        }
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            if (turnaround != null) Gizmos.DrawLine(transform.position, turnaround.position);
            if (triggerLine != null) Gizmos.DrawLine(triggerLine.position + Vector3.down * .3f, triggerLine.position + Vector3.up);
        }
    }
}
