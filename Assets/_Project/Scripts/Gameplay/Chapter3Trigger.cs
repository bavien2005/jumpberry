using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class Chapter3Trigger : MonoBehaviour
    {
        [SerializeField] private Chapter3Turret turret;
        [SerializeField] private Chapter3Crusher crusher;
        [SerializeField] private Chapter3Heist requireHeist;
        bool fired;
        public void Configure(Chapter3Turret gun,Chapter3Crusher press,Chapter3Heist heist=null){turret=gun;crusher=press;requireHeist=heist;}
        void OnTriggerEnter2D(Collider2D other)=>Enter(other);
        void OnTriggerStay2D(Collider2D other)=>Enter(other);
        void Enter(Collider2D other)
        {
            var p=other.GetComponentInParent<PlayerController>();
            if(fired||p==null||!p.IsReady||(requireHeist!=null&&!requireHeist.HasTreasure))return;
            fired=true;turret?.Arm();crusher?.Arm();
        }
    }
}
