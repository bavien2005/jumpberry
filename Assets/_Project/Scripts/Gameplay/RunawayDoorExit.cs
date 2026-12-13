using UnityEngine;
namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class RunawayDoorExit : MonoBehaviour
    {
        [SerializeField] private RunawayDoorPuzzle puzzle;
        public void Configure(RunawayDoorPuzzle owner)=>puzzle=owner;
        void OnTriggerEnter2D(Collider2D other)=>Enter(other);
        void OnTriggerStay2D(Collider2D other)=>Enter(other);
        void Enter(Collider2D other){var player=other.GetComponentInParent<PlayerController>();if(player!=null)puzzle.TryFinish(player);}
    }
}
