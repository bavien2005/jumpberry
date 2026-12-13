using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class Chapter3Crusher : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Rigidbody2D head;
        [SerializeField] private Transform raised,lowered;
        [SerializeField] private GameObject warning;
        [SerializeField,Min(.35f)] private float warningSeconds=.65f;
        [SerializeField,Min(.1f)] private float dropSeconds=.22f,holdSeconds=.45f,returnSeconds=.6f;
        int state;float elapsed;
        public void Configure(PlayerController actor,Rigidbody2D body,Transform top,Transform bottom,GameObject cue,float delay)
        {player=actor;head=body;raised=top;lowered=bottom;warning=cue;warningSeconds=Mathf.Max(.35f,delay);}
        public void Arm(){if(state!=0||player==null||!player.IsReady)return;state=1;elapsed=0;if(warning!=null)warning.SetActive(true);}
        void FixedUpdate()
        {
            if(state==0||state==5||player==null||!player.IsReady)return;elapsed+=Time.fixedDeltaTime;
            if(state==1&&elapsed>=warningSeconds){state=2;elapsed=0;if(warning!=null)warning.SetActive(false);}
            if(state==2){head.MovePosition(Vector2.Lerp(raised.position,lowered.position,Mathf.Clamp01(elapsed/dropSeconds)));if(elapsed>=dropSeconds){state=3;elapsed=0;}}
            else if(state==3&&elapsed>=holdSeconds){state=4;elapsed=0;}
            else if(state==4){head.MovePosition(Vector2.Lerp(lowered.position,raised.position,Mathf.Clamp01(elapsed/returnSeconds)));if(elapsed>=returnSeconds)state=5;}
        }
    }
}
