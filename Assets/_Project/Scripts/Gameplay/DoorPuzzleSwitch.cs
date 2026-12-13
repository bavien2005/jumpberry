using UnityEngine;
namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class DoorPuzzleSwitch : MonoBehaviour
    {
        [SerializeField] private RunawayDoorPuzzle puzzle;
        [SerializeField] private DoorPuzzleAction action;
        [SerializeField] private Transform cap;
        [SerializeField] private SpriteRenderer lamp;
        Vector3 rest;bool pressed;
        public void Configure(RunawayDoorPuzzle owner,DoorPuzzleAction kind,Transform button,SpriteRenderer light){puzzle=owner;action=kind;cap=button;lamp=light;}
        void Awake(){rest=cap.localPosition;}
        void Update()
        {
            bool latched=action==DoorPuzzleAction.CloseShutter?puzzle.ShutterClosed:action==DoorPuzzleAction.ReleaseBait&&puzzle.BaitReady;
            cap.localPosition=rest+Vector3.down*(pressed||latched?.035f:0);
            if(lamp!=null)lamp.color=latched?new Color(.4f,1,.3f,1):action==DoorPuzzleAction.DropCage?(puzzle.CaptureReady?new Color(.4f,1,.3f,1):new Color(1,.3f,.2f,1)):new Color(1,.78f,.28f,1);
        }
        void OnTriggerEnter2D(Collider2D other)=>Enter(other);
        void OnTriggerStay2D(Collider2D other)=>Enter(other);
        void Enter(Collider2D other)
        {
            var player=other.GetComponentInParent<PlayerController>();if(pressed||player==null||!player.IsReady||Time.timeScale==0)return;
            pressed=true;puzzle.Activate(action);
        }
        void OnTriggerExit2D(Collider2D other){if(other.GetComponentInParent<PlayerController>()!=null)pressed=false;}
    }
}
