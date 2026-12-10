using UnityEngine;
using UnityEngine.UI;

namespace PixelAdventure.Monetization
{
    public sealed class JumpberryPrivacyMenu : MonoBehaviour
    {
        [SerializeField] private Button choices;
        [SerializeField] private Button policy;
        public void Configure(Button privacyChoices,Button privacyPolicy){choices=privacyChoices;policy=privacyPolicy;}
        void Awake()
        {
            choices.onClick.AddListener(()=>JumpberryAds.Instance?.ShowPrivacyOptions());
            policy.onClick.AddListener(()=>{
                var settings=JumpberryAdsSettings.Load();
                if(settings!=null&&System.Uri.TryCreate(settings.privacyPolicyUrl,System.UriKind.Absolute,out var uri)&&uri.Scheme=="https")
                    Application.OpenURL(settings.privacyPolicyUrl);
            });
        }
        void Update()
        {
            choices.gameObject.SetActive(JumpberryAds.Instance!=null&&JumpberryAds.Instance.PrivacyOptionsRequired);
            choices.interactable=JumpberryAds.Instance!=null&&!JumpberryAds.Instance.IsBusy;
            var settings=JumpberryAdsSettings.Load();policy.gameObject.SetActive(settings!=null&&!string.IsNullOrWhiteSpace(settings.privacyPolicyUrl));
        }
    }
}
