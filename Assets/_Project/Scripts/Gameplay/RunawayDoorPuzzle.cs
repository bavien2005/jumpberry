using System;
using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class RunawayDoorPuzzle : MonoBehaviour
    {
        [Serializable] public sealed class SavedState{public int flags;public float doorX,cageX;}
        enum CagePhase{Idle,Warning,Falling,Missed,Rising,CaughtPause,Dragging,Docked}
        [SerializeField] private PlayerController player;
        [SerializeField] private GameplayLevel level;
        [SerializeField] private Rigidbody2D door;
        [SerializeField] private Transform doorVisual;
        [SerializeField] private Transform[] feet,cageFeet;
        [SerializeField] private GameObject grin,scared,surprise;
        [SerializeField] private SpriteRenderer[] eyes,dust,circuitLights;
        [SerializeField] private Transform cage;
        [SerializeField] private SpriteRenderer cageWarning;
        [SerializeField] private GameObject shutter,bait;
        [SerializeField] private RunawayDoorAudio audio;
        [Header("Puzzle positions")]
        [SerializeField] private float startX=4.8f,cageStationX=23.2f,dockX=29.7f,closedBoundary=30.2f,hideoutX=32.8f;
        [SerializeField] private float raisedCageY=2.5f,standingY=.4f;
        [Header("Readable reaction windows")]
        [SerializeField,Min(.2f)] private float frightDistance=1.65f,fleeSpeed=2.85f,baitSpeed=1.25f,captureTolerance=.46f;
        [SerializeField] private float cageWarningSeconds=.24f,cageFallSeconds=.25f,baitPatience=1.8f,dragSpeed=1.35f;
        DoorPuzzleFlags flags;CagePhase phase;float elapsed,cageX,hideTimer,fleeTimer,fleeDirection,tauntTimer,alertTimer,baitTimer,footTimer,soundCooldown,decoyCooldown;
        bool firstFled,retreating,moving,finished;Vector2 burstOrigin;float burstTimer;Vector3[] footRest,cageFootRest;Collider2D doorSensor;
        public bool ShutterClosed=>RunawayDoorRules.Has(flags,DoorPuzzleFlags.Shutter);
        public bool BaitReady=>RunawayDoorRules.Has(flags,DoorPuzzleFlags.Bait);
        public bool Caught=>RunawayDoorRules.Has(flags,DoorPuzzleFlags.Caught);
        public bool Docked=>RunawayDoorRules.Has(flags,DoorPuzzleFlags.Docked);
        public bool CaptureReady=>phase==CagePhase.Idle&&RunawayDoorRules.CanCapture(flags,door.position.x,cageStationX,captureTolerance);
        public void Configure(PlayerController actor,GameplayLevel game,Rigidbody2D body,Transform art,Transform[] legs,Transform[] cagedLegs,GameObject happy,GameObject shocked,GameObject alert,SpriteRenderer[] pupils,SpriteRenderer[] puffs,SpriteRenderer[] indicators,Transform net,SpriteRenderer shadow,GameObject stop,GameObject lure,RunawayDoorAudio sounds)
        {player=actor;level=game;door=body;doorVisual=art;feet=legs;cageFeet=cagedLegs;grin=happy;scared=shocked;surprise=alert;eyes=pupils;dust=puffs;circuitLights=indicators;cage=net;cageWarning=shadow;shutter=stop;bait=lure;audio=sounds;}
        void Awake()
        {
            doorSensor=door.GetComponent<Collider2D>();footRest=new Vector3[feet.Length];cageFootRest=new Vector3[cageFeet.Length];
            for(int i=0;i<feet.Length;i++)footRest[i]=feet[i].localPosition;
            for(int i=0;i<cageFeet.Length;i++)cageFootRest[i]=cageFeet[i].localPosition;
            cageX=cageStationX;ApplyFlags();
        }
        public bool Activate(DoorPuzzleAction action)
        {
            if(player==null||!player.IsReady||Time.timeScale==0||finished)return false;
            switch(action)
            {
                case DoorPuzzleAction.CloseShutter:
                    if(ShutterClosed)return false;flags|=DoorPuzzleFlags.Shutter;audio.Play(DoorCue.Lever);Burst(new Vector2(closedBoundary,.25f));
                    if(!Caught&&door.position.x>closedBoundary)Hideout();ApplyFlags();return true;
                case DoorPuzzleAction.ReleaseBait:
                    if(BaitReady)return false;flags|=DoorPuzzleFlags.Bait;audio.Play(DoorCue.Lever);ApplyFlags();Burst(new Vector2(cageStationX,.3f));return true;
                case DoorPuzzleAction.DropCage:return DropCage();
                case DoorPuzzleAction.DecoyBell:
                    if(decoyCooldown>0)return false;decoyCooldown=1.1f;tauntTimer=.65f;audio.Play(DoorCue.Decoy);Burst(door.position);DropCage();return true;
            }
            return false;
        }
        bool DropCage()
        {
            if(phase!=CagePhase.Idle||Caught)return false;
            phase=CagePhase.Warning;elapsed=0;cageWarning.enabled=true;audio.Play(DoorCue.CageWarning);return true;
        }
        void FixedUpdate()
        {
            if(player==null||!player.IsReady)return;
            float dt=Time.fixedDeltaTime;alertTimer=Mathf.Max(0,alertTimer-dt);tauntTimer=Mathf.Max(0,tauntTimer-dt);soundCooldown=Mathf.Max(0,soundCooldown-dt);decoyCooldown=Mathf.Max(0,decoyCooldown-dt);
            if(!Caught)MoveFreeDoor(dt);MoveCage(dt);DrawMotion(dt);
        }
        void MoveFreeDoor(float dt)
        {
            moving=false;
            if(hideTimer>0)
            {
                hideTimer-=dt;
                if(hideTimer<=0){door.position=new Vector2(29.4f,standingY);doorVisual.gameObject.SetActive(true);doorSensor.enabled=true;Burst(door.position);alertTimer=.35f;}
                return;
            }
            float x=door.position.x;float playerX=player.transform.position.x;
            bool near=Mathf.Abs(playerX-x)<frightDistance&&player.transform.position.y<1.15f;
            if(!firstFled&&!near)return;
            if(!firstFled){firstFled=true;Startle();}
            float velocity=0;
            if(x<9.4f)velocity=fleeSpeed;
            else if(retreating)
            {
                float target=cageStationX-2.35f;
                velocity=Mathf.Abs(x-target)>.05f?Mathf.Sign(target-x)*fleeSpeed:0;
                if(velocity==0){retreating=false;baitTimer=0;}
            }
            else
            {
                if(near)
                {
                    if(fleeTimer<=0)Startle();fleeDirection=x>=playerX?1:-1;fleeTimer=.22f;baitTimer=0;
                    if(fleeDirection<0&&ShutterClosed&&BaitReady&&x>cageStationX+.6f)flags|=DoorPuzzleFlags.Herded;
                }
                else fleeTimer=Mathf.Max(0,fleeTimer-dt);
                if(fleeTimer>0)velocity=fleeDirection*fleeSpeed;
                else if(RunawayDoorRules.Has(flags,RunawayDoorRules.Armed))
                {
                    float dx=cageStationX-x;
                    if(Mathf.Abs(dx)>.035f)velocity=Mathf.Sign(dx)*baitSpeed;
                    else{baitTimer+=dt;if(baitTimer>=baitPatience){retreating=true;baitTimer=0;tauntTimer=.6f;audio.Play(DoorCue.Tease);}}
                }
            }
            float next=x+velocity*dt;
            if(x>=9.4f)next=Mathf.Max(9.4f,next);
            if(ShutterClosed&&next>closedBoundary)
            {
                next=closedBoundary;
                if(velocity>0&&soundCooldown<=0){audio.Play(DoorCue.Bump);soundCooldown=.8f;tauntTimer=.4f;Burst(new Vector2(closedBoundary,.3f));}
            }
            if(!ShutterClosed&&next>=hideoutX){Hideout();return;}
            if(RunawayDoorRules.Has(flags,RunawayDoorRules.Armed)&&fleeTimer<=0&&!retreating&&Mathf.Abs(next-cageStationX)<.035f)next=cageStationX;
            moving=Mathf.Abs(next-x)>.0005f;float hop=Hop(next,6.72f,8.65f,.72f);
            door.MovePosition(new Vector2(next,standingY+hop));
            if(moving){footTimer-=dt;if(footTimer<=0){audio.Play(DoorCue.Step);footTimer=velocity>2?.14f:.23f;}}
        }
        void Startle(){alertTimer=.35f;if(soundCooldown<=0){audio.Play(DoorCue.Startle);soundCooldown=.85f;}Burst(door.position);}
        void Hideout()
        {
            hideTimer=.8f;fleeTimer=0;Burst(door.position);doorVisual.gameObject.SetActive(false);if(doorSensor!=null)doorSensor.enabled=false;audio.Play(DoorCue.Tease);
        }
        void MoveCage(float dt)
        {
            elapsed+=dt;
            if(phase==CagePhase.Warning)
            {
                cageWarning.color=new Color(1,.3f,.16f,.18f+.18f*Mathf.Abs(Mathf.Sin(elapsed*20)));
                if(elapsed>=cageWarningSeconds){phase=CagePhase.Falling;elapsed=0;audio.Play(DoorCue.CageFall);}
            }
            else if(phase==CagePhase.Falling)
            {
                float y=Mathf.Lerp(raisedCageY,0,Mathf.Clamp01(elapsed/cageFallSeconds));cage.position=new Vector2(cageStationX,y);
                if(elapsed>=cageFallSeconds)
                {
                    cage.position=new Vector2(cageStationX,0);cageWarning.enabled=false;Burst(new Vector2(cageStationX,.2f));
                    if(hideTimer<=0&&RunawayDoorRules.CanCapture(flags,door.position.x,cageStationX,captureTolerance))
                    {flags|=DoorPuzzleFlags.Caught;phase=CagePhase.CaughtPause;cageX=cageStationX;door.position=new Vector2(cageX,standingY);audio.Play(DoorCue.Caught);ApplyFlags();}
                    else{phase=CagePhase.Missed;tauntTimer=.7f;if(RunawayDoorRules.Has(flags,RunawayDoorRules.Armed))retreating=true;audio.Play(DoorCue.Miss);}
                    elapsed=0;
                }
            }
            else if(phase==CagePhase.Missed&&elapsed>=.65f){phase=CagePhase.Rising;elapsed=0;}
            else if(phase==CagePhase.Rising)
            {cage.position=new Vector2(cageStationX,Mathf.Lerp(0,raisedCageY,Mathf.Clamp01(elapsed/.65f)));if(elapsed>=.65f){phase=CagePhase.Idle;elapsed=0;}}
            else if(phase==CagePhase.CaughtPause&&elapsed>=.7f){phase=CagePhase.Dragging;elapsed=0;audio.Play(DoorCue.Startle);alertTimer=.4f;}
            else if(phase==CagePhase.Dragging)
            {
                cageX=Mathf.MoveTowards(cageX,dockX,dragSpeed*dt);float hop=Hop(cageX,26.45f,28.25f,.68f);cage.position=new Vector2(cageX,hop);door.MovePosition(new Vector2(cageX,standingY+hop));moving=true;
                footTimer-=dt;if(footTimer<=0){audio.Play(DoorCue.Drag);footTimer=.33f;}
                if(Mathf.Abs(cageX-dockX)<.001f){flags|=DoorPuzzleFlags.Docked;phase=CagePhase.Docked;moving=false;audio.Play(DoorCue.Unlock);Burst(door.position);ApplyFlags();}
            }
            else if(Caught){moving=false;door.MovePosition(new Vector2(cageX,standingY));}
        }
        void ApplyFlags()
        {
            shutter.SetActive(ShutterClosed);bait.SetActive(BaitReady&&!Caught);
            if(circuitLights.Length>0)circuitLights[0].color=ShutterClosed?new Color(.4f,1,.3f,1):new Color(1,.25f,.15f,1);
            if(circuitLights.Length>1)circuitLights[1].color=BaitReady?new Color(.4f,1,.3f,1):new Color(1,.25f,.15f,1);
            foreach(var foot in cageFeet)foot.gameObject.SetActive(Caught);
        }
        void DrawMotion(float dt)
        {
            float wave=Mathf.Sin(Time.time*24);doorVisual.localRotation=Quaternion.Euler(0,0,moving?wave*3:tauntTimer>0?Mathf.Sin(Time.time*32)*6:0);
            for(int i=0;i<feet.Length;i++){float v=moving?Mathf.Sin(Time.time*27+i*Mathf.PI):0;feet[i].localPosition=footRest[i]+Vector3.up*Mathf.Max(0,v)*.055f;feet[i].localRotation=Quaternion.Euler(0,0,v*28);}
            for(int i=0;i<cageFeet.Length;i++){float v=moving?Mathf.Sin(Time.time*24+i*Mathf.PI):0;cageFeet[i].localPosition=cageFootRest[i]+Vector3.up*Mathf.Max(0,v)*.06f;cageFeet[i].localRotation=Quaternion.Euler(0,0,Docked?(i==0?-45:45):v*26);}
            grin.SetActive(!Caught);scared.SetActive(Caught);surprise.SetActive(alertTimer>0);
            foreach(var eye in eyes)eye.color=Caught?new Color(1,.9f,.7f,1):tauntTimer>0?new Color(.8f,1,.7f,1):Color.white;
            burstTimer=Mathf.Max(0,burstTimer-dt);
            for(int i=0;i<dust.Length;i++)
            {
                bool visible=burstTimer>0;dust[i].enabled=visible;
                if(visible){float t=1-burstTimer/.4f;float a=i*Mathf.PI*2/dust.Length;dust[i].transform.position=burstOrigin+new Vector2(Mathf.Cos(a)*t*.4f,Mathf.Abs(Mathf.Sin(a))*.3f*t);dust[i].color=new Color(1,.85f,.6f,(1-t)*.75f);}
            }
        }
        static float Hop(float x,float left,float right,float height)=>x>left&&x<right?Mathf.Sin((x-left)/(right-left)*Mathf.PI)*height:0;
        void Burst(Vector2 point){burstOrigin=point;burstTimer=.4f;}
        public bool TryFinish(PlayerController actor)
        {
            if(finished||!Docked||actor!=player||!actor.IsReady||!actor.IsGrounded||Mathf.Abs(actor.transform.position.y-standingY)>.45f)return false;
            finished=true;level.ReachExit();return true;
        }
        public SavedState CaptureState()=>new SavedState{flags=(int)flags,doorX=door.position.x,cageX=cageX};
        public void RestoreState(SavedState saved)
        {
            if(saved==null)return;flags=(DoorPuzzleFlags)(saved.flags&31);firstFled=saved.doorX>startX+.5f||flags!=0;hideTimer=0;retreating=false;fleeTimer=0;baitTimer=0;elapsed=0;finished=false;
            cageX=Mathf.Clamp(saved.cageX,cageStationX,dockX);doorVisual.gameObject.SetActive(true);doorSensor.enabled=true;cageWarning.enabled=false;
            if(Caught){phase=Docked?CagePhase.Docked:CagePhase.Dragging;cage.position=new Vector2(cageX,0);door.position=new Vector2(cageX,standingY);}
            else{phase=CagePhase.Idle;cage.position=new Vector2(cageStationX,raisedCageY);door.position=new Vector2(Mathf.Clamp(saved.doorX,startX,hideoutX),standingY);}
            ApplyFlags();
        }
    }
}
