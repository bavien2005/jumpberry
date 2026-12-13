using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class GravityLevelGoal : MonoBehaviour
    {
        [SerializeField] private GameplayLevel level;
        [SerializeField] private Chapter3Heist heist;
        public void Configure(GameplayLevel current)=>level=current;
        public void RequireTreasure(Chapter3Heist route)=>heist=route;
        private void OnTriggerEnter2D(Collider2D other)=>Enter(other);
        private void OnTriggerStay2D(Collider2D other)=>Enter(other);
        private void Enter(Collider2D other)
        {var p=other.GetComponentInParent<PlayerController>();if(p!=null&&p.IsReady&&!p.IsGravityInverted&&level!=null&&(heist==null||heist.HasTreasure))level.ReachExit();}
    }
}
