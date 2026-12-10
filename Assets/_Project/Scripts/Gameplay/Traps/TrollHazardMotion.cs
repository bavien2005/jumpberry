using UnityEngine;

namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class TrollHazardMotion : MonoBehaviour
    {
        public enum Motion { Patrol, Pendulum }
        [SerializeField] private Motion motion;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private Transform pointA;
        [SerializeField] private Transform pointB;
        [SerializeField, Min(0.1f)] private float period = 2;
        [SerializeField, Range(0, 80)] private float maxAngle = 35;
        [SerializeField] private float phaseOffset;
        private float elapsed;
        private float startAngle;

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            startAngle = body.rotation;
        }
        private void FixedUpdate()
        {
            elapsed += Time.fixedDeltaTime;
            float wave = Mathf.Sin(elapsed * Mathf.PI * 2 / period + phaseOffset);
            if (motion == Motion.Pendulum)
                body.MoveRotation(startAngle + wave * maxAngle);
            else if (pointA != null && pointB != null)
                body.MovePosition(Vector2.Lerp(pointA.position, pointB.position, (wave + 1) * 0.5f));
        }
        private void OnDrawGizmosSelected()
        {
            if (pointA == null || pointB == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(pointA.position, pointB.position);
        }
    }
}
