using System.Collections.Generic;
using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class DelayedShadow : MonoBehaviour
    {
        struct Frame{public float Time;public Vector2 Point;public Sprite Sprite;public bool X,Y;}
        [SerializeField] private PlayerController player;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private SpriteRenderer image;
        [SerializeField] private Collider2D sensor;
        [SerializeField,Range(.5f,3)] private float delay=1.35f;
        readonly Queue<Frame> history=new Queue<Frame>();Frame previous;bool hasPrevious,hasRecorded;Vector2 lastRecorded;
        public bool Replaying{get;private set;}
        public void Configure(PlayerController actor,Rigidbody2D echoBody,SpriteRenderer visual,Collider2D trigger,float seconds)
        {player=actor;body=echoBody;image=visual;sensor=trigger;delay=seconds;}
        void Awake(){image.enabled=false;sensor.enabled=false;}
        void FixedUpdate()
        {
            if(player==null||!player.IsReady){Replaying=false;sensor.enabled=false;return;}
            var source=player.GetComponent<SpriteRenderer>();
            if(hasRecorded&&Vector2.Distance(player.transform.position,lastRecorded)>3)
            {history.Clear();hasPrevious=false;Replaying=false;image.enabled=false;sensor.enabled=false;}
            lastRecorded=player.transform.position;hasRecorded=true;
            float now=Time.fixedTime;
            history.Enqueue(new Frame{Time=now,Point=player.transform.position,Sprite=source.sprite,X=source.flipX,Y=source.flipY});
            float replay=now-delay;
            while(history.Count>0&&history.Peek().Time<=replay){previous=history.Dequeue();hasPrevious=true;}
            if(!hasPrevious)return;
            var point=previous.Point;
            if(history.Count>0){var next=history.Peek();point=Vector2.Lerp(point,next.Point,Mathf.InverseLerp(previous.Time,next.Time,replay));}
            if(!Replaying){body.position=point;transform.position=point;}else body.MovePosition(point);
            if(sensor is BoxCollider2D box)box.offset=new Vector2(0,previous.Y?.02f:-.02f);
            image.sprite=previous.Sprite;image.flipX=previous.X;image.flipY=previous.Y;
            image.enabled=sensor.enabled=Replaying=true;
        }
    }
}
