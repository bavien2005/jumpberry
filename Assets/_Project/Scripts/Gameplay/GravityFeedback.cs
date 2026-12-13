using UnityEngine;
using UnityEngine.UI;
namespace PixelAdventure.Gameplay
{
    public sealed class GravityFeedback : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Text label;
        public void Configure(PlayerController actor,Text text){player=actor;label=text;}
        private void Start(){player.GravityChanged+=Refresh;Refresh(player.IsGravityInverted);}
        private void Refresh(bool inverted)
        {label.text=inverted?"TRỌNG LỰC: LÊN TRẦN":"TRỌNG LỰC: XUỐNG SÀN";label.color=inverted?new Color32(228,159,255,255):new Color32(225,255,158,255);}
        private void OnDestroy(){if(player!=null)player.GravityChanged-=Refresh;}
    }
}
