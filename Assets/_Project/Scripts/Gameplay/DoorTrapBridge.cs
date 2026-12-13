using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class DoorTrapBridge : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private RunawayDoorPuzzle puzzle;
        [SerializeField] private RunawayDoorAudio audio;
        [SerializeField] private Rigidbody2D hinge;
        [SerializeField] private SpriteRenderer warning;
        [SerializeField] private Vector2 triggerX;
        [SerializeField] private bool requireCapture;
        [SerializeField,Min(.18f)] private float warningSeconds=.25f;
        [SerializeField] private float fallSeconds=.24f,holdSeconds=2.2f,returnSeconds=.55f;
        int phase;float elapsed;
        public void Configure(PlayerController actor,RunawayDoorPuzzle owner,RunawayDoorAudio sounds,Rigidbody2D body,SpriteRenderer cue,Vector2 zone,bool finale)
        {player=actor;puzzle=owner;audio=sounds;hinge=body;warning=cue;triggerX=zone;requireCapture=finale;}
        void FixedUpdate()
        {
            if(player==null||!player.IsReady)return;
            float dt=Time.fixedDeltaTime;elapsed+=dt;
            if(phase==0)
            {
                if((!requireCapture||puzzle.Caught)&&player.transform.position.x>=triggerX.x&&player.transform.position.x<=triggerX.y&&player.transform.position.y<.9f)
                {phase=1;elapsed=0;audio.Play(DoorCue.BridgeCreak);warning.enabled=true;}
            }
            else if(phase==1)
            {
                hinge.MoveRotation(Mathf.Sin(elapsed*65)*2.0f);
                if(elapsed>=warningSeconds){phase=2;elapsed=0;audio.Play(DoorCue.BridgeFall);}
            }
            else if(phase==2)
            {hinge.MoveRotation(Mathf.Lerp(0,-78,Mathf.Clamp01(elapsed/fallSeconds)));if(elapsed>=fallSeconds){phase=3;elapsed=0;warning.enabled=false;}}
            else if(phase==3&&elapsed>=holdSeconds){phase=4;elapsed=0;}
            else if(phase==4){hinge.MoveRotation(Mathf.Lerp(-78,0,Mathf.Clamp01(elapsed/returnSeconds)));if(elapsed>=returnSeconds){hinge.MoveRotation(0);phase=5;}}
        }
    }
}
