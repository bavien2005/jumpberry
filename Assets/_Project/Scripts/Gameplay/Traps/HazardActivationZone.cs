using UnityEngine;

namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class HazardActivationZone : MonoBehaviour
    {
        [SerializeField] private GameplayHazard hazard;
        private bool activated;
        private void OnTriggerEnter2D(Collider2D other) => Activate(other);
        private void OnTriggerStay2D(Collider2D other) => Activate(other);
        private void Activate(Collider2D other)
        {
            if (activated || hazard == null) return;
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null || !player.IsReady) return;
            activated = true;
            hazard.SetCanFall(true);
        }
        private void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;
        private void OnDrawGizmosSelected()
        {
            BoxCollider2D box = GetComponent<BoxCollider2D>();
            Gizmos.color = new Color(1, 0.65f, 0.1f, 0.7f);
            Gizmos.DrawWireCube(box.bounds.center, box.bounds.size);
        }
    }
}
