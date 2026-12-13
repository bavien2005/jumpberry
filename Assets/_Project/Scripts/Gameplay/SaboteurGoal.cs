using UnityEngine;
namespace PixelAdventure.Gameplay
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class SaboteurGoal : MonoBehaviour
    {
        [SerializeField] private GameplayLevel level;
        [SerializeField] private SaboteurGate[] gates;
        [SerializeField] private SpriteRenderer[] lockLights;
        public void Configure(GameplayLevel current,SaboteurGate[] barriers,SpriteRenderer[] lights){level=current;gates=barriers;lockLights=lights;}
        public bool Unlocked
        {get{if(gates==null||gates.Length==0)return false;foreach(var gate in gates)if(gate==null||!gate.Open)return false;return true;}}
        void Update(){for(int i=0;i<lockLights.Length;i++)if(lockLights[i]!=null)lockLights[i].color=gates[i].Open?new Color(.45f,1,.3f,1):new Color(1,.28f,.2f,1);}
        void OnTriggerEnter2D(Collider2D other)=>Enter(other);
        void OnTriggerStay2D(Collider2D other)=>Enter(other);
        void Enter(Collider2D other){var p=other.GetComponentInParent<PlayerController>();if(p!=null&&p.IsReady&&Unlocked)level.ReachExit();}
    }
}
