using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class Chapter3EchoSwitch : MonoBehaviour
    {
        [SerializeField] private GameObject[] enableObjects,disableObjects;
        [SerializeField] private Chapter3Turret turret;
        [SerializeField] private Chapter3Crusher crusher;
        [SerializeField] private Chapter3Heist requireHeist;
        [SerializeField] private SpriteRenderer lamp;
        bool latched;
        public bool Latched=>latched;
        public void RestoreLatched()
        {
            latched=true;
            if(enableObjects!=null)foreach(var go in enableObjects)if(go!=null)go.SetActive(true);
            if(disableObjects!=null)foreach(var go in disableObjects)if(go!=null)go.SetActive(false);
            if(lamp!=null)lamp.color=new Color(.5f,1,.2f,1);
        }
        public void Configure(GameObject[] on,GameObject[] off,Chapter3Turret gun,Chapter3Crusher press,Chapter3Heist heist,SpriteRenderer light)
        {enableObjects=on;disableObjects=off;turret=gun;crusher=press;requireHeist=heist;lamp=light;}
        void OnTriggerEnter2D(Collider2D other)=>Enter(other);
        void OnTriggerStay2D(Collider2D other)=>Enter(other);
        void Enter(Collider2D other)
        {
            var echo=other.GetComponentInParent<DelayedShadow>();
            if(latched||echo==null||!echo.Replaying||(requireHeist!=null&&!requireHeist.HasTreasure))return;
            RestoreLatched();turret?.Arm();crusher?.Arm();
        }
    }
}
