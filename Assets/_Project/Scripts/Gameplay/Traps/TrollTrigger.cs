using UnityEngine;

namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class TrollTrigger : MonoBehaviour
    {
        [SerializeField] private TrollTrap trap;
        [Tooltip("Use for floor launchers: approaching in the air does not activate them.")]
        [SerializeField] private bool requireGrounded;
        [SerializeField] private bool descendingOnly;
        [Tooltip("Optional actual landing surface, for traps that must wait for a footfall.")]
        [SerializeField] private Collider2D landingSurface;

        public TrollTrap Trap => trap;
        private void OnTriggerEnter2D(Collider2D other) => TryActivate(other);
        private void OnTriggerStay2D(Collider2D other) => TryActivate(other);
        private void TryActivate(Collider2D other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (trap == null || player == null || !player.IsReady) return;
            if (requireGrounded && !player.IsGrounded) return;
            if (descendingOnly && player.GetComponent<Rigidbody2D>().linearVelocity.y > 0.1f) return;
            if (landingSurface != null && !landingSurface.IsTouching(other)) return;
            trap.Activate(player);
        }
        private void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;
        private void OnDrawGizmosSelected()
        {
            BoxCollider2D area = GetComponent<BoxCollider2D>();
            if (area == null) return;
            Gizmos.color = new Color(1, 0.75f, 0.1f, 0.18f);
            Gizmos.DrawCube(area.bounds.center, area.bounds.size);
            Gizmos.color = new Color(1, 0.75f, 0.1f, 0.9f);
            Gizmos.DrawWireCube(area.bounds.center, area.bounds.size);
        }
    }
}
