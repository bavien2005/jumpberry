using PixelAdventure.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PixelAdventure.Monetization
{
    public sealed class JumpberryCharacterTrialOffer : MonoBehaviour
    {
        [SerializeField] private HomeMenuController owner;
        [SerializeField] private Button watchButton;
        [SerializeField] private Text watchLabel;
        int index=-1;
        public void Configure(HomeMenuController menu,Button button,Text label){owner=menu;watchButton=button;watchLabel=label;}
        void Awake(){if(watchButton!=null){watchButton.onClick.AddListener(Watch);watchButton.gameObject.SetActive(false);}}
        public bool Open(int character)
        {
            var settings=JumpberryAdsSettings.Load();
            if(settings==null||!settings.TrialsEnabled||owner.IsCharacterOwned(character))return false;
            index=character;
            owner.OpenRewardDialog(owner.characters[index].displayName.ToUpperInvariant(),
                "Xem quảng cáo để dùng thử nhân vật này trong 1 màn chơi.\n\nKhông mở khóa vĩnh viễn. Bạn có thể chọn Để sau.");
            watchButton.gameObject.SetActive(true);
            JumpberryAnalytics.Event("reward_offer",JumpberryAnalytics.S("placement","character_trial"),JumpberryAnalytics.S("character",owner.characters[index].id));
            return true;
        }
        void Update()
        {
            if(watchButton==null||!watchButton.gameObject.activeSelf)return;
            bool ready=JumpberryAds.Instance!=null&&JumpberryAds.Instance.Ready(RewardPlacement.CharacterTrial);
            watchButton.interactable=ready;
            watchLabel.text=ready?"XEM QC · THỬ 1 MÀN":"ĐANG TẢI QUẢNG CÁO...";
        }
        public void Close()
        {
            if(index>=0&&watchButton!=null&&watchButton.gameObject.activeSelf)
                JumpberryAnalytics.Ad("reward_choice","character_trial","later");
            index=-1;if(watchButton!=null)watchButton.gameObject.SetActive(false);
        }
        void Watch()
        {
            if(index<0||JumpberryAds.Instance==null)return;
            int requested=index;
            JumpberryAnalytics.Ad("reward_choice","character_trial","watch");
            JumpberryAds.Instance.ShowRewarded(RewardPlacement.CharacterTrial,this,result=>{
                if(this==null||owner==null||requested!=index)return;
                if(result==RewardOutcome.Earned)
                {
                    index=-1;watchButton.gameObject.SetActive(false);
                    owner.AcceptTrialCharacter(requested);owner.CloseDialog();
                }
                else owner.dialogMessage.text="Chưa nhận được phần thưởng. Bạn có thể xem lại quảng cáo hoặc chọn Để sau.";
            });
        }
    }
}
