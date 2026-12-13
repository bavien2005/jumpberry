using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class SaboteurDirector : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private SaboteurAmbush[] ambushes;
        [SerializeField] private SpriteAnimation animationPlayer;
        [SerializeField] private SpriteRenderer image;
        [SerializeField] private Sprite[] idle,attack,ouch;
        [SerializeField,Min(1)] private float zipSpeed=8;
        int pose=-1;float bob;
        public void Configure(PlayerController actor,SaboteurAmbush[] sections,SpriteAnimation animator,SpriteRenderer visual,Sprite[] grin,Sprite[] angry,Sprite[] hit)
        {player=actor;ambushes=sections;animationPlayer=animator;image=visual;idle=grin;attack=angry;ouch=hit;}
        void Update()
        {
            if(player==null||!player.IsReady)return;
            var selected=ambushes[ambushes.Length-1];bool allOpen=true;
            foreach(var a in ambushes)if(!a.Gate.Open){selected=a;allOpen=false;break;}
            int next=allOpen?2:selected.TargetCommitted?1:0;
            if(next!=pose){pose=next;animationPlayer.Play(pose==2?ouch:pose==1?attack:idle,true,pose==2?18:12);}
            bob+=Time.deltaTime;
            Vector3 destination=selected.BossAnchor.position;destination.y+=Mathf.Sin(bob*(allOpen?22:5))*(allOpen?.08f:.025f);
            transform.position=Vector3.MoveTowards(transform.position,destination,zipSpeed*Time.deltaTime);
            image.flipX=player.transform.position.x<transform.position.x;image.color=allOpen?new Color(1,.65f,.65f,1):Color.white;
        }
    }
}
