using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public sealed class Chapter3Treasure : MonoBehaviour
    {
        [SerializeField] private Chapter3Heist heist;
        public void Configure(Chapter3Heist route)=>heist=route;
        void OnTriggerEnter2D(Collider2D other)=>Enter(other);
        void OnTriggerStay2D(Collider2D other)=>Enter(other);
        void Enter(Collider2D other){var p=other.GetComponentInParent<PlayerController>();if(p!=null&&p.IsReady)heist.Take();}
    }
}
