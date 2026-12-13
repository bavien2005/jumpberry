using UnityEngine;
namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class SaboteurGate : MonoBehaviour
    {
        [SerializeField,Min(1)] private int hitsRequired=1;
        [SerializeField] private BoxCollider2D blocker;
        [SerializeField] private GameObject[] intactBoards;
        [SerializeField] private GameObject debris,lockVisuals;
        [SerializeField] private SpriteRenderer[] locks;
        public int Hits{get;private set;}
        public int HitsRequired=>hitsRequired;
        public bool Open=>Hits>=hitsRequired;
        public BoxCollider2D Blocker=>blocker;
        public void Configure(BoxCollider2D solid,GameObject[] boards,GameObject broken,SpriteRenderer[] bolts,GameObject hardware,int health)
        {blocker=solid;intactBoards=boards;debris=broken;locks=bolts;lockVisuals=hardware;hitsRequired=Mathf.Max(1,health);}
        public void Hit(){if(!Open)RestoreHits(Hits+1);}
        public void RestoreHits(int value)
        {
            Hits=Mathf.Clamp(value,0,hitsRequired);blocker.enabled=!Open;if(lockVisuals!=null)lockVisuals.SetActive(!Open);
            for(int i=0;i<intactBoards.Length;i++)if(intactBoards[i]!=null)intactBoards[i].SetActive(!Open&&(Hits==0||i%2==0));
            for(int i=0;i<locks.Length;i++)if(locks[i]!=null)locks[i].color=i<Hits?new Color(.4f,1,.35f,1):new Color(1,.72f,.2f,1);
            if(debris!=null)debris.SetActive(Open);
        }
    }
}
