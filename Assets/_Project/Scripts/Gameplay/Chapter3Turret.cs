using PixelAdventure.Audio;
using PixelAdventure.Monetization;
using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class Chapter3Turret : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform[] muzzles;
        [SerializeField] private Chapter3Projectile[] projectiles;
        [SerializeField] private GameObject warning;
        [SerializeField] private Vector2 direction=Vector2.left;
        [SerializeField] private bool automatic=true;
        [SerializeField] private Vector2 activationX;
        [SerializeField,Min(.35f)] private float warningSeconds=.65f;
        [SerializeField,Min(.1f)] private float betweenShots=.40f;
        [SerializeField,Min(1)] private int shots=3;
        [SerializeField,Min(.5f)] private float projectileSpeed=4.5f,range=7;
        bool armed,spent;int shot;float timer;
        public float WarningSeconds=>warningSeconds;
        public void Configure(PlayerController actor,Transform[] points,Chapter3Projectile[] pool,GameObject beam,Vector2 heading,Vector2 zone,bool auto,int count,float warningTime)
        {player=actor;muzzles=points;projectiles=pool;warning=beam;direction=heading;activationX=zone;automatic=auto;shots=count;warningSeconds=Mathf.Max(.35f,warningTime);}
        void OnEnable(){armed=spent=false;shot=0;timer=0;if(warning!=null)warning.SetActive(false);}
        public void Arm()
        {
            if(!isActiveAndEnabled||armed||spent||player==null||!player.IsReady)return;
            armed=true;timer=warningSeconds;ShowWarning();AudioManager.Instance?.TryPlaySound("ButtonLocked",.18f);
        }
        void ShowWarning()
        {if(warning==null)return;var p=muzzles[shot%muzzles.Length].position;warning.transform.position=p+(Vector3)(direction.normalized*range*.5f);warning.SetActive(true);}
        void Update()
        {
            if(player==null||!player.IsAlive){if(warning!=null)warning.SetActive(false);return;}
            if(!player.IsReady||Time.timeScale==0)return;
            if(!armed&&!spent&&automatic&&player.transform.position.x>=activationX.x&&player.transform.position.x<=activationX.y)Arm();
            if(!armed)return;timer-=Time.deltaTime;
            if(timer>0)return;
            if(warning!=null&&warning.activeSelf)
            {
                warning.SetActive(false);var slot=System.Array.Find(projectiles,p=>p!=null&&!p.Flying);
                if(slot!=null)slot.Launch(muzzles[shot%muzzles.Length].position,direction,projectileSpeed,range,JumpberryRunTelemetry.HazardId(transform));
                shot++;if(shot>=shots){armed=false;spent=true;}else timer=betweenShots;
            }
            else{timer=warningSeconds;ShowWarning();}
        }
        void OnDisable(){if(warning!=null)warning.SetActive(false);if(projectiles!=null)foreach(var p in projectiles)if(p!=null)p.Despawn();}
    }
}
