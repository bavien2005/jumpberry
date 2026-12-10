using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class RunnerTroll : MonoBehaviour
    {
        [SerializeField, TextArea] private string description;
        [SerializeField] private PlayerController player;
        [SerializeField] private Rigidbody2D movingBody;
        [SerializeField] private Transform destination;
        [SerializeField] private Transform triggerLine;
        [SerializeField, Min(.02f)] private float moveDuration = .25f;
        [SerializeField] private bool returnToStart;
        [SerializeField, Min(0)] private float holdDuration = .8f;
        [SerializeField, Min(.02f)] private float returnDuration = .3f;
        [SerializeField] private GameObject beforeReaction;
        [SerializeField] private GameObject afterReaction;
        private Vector2 start;
        private float elapsed;
        private int phase;
        public bool HasTriggered { get; private set; }
        private void Awake()
        {
            start = movingBody.position;
            if (afterReaction != null) afterReaction.SetActive(false);
        }
        private void FixedUpdate()
        {
            if (!HasTriggered)
            {
                if (!player.IsReady || player.transform.position.x < triggerLine.position.x) return;
                HasTriggered = true; phase = 1;
                if (beforeReaction != null) beforeReaction.SetActive(false);
                if (afterReaction != null) afterReaction.SetActive(true);
            }
            elapsed += Time.fixedDeltaTime;
            if (phase == 1)
            {
                movingBody.MovePosition(Vector2.Lerp(start, destination.position, Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / moveDuration))));
                if (elapsed >= moveDuration) { movingBody.position = destination.position; phase = 2; elapsed = 0; }
            }
            else if (phase == 2 && returnToStart && elapsed >= holdDuration) { phase = 3; elapsed = 0; }
            else if (phase == 3)
            {
                movingBody.MovePosition(Vector2.Lerp(destination.position, start, Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / returnDuration))));
                if (elapsed >= returnDuration) { movingBody.position = start; phase = 4; }
            }
            if (phase == 2 || phase == 4) movingBody.linearVelocity = Vector2.zero;
        }
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            if (movingBody != null && destination != null) Gizmos.DrawLine(movingBody.position, destination.position);
            if (triggerLine != null) Gizmos.DrawLine(triggerLine.position + Vector3.down * .3f, triggerLine.position + Vector3.up);
        }
    }
}