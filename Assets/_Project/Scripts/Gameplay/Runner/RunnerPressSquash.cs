using UnityEngine;
using PixelAdventure.Monetization;
namespace PixelAdventure.Gameplay
{
    public sealed class RunnerPressSquash : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Vector2 squashScale = new Vector2(1.35f,.35f);
        private void OnTriggerEnter2D(Collider2D other) { Hit(other); }
        private void OnTriggerStay2D(Collider2D other) { Hit(other); }
        private void Hit(Collider2D other)
        {
            if(player==null||!player.IsReady||other.GetComponentInParent<PlayerController>()!=player)return;
            if (!player.TryDieFrom(JumpberryRunTelemetry.HazardId(transform))) return;
            Vector3 scale=player.transform.localScale;
            player.transform.localScale=new Vector3(scale.x*squashScale.x,scale.y*squashScale.y,scale.z);
        }
    }
}
