using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class SaboteurAmbush : MonoBehaviour
    {
        enum Phase{Waiting,Tracking,Committed,Dropping,Impact,Perch,LiftWarning,Retracting,Cooldown}
        [SerializeField] private PlayerController player;
        [Header("Editable trap audio")]
        [SerializeField] private SaboteurAudio soundEffects;
        public void ConfigureAudio(SaboteurAudio audio)=>soundEffects=audio;
        [SerializeField] private SaboteurGate gate;
        [SerializeField] private Rigidbody2D hammer;
        [SerializeField] private BoxCollider2D solid,damage;
        [SerializeField] private SpriteRenderer hammerArt,targetLight;
        [SerializeField] private GameObject marker,liftCue;
        [SerializeField] private Transform bossAnchor;
        [SerializeField] private Vector2 activationX,targetX;
        [SerializeField] private float raisedY=3.1f,impactY=.20f;
        [Header("Committed attack - target cannot move after red flash")]
        [SerializeField,Min(.2f)] private float trackingSeconds=.48f;
        [SerializeField,Min(.28f)] private float committedSeconds=.42f;
        [SerializeField,Min(.12f)] private float dropSeconds=.16f;
        [SerializeField,Min(.05f)] private float impactSeconds=.10f;
        [SerializeField,Min(.12f)] private float perchSeconds=.22f,liftWarningSeconds=.20f,retractSeconds=.22f;
        [SerializeField,Min(.1f)] private float cooldownSeconds=.55f;
        [Header("Follow-up aims at the new position")]
        [SerializeField,Range(1,3)] private int comboStrikes=1;
        [SerializeField,Min(.18f)] private float followTrackingSeconds=.24f;
        [SerializeField,Min(.28f)] private float followCommittedSeconds=.34f;
        [Header("Last lock retaliation")]
        [SerializeField] private Chapter3Projectile rebound;
        [SerializeField] private GameObject reboundWarning;
        [SerializeField,Min(.28f)] private float reboundWarningSeconds=.32f;
        readonly SaboteurStrikePlan plan=new SaboteurStrikePlan();
        Rigidbody2D playerBody;Phase phase;float elapsed;int remainingCombo;bool followup,wavePending;
        float waveElapsed,waveX;Vector2 waveDirection;
        public SaboteurGate Gate=>gate;
        public Transform BossAnchor=>bossAnchor;
        public bool TargetCommitted=>phase==Phase.Committed||phase==Phase.Dropping;
        public bool Raising=>phase==Phase.LiftWarning||phase==Phase.Retracting;
        public Vector2 Zone=>activationX;
        public float CommittedSeconds=>committedSeconds;
        public float FollowCommittedSeconds=>followCommittedSeconds;
        public void Configure(PlayerController actor,SaboteurGate barrier,Rigidbody2D head,BoxCollider2D collision,BoxCollider2D hurt,SpriteRenderer metal,GameObject reticle,SpriteRenderer light,GameObject lift,Transform stand,Vector2 zone,Vector2 aimLimits,int strikes,float tracking,float locked,Chapter3Projectile wave,GameObject waveCue)
        {player=actor;gate=barrier;hammer=head;solid=collision;damage=hurt;hammerArt=metal;marker=reticle;targetLight=light;liftCue=lift;bossAnchor=stand;activationX=zone;targetX=aimLimits;comboStrikes=strikes;trackingSeconds=tracking;committedSeconds=locked;rebound=wave;reboundWarning=waveCue;}
        void Awake()
        {playerBody=player.GetComponent<Rigidbody2D>();damage.enabled=solid.enabled=false;marker.SetActive(false);liftCue.SetActive(false);if(reboundWarning!=null)reboundWarning.SetActive(false);}
        void FixedUpdate()
        {
            if(player==null||!player.IsAlive){HideWarnings();damage.enabled=false;return;}
            if(!player.IsReady)return;
            float dt=Time.fixedDeltaTime;UpdateRebound(dt);elapsed+=dt;
            switch(phase)
            {
                case Phase.Waiting:
                    if(!gate.Open&&player.transform.position.x>=activationX.x&&player.transform.position.x<=activationX.y)
                    {remainingCombo=comboStrikes-1;BeginTracking(false);}
                    break;
                case Phase.Tracking:
                    float x=SaboteurAim.LandingX(player.transform.position,playerBody.linearVelocity,Physics2D.gravity.y*playerBody.gravityScale,.14f,.70f);
                    plan.Track(x,targetX);marker.transform.position=new Vector2(plan.X,.025f);hammer.position=new Vector2(plan.X,raisedY);
                    if(elapsed>=(followup?followTrackingSeconds:trackingSeconds))
                    {plan.Commit();phase=Phase.Committed;elapsed=0;targetLight.color=new Color(1,.12f,.12f,.85f);soundEffects?.Play(SaboteurCue.Locked);}
                    break;
                case Phase.Committed:
                    if(elapsed>=(followup?followCommittedSeconds:committedSeconds))
                    {phase=Phase.Dropping;elapsed=0;damage.enabled=solid.enabled=true;soundEffects?.Play(SaboteurCue.Drop);}
                    break;
                case Phase.Dropping:
                    hammer.MovePosition(new Vector2(plan.X,Mathf.Lerp(raisedY,impactY,Mathf.Clamp01(elapsed/dropSeconds))));
                    if(elapsed>=dropSeconds){Impact();phase=Phase.Impact;elapsed=0;}
                    break;
                case Phase.Impact:
                    if(elapsed>=impactSeconds){phase=Phase.Perch;elapsed=0;damage.enabled=false;marker.SetActive(false);}
                    break;
                case Phase.Perch:
                    if(elapsed>=perchSeconds){phase=Phase.LiftWarning;elapsed=0;liftCue.SetActive(true);soundEffects?.Play(SaboteurCue.LiftWarning);}
                    break;
                case Phase.LiftWarning:
                    hammerArt.color=Mathf.FloorToInt(elapsed*20)%2==0?new Color(1,.28f,.22f,1):Color.white;
                    if(elapsed>=liftWarningSeconds){phase=Phase.Retracting;elapsed=0;damage.enabled=true;liftCue.SetActive(false);hammerArt.color=Color.white;soundEffects?.Play(SaboteurCue.Lift);}
                    break;
                case Phase.Retracting:
                    hammer.MovePosition(new Vector2(plan.X,Mathf.Lerp(impactY,raisedY,Mathf.Clamp01(elapsed/retractSeconds))));
                    if(elapsed>=retractSeconds)
                    {
                        damage.enabled=solid.enabled=false;
                        if(remainingCombo>0&&!gate.Open){remainingCombo--;BeginTracking(true);}
                        else{phase=Phase.Cooldown;elapsed=0;}
                    }
                    break;
                case Phase.Cooldown:
                    if(elapsed>=cooldownSeconds){phase=Phase.Waiting;elapsed=0;}
                    break;
            }
        }
        void BeginTracking(bool second)
        {
            followup=second;plan.Reset();phase=Phase.Tracking;elapsed=0;
            plan.Track(player.transform.position.x,targetX);marker.transform.position=new Vector2(plan.X,.025f);marker.SetActive(true);
            targetLight.color=new Color(1,.78f,.15f,.7f);damage.enabled=solid.enabled=false;soundEffects?.Play(SaboteurCue.Tracking);
        }
        void Impact()
        {
            hammer.MovePosition(new Vector2(plan.X,impactY));soundEffects?.Play(SaboteurCue.Impact);
            var bounds=gate.Blocker.bounds;
            if(!gate.Open&&Mathf.Abs(plan.X-bounds.center.x)<=bounds.extents.x+solid.size.x*.5f+.015f)
            {
                gate.Hit();soundEffects?.Play(gate.Open?SaboteurCue.GateBreak:SaboteurCue.GateCrack);
                if(gate.Open&&rebound!=null)
                {
                    wavePending=true;waveElapsed=0;waveX=plan.X;soundEffects?.Play(SaboteurCue.ReboundWarning);
                    waveDirection=player.transform.position.x<plan.X?Vector2.left:Vector2.right;
                    if(reboundWarning!=null){reboundWarning.transform.position=new Vector2(waveX+waveDirection.x*2.3f,.13f);reboundWarning.SetActive(true);}
                }
            }
        }
        void UpdateRebound(float dt)
        {
            if(!wavePending)return;waveElapsed+=dt;if(waveElapsed<reboundWarningSeconds)return;
            wavePending=false;if(reboundWarning!=null)reboundWarning.SetActive(false);soundEffects?.Play(SaboteurCue.ReboundShot);
            rebound.Launch(new Vector2(waveX+waveDirection.x*.62f,.13f),waveDirection,3.4f,6.5f,PixelAdventure.Monetization.JumpberryRunTelemetry.HazardId(transform)+"/retaliation");
        }
        void HideWarnings(){if(marker!=null)marker.SetActive(false);if(liftCue!=null)liftCue.SetActive(false);if(reboundWarning!=null)reboundWarning.SetActive(false);}
        void OnDisable(){soundEffects?.StopAll();if(marker!=null)HideWarnings();if(damage!=null)damage.enabled=false;if(rebound!=null)rebound.Despawn();}
    }
}
