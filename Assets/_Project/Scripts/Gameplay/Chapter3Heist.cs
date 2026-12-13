using UnityEngine;
using UnityEngine.UI;
using PixelAdventure.Audio;
namespace PixelAdventure.Gameplay
{
    public sealed class Chapter3Heist : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private GameObject treasure;
        [SerializeField] private GameObject carriedIcon;
        [SerializeField] private GameObject[] outboundOnly,returnOnly;
        [SerializeField] private Text objective;
        public bool HasTreasure{get;private set;}
        public void Configure(PlayerController actor,GameObject item,GameObject carried,GameObject[] outbound,GameObject[] returning,Text label)
        {player=actor;treasure=item;carriedIcon=carried;outboundOnly=outbound;returnOnly=returning;objective=label;}
        void Awake(){RestoreTreasure(false);}
        public void Take()
        {
            if(HasTreasure||!player.IsReady)return;RestoreTreasure(true);
            AudioManager.Instance?.TryPlaySound("GemPickup",.8f);
        }
        public void RestoreTreasure(bool value)
        {
            HasTreasure=value;if(treasure!=null)treasure.SetActive(!value);if(carriedIcon!=null)carriedIcon.SetActive(value);
            foreach(var go in outboundOnly)if(go!=null)go.SetActive(!value);
            foreach(var go in returnOnly)if(go!=null)go.SetActive(value);
            if(objective!=null)objective.text=value?"ĐÃ LẤY DÂU! MANG VỀ NHÀ":"ĐẾN CUỐI ĐƯỜNG LẤY DÂU VÀNG";
        }
        void LateUpdate(){if(carriedIcon!=null&&HasTreasure)carriedIcon.transform.localPosition=new Vector3(0,.4f*player.UpSign,0);}
    }
}
