using UnityEngine;
using PixelAdventure.Monetization;
namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D),typeof(CircleCollider2D))]
    public sealed class Chapter3Projectile : MonoBehaviour
    {
        [SerializeField,Min(.01f)] private float radius=.045f;
        Rigidbody2D body;Collider2D own;Vector2 direction;float speed,remaining;string source;
        readonly RaycastHit2D[] hits=new RaycastHit2D[24];
        public bool Flying{get;private set;}
        void Awake(){body=GetComponent<Rigidbody2D>();own=GetComponent<Collider2D>();}
        public void Launch(Vector2 point,Vector2 heading,float velocity,float distance,string id)
        {
            gameObject.SetActive(true);if(body==null)Awake();
            body.position=point;transform.position=point;direction=heading.normalized;speed=velocity;remaining=distance;source=id;Flying=true;
        }
        void FixedUpdate()
        {
            if(!Flying)return;
            float distance=Mathf.Min(remaining,speed*Time.fixedDeltaTime);
            var filter=ContactFilter2D.noFilter;filter.useTriggers=true;
            int n=Physics2D.CircleCast(body.position,radius,direction,filter,hits,distance);
            // Process nearest contacts first so authored solid cover really blocks a shot.
            for(int a=0;a<n;a++)for(int b=a+1;b<n;b++)if(hits[b].distance<hits[a].distance){var h=hits[a];hits[a]=hits[b];hits[b]=h;}
            for(int i=0;i<n;i++)
            {
                var c=hits[i].collider;if(c==null||c==own||c.gameObject.scene!=gameObject.scene||c.GetComponentInParent<DelayedShadow>()!=null)continue;
                var player=c.GetComponentInParent<PlayerController>();
                if(player!=null){player.DieFrom(source);Despawn();return;}
                if(!c.isTrigger){Despawn();return;}
            }
            body.MovePosition(body.position+direction*distance);remaining-=distance;if(remaining<=0)Despawn();
        }
        void OnTriggerEnter2D(Collider2D other)
        {
            if(!Flying)return;var player=other.GetComponentInParent<PlayerController>();
            if(player!=null){player.DieFrom(source);Despawn();}
        }
        public void Despawn(){Flying=false;gameObject.SetActive(false);}
        void OnDisable(){Flying=false;}
    }
}
