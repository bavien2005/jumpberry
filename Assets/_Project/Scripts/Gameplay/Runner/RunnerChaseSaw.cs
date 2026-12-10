using UnityEngine;

namespace PixelAdventure.Gameplay
{
    // A single forward chase, then retract; no extra return pass or attempt-dependent changes.
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class RunnerChaseSaw : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Rigidbody2D movingBody;
        [SerializeField] private Collider2D danger;
        [SerializeField] private Transform triggerLine, destination, retractPoint, blade;
        [SerializeField, Min(.05f)] private float chaseSeconds = .72f;
        [SerializeField, Min(.05f)] private float retractSeconds = .18f;
        [SerializeField] private GameObject reaction;
        private Vector2 start;
        private float elapsed;
        private int phase;
        public bool HasTriggered => phase > 0;
        private void Awake()
        {
            start=movingBody.position;
            if(reaction!=null)reaction.SetActive(false);
            // Hidden and harmless until the player lands beyond the trapdoor.
            danger.enabled=false;
            if(blade!=null)blade.gameObject.SetActive(false);
        }
        private void FixedUpdate()
        {
            if(!player.IsReady)return;
            if(phase==0)
            {
                if(player.transform.position.x<triggerLine.position.x)return;
                phase=1;danger.enabled=true;
                if(blade!=null)blade.gameObject.SetActive(true);
                if(reaction!=null)reaction.SetActive(true);
            }
            elapsed+=Time.fixedDeltaTime;
            if(blade!=null)blade.Rotate(0,0,-650*Time.fixedDeltaTime);
            if(phase==1)
            {
                movingBody.MovePosition(Vector2.Lerp(start,destination.position,elapsed/chaseSeconds));
                if(elapsed>=chaseSeconds){phase=2;elapsed=0;danger.enabled=false;}
            }
            else if(phase==2)
            {
                movingBody.MovePosition(Vector2.Lerp(destination.position,retractPoint.position,elapsed/retractSeconds));
                if(elapsed>=retractSeconds){phase=3;movingBody.linearVelocity=Vector2.zero;}
            }
        }
        private void OnDrawGizmosSelected()
        {
            Gizmos.color=Color.yellow;
            if(destination!=null)Gizmos.DrawLine(transform.position,destination.position);
            if(triggerLine!=null)Gizmos.DrawLine(triggerLine.position+Vector3.down*.3f,triggerLine.position+Vector3.up);
        }
    }
}
