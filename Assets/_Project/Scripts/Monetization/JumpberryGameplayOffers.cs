using PixelAdventure.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PixelAdventure.Monetization
{
    public sealed class JumpberryGameplayOffers : MonoBehaviour
    {
        [SerializeField] private ChapterRun owner;
        [SerializeField] private Button reviveButton;
        [SerializeField] private Text reviveLabel;
        [SerializeField] private Text reviveHint;
        bool wasVisible,offered;
        public void Configure(ChapterRun run,Button button,Text label,Text hint)
        {owner=run;reviveButton=button;reviveLabel=label;reviveHint=hint;}
        void Awake(){if(reviveButton!=null)reviveButton.onClick.AddListener(Watch);}
        void Update()
        {
            if(owner==null||reviveButton==null)return;
            var telemetry=owner.Level!=null?owner.Level.Telemetry:null;
            bool show=owner.HasResult&&!owner.Won&&telemetry!=null&&telemetry.CanRevive;
            reviveButton.gameObject.SetActive(show);
            if(reviveHint!=null)reviveHint.gameObject.SetActive(show);
            if(show)
            {
                if(!wasVisible&&!offered){telemetry.OfferShown();offered=true;}
                bool ready=JumpberryAds.Instance!=null&&JumpberryAds.Instance.Ready(RewardPlacement.Revive);
                reviveButton.interactable=ready;
                reviveLabel.text=ready?"XEM QC · HỒI SINH":"ĐANG TẢI QUẢNG CÁO...";
                if(reviveHint!=null)reviveHint.text="Tiếp tục tại điểm an toàn · Bạn vẫn có thể chơi lại";
            }
            wasVisible=show;
        }
        void Watch()
        {
            if(owner==null||!owner.HasResult||owner.Won||JumpberryAds.Instance==null)return;
            var telemetry=owner.Level.Telemetry;if(!telemetry.CanRevive)return;
            telemetry.OfferChoice("watch");
            JumpberryAds.Instance.ShowRewarded(RewardPlacement.Revive,this,result=>{
                if(this==null||owner==null)return;
                if(result==RewardOutcome.Earned&&telemetry.PrepareRevive())owner.ReloadAfterReward();
                else if(reviveHint!=null)reviveHint.text=result==RewardOutcome.Skipped?"Chưa nhận thưởng. Bạn có thể xem lại hoặc chơi lại.":"Chưa có quảng cáo. Bạn vẫn có thể chơi lại.";
            });
        }
        public void Decline(string choice)
        {
            if(wasVisible&&owner.Level!=null)owner.Level.Telemetry?.OfferChoice(choice);
        }
    }
}
