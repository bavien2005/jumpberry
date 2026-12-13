using System;
using System.Collections.Generic;
using System.Threading;
using GoogleMobileAds.Api;
using GoogleMobileAds.Mediation.UnityAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace PixelAdventure.Monetization
{
    [DefaultExecutionOrder(-900)]
    public sealed class JumpberryAds : MonoBehaviour
    {
        public static JumpberryAds Instance { get; private set; }
        public JumpberryAdsSettings Settings { get; private set; }
        public string Status { get; private set; }="Đang chuẩn bị quảng cáo";
        public bool IsShowing=>active!=null;
        public bool IsBusy=>IsShowing||consentBusy;
        public bool PrivacyOptionsRequired=>ConsentInformation.PrivacyOptionsRequirementStatus==PrivacyOptionsRequirementStatus.Required;
        public event Action Changed;
        SynchronizationContext context;
        int mainThread;
        bool alive,initialized,initializing,consentBusy,paused,focused=true;
        int revision,completedLevels;
        double lastInterstitial,interstitialLoadedAt,nextInterstitial,interstitialDeadline,consentDeadline;
        bool loadingInterstitial;
        InterstitialAd interstitial;
        readonly Dictionary<RewardPlacement,Slot> rewards=new Dictionary<RewardPlacement,Slot>();
        ShowRequest active;
        static double Now=>Time.realtimeSinceStartupAsDouble;
        sealed class Slot
        {
            public RewardedAd Ad;
            public bool Loading;
            public int Generation,Failures;
            public double LoadedAt,RetryAt,Deadline;
        }
        sealed class ShowRequest
        {
            public Object Owner;
            public bool HasOwner,Earned,Closed,Opened,Cancelled,SawBackground;
            public int Scene;
            public float PreviousScale;
            public bool PreviousAudio;
            public double StartedAt,CompleteAfter,ReturnedAt=-1;
            public string Placement;
            public RewardedAd Rewarded;
            public InterstitialAd Interstitial;
            public Action<RewardOutcome> Done;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()=>Instance=null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot(){if(Instance==null)new GameObject("Jumpberry Ads").AddComponent<JumpberryAds>();}
        void Awake()
        {
            if(Instance!=null&&Instance!=this){Destroy(gameObject);return;}
            Instance=this;DontDestroyOnLoad(gameObject);alive=true;
            context=SynchronizationContext.Current;mainThread=Thread.CurrentThread.ManagedThreadId;
            Settings=JumpberryAdsSettings.Load();
            foreach(RewardPlacement p in Enum.GetValues(typeof(RewardPlacement)))rewards[p]=new Slot();
            lastInterstitial=Now;
        }
        void Start()
        {
            if(SceneManager.GetActiveScene().name==PixelAdventure.UI.StartupIntro.SceneName)
            {SceneManager.sceneLoaded+=AfterStartupIntro;return;}
            BeginConsentAfterStartup();
        }
        void AfterStartupIntro(Scene scene,LoadSceneMode mode)
        {
            if(scene.name==PixelAdventure.UI.StartupIntro.SceneName)return;
            SceneManager.sceneLoaded-=AfterStartupIntro;
            BeginConsentAfterStartup();
        }
        void BeginConsentAfterStartup()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if(Settings==null||!Settings.Enabled){SetStatus("Quảng cáo đang tắt");return;}
            if(!JumpberryAdsSettings.ValidApp(Settings.androidAppId)){SetStatus("Chưa có App ID AdMob của Jumpberry");return;}
            GatherConsent();
#else
            SetStatus("Quảng cáo thật được kiểm tra trên điện thoại Android");
#endif
        }
        void Dispatch(Action work)
        {
            if(!alive)return;
            if(Thread.CurrentThread.ManagedThreadId==mainThread)work();
            else context?.Post(_=>{if(alive)work();},null);
        }
        void SetStatus(string value){Status=value;Changed?.Invoke();}
        void Update()
        {
            if(active!=null)
            {
                var op=active;
                if((op.HasOwner&&op.Owner==null)||op.Scene!=SceneManager.GetActiveScene().handle)op.Cancelled=true;
                if(op.Closed&&Now>=op.CompleteAfter)Finish(op,op.Earned?RewardOutcome.Earned:RewardOutcome.Skipped);
                else if(op.SawBackground&&op.ReturnedAt>=0&&!paused&&focused&&Now-op.ReturnedAt>5)
                    Finish(op,RewardOutcome.Failed);
                else if(!op.Opened&&!op.SawBackground&&Now-op.StartedAt>Settings.loadTimeoutSeconds)
                    Finish(op,RewardOutcome.Failed);
            }
            if(consentBusy&&Now>consentDeadline){++revision;consentBusy=false;SetStatus("Chưa kiểm tra được quyền riêng tư; vẫn chơi bình thường");}
            if(!initialized||Settings==null||!Settings.Enabled||IsBusy||!ConsentInformation.CanRequestAds())return;
            foreach(var item in rewards)
            {
                var slot=item.Value;
                if(slot.Loading&&Now>slot.Deadline){slot.Loading=false;++slot.Generation;slot.RetryAt=Now+Settings.loadRetrySeconds;}
                if(slot.Ad!=null&&Now-slot.LoadedAt>3000){slot.Ad.Destroy();slot.Ad=null;slot.RetryAt=Now;}
                if(!slot.Loading&&slot.Ad==null&&Now>=slot.RetryAt)LoadRewarded(item.Key,slot);
            }
            if(loadingInterstitial&&Now>interstitialDeadline){loadingInterstitial=false;++interstitialGeneration;nextInterstitial=Now+Settings.loadRetrySeconds;}
            if(interstitial!=null&&Now-interstitialLoadedAt>3000){interstitial.Destroy();interstitial=null;}
            if(!loadingInterstitial&&interstitial==null&&Now>=nextInterstitial)LoadInterstitial();
        }
        void GatherConsent()
        {
            if(Settings==null||consentBusy||IsShowing)return;
            consentBusy=true;int generation=++revision;consentDeadline=Now+90;
            SetStatus("Đang kiểm tra quyền riêng tư");
            var request=new ConsentRequestParameters{TagForUnderAgeOfConsent=Settings.tagForUnderAgeOfConsent};
            if(Settings.SampleRequests)request.ConsentDebugSettings=new ConsentDebugSettings{TestDeviceHashedIds=new List<string>(Settings.testDeviceIds)};
            try
            {
                ConsentInformation.Update(request,error=>Dispatch(()=>{
                    if(generation!=revision)return;
                    if(error!=null){ConsentFinished(generation,error.Message);return;}
                    consentDeadline=double.PositiveInfinity;
                    try{ConsentForm.LoadAndShowConsentFormIfRequired(e=>Dispatch(()=>ConsentFinished(generation,e?.Message)));}
                    catch(Exception e){ConsentFinished(generation,e.Message);}
                }));
            }
            catch(Exception e){ConsentFinished(generation,e.Message);}
        }
        void ConsentFinished(int generation,string error)
        {
            if(generation!=revision)return;
            consentBusy=false;
            if(!ConsentInformation.CanRequestAds()){SetStatus("Quảng cáo chưa sẵn sàng; vẫn chơi bình thường");return;}
            if(initialized){SetStatus("Đã sẵn sàng tải quảng cáo");return;}
            if(initializing)return;
            initializing=true;
            try
            {
                MobileAds.SetRequestConfiguration(RequestConfiguration(false));
                UnityAds.SetConsentMetaData("privacy.consent",false);
                MobileAds.Initialize(status=>Dispatch(()=>{
                    initializing=false;initialized=status!=null;
                    if(initialized)try{MobileAds.SetRequestConfiguration(RequestConfiguration(true));}catch(Exception){initialized=false;}
                    SetStatus(initialized?"Đang tải quảng cáo":"Chưa khởi tạo được quảng cáo");
                }));
            }
            catch(Exception e){initializing=false;SetStatus("Chưa khởi tạo được quảng cáo");Debug.LogWarning("[Jumpberry Ads] "+e.GetType().Name);}
        }
        GoogleMobileAds.Api.RequestConfiguration RequestConfiguration(bool sdkReady)=>new GoogleMobileAds.Api.RequestConfiguration{
            AgeRestrictedTreatment=Settings.childDirected?AgeRestrictedTreatment.Child:Settings.teenAudience?AgeRestrictedTreatment.Teen:Settings.tagForUnderAgeOfConsent?AgeRestrictedTreatment.Child:AgeRestrictedTreatment.Unspecified,
            MaxAdContentRating=MaxAdContentRating.G,
            PublisherPrivacyPersonalizationState=PublisherPrivacyPersonalizationState.Disabled,
            PublisherFirstPartyIdEnabled=sdkReady?false:(bool?)null,
            TestDeviceIds=new List<string>(Settings.testDeviceIds)};
        public bool Ready(RewardPlacement p)
        {
            var s=rewards[p];
            return Settings!=null&&Settings.Enabled&&initialized&&!IsBusy&&ConsentInformation.CanRequestAds()
                &&s.Ad!=null&&Now-s.LoadedAt<3000&&s.Ad.CanShowAd();
        }
        static string PlacementName(RewardPlacement p)=>p==RewardPlacement.Revive?"revive":"character_trial";
        AdRequest Request(){var r=new AdRequest();r.Extras["npa"]="1";r.Extras["rdp"]="1";return r;}
        void LoadRewarded(RewardPlacement p,Slot s)
        {
            string unit=Settings.Unit(p);
            if(!JumpberryAdsSettings.ValidUnit(unit)){s.RetryAt=Now+60;return;}
            int generation=++s.Generation;s.Loading=true;s.Deadline=Now+Settings.loadTimeoutSeconds;
            try{RewardedAd.Load(unit,Request(),(ad,error)=>Dispatch(()=>{
                if(generation!=s.Generation||!ConsentInformation.CanRequestAds()){ad?.Destroy();return;}
                s.Loading=false;
                if(error!=null||ad==null){ad?.Destroy();s.Failures++;s.RetryAt=Now+Math.Min(120,Settings.loadRetrySeconds*Math.Pow(2,Math.Min(s.Failures-1,3)));return;}
                s.Ad=ad;s.LoadedAt=Now;s.Failures=0;
                ad.OnAdPaid+=value=>Dispatch(()=>JumpberryAnalytics.Paid(PlacementName(p),value.Value,value.CurrencyCode,unit,ad.GetResponseInfo()?.GetMediationAdapterClassName()??"",Settings.SampleRequests));
                ad.OnAdImpressionRecorded+=()=>Dispatch(()=>JumpberryAnalytics.Ad("ad_shown",PlacementName(p)));
                SetStatus("Quảng cáo nhận thưởng sẵn sàng");
            }));}
            catch(Exception){s.Loading=false;s.RetryAt=Now+Settings.loadRetrySeconds;}
        }
        int interstitialGeneration,interstitialFailures;
        void LoadInterstitial()
        {
            string unit=Settings.InterstitialUnit;
            if(!JumpberryAdsSettings.ValidUnit(unit)){nextInterstitial=Now+60;return;}
            loadingInterstitial=true;interstitialDeadline=Now+Settings.loadTimeoutSeconds;int generation=++interstitialGeneration;
            try{InterstitialAd.Load(unit,Request(),(ad,error)=>Dispatch(()=>{
                if(generation!=interstitialGeneration||!ConsentInformation.CanRequestAds()){ad?.Destroy();return;}
                loadingInterstitial=false;
                if(error!=null||ad==null){ad?.Destroy();interstitialFailures++;nextInterstitial=Now+Math.Min(120,Settings.loadRetrySeconds*Math.Pow(2,Math.Min(3,interstitialFailures-1)));return;}
                interstitial=ad;interstitialLoadedAt=Now;interstitialFailures=0;
                ad.OnAdPaid+=value=>Dispatch(()=>JumpberryAnalytics.Paid("level_transition",value.Value,value.CurrencyCode,unit,ad.GetResponseInfo()?.GetMediationAdapterClassName()??"",Settings.SampleRequests));
                ad.OnAdImpressionRecorded+=()=>Dispatch(()=>JumpberryAnalytics.Ad("ad_shown","level_transition"));
            }));}
            catch(Exception){loadingInterstitial=false;nextInterstitial=Now+Settings.loadRetrySeconds;}
        }
        public void LevelCompleted(){completedLevels++;}
        public void BetweenLevels(Object owner,Action continueGame)
        {
            if(continueGame==null)return;
            bool due=Settings!=null&&JumpberryAdPolicy.TransitionDue(Settings.Enabled,completedLevels,Settings.LevelsPerAd,Now-lastInterstitial,Settings.Cooldown);
            if(!due||!initialized||IsBusy||interstitial==null||!interstitial.CanShowAd()||!ConsentInformation.CanRequestAds())
            {continueGame();return;}
            var op=Begin(owner,"level_transition",_=>continueGame());op.Interstitial=interstitial;interstitial=null;
            op.Interstitial.OnAdFullScreenContentOpened+=()=>Dispatch(()=>{if(Current(op)){op.Opened=true;lastInterstitial=Now;completedLevels=0;}});
            op.Interstitial.OnAdFullScreenContentClosed+=()=>Dispatch(()=>Close(op));
            op.Interstitial.OnAdFullScreenContentFailed+=e=>Dispatch(()=>{if(Current(op))Finish(op,RewardOutcome.Failed);});
            JumpberryAnalytics.Ad("ad_requested","level_transition");
            try{op.Interstitial.Show();}catch(Exception){Finish(op,RewardOutcome.Failed);}
        }
        public void ShowRewarded(RewardPlacement placement,Object owner,Action<RewardOutcome> done)
        {
            if(!Ready(placement)){done?.Invoke(RewardOutcome.Unavailable);return;}
            var slot=rewards[placement];var op=Begin(owner,PlacementName(placement),done);op.Rewarded=slot.Ad;slot.Ad=null;
            op.Rewarded.OnAdFullScreenContentOpened+=()=>Dispatch(()=>{if(Current(op))op.Opened=true;});
            op.Rewarded.OnAdFullScreenContentClosed+=()=>Dispatch(()=>Close(op));
            op.Rewarded.OnAdFullScreenContentFailed+=e=>Dispatch(()=>{if(Current(op))Finish(op,RewardOutcome.Failed);});
            JumpberryAnalytics.Ad("ad_requested",PlacementName(placement));
            try{op.Rewarded.Show(reward=>Dispatch(()=>{
                if(!Current(op)||op.Cancelled)return;
                op.Earned=true;if(op.Closed)op.CompleteAfter=Math.Min(op.CompleteAfter,Now+.15);
            }));}catch(Exception){Finish(op,RewardOutcome.Failed);}
        }
        ShowRequest Begin(Object owner,string placement,Action<RewardOutcome> done)
        {
            var op=new ShowRequest{Owner=owner,HasOwner=!ReferenceEquals(owner,null),Scene=SceneManager.GetActiveScene().handle,
                PreviousScale=Time.timeScale,PreviousAudio=AudioListener.pause,StartedAt=Now,Done=done,Placement=placement};
            active=op;Time.timeScale=0;AudioListener.pause=true;return op;
        }
        bool Current(ShowRequest op)=>alive&&ReferenceEquals(active,op);
        void Close(ShowRequest op){if(!Current(op)||op.Closed)return;op.Closed=true;op.CompleteAfter=Now+(op.Earned ? .15 : 2);}
        void Finish(ShowRequest op,RewardOutcome result)
        {
            if(!ReferenceEquals(active,op))return;
            if(op.Cancelled||(op.HasOwner&&op.Owner==null)||op.Scene!=SceneManager.GetActiveScene().handle)result=RewardOutcome.Cancelled;
            active=null;op.Rewarded?.Destroy();op.Interstitial?.Destroy();
            if(op.Scene==SceneManager.GetActiveScene().handle&&Time.timeScale==0)Time.timeScale=op.PreviousScale;
            if(AudioListener.pause)AudioListener.pause=op.PreviousAudio;
            foreach(var slot in rewards.Values)slot.RetryAt=Now+1;nextInterstitial=Now+1;
            JumpberryAnalytics.Ad("ad_result",op.Placement,result.ToString());
            var callback=op.Done;op.Done=null;
            if(result!=RewardOutcome.Cancelled)try{callback?.Invoke(result);}catch(Exception e){Debug.LogException(e);}
            SetStatus("Đang chuẩn bị quảng cáo tiếp theo");
        }
        public void ShowPrivacyOptions()
        {
            if(!PrivacyOptionsRequired||IsBusy)return;
            consentBusy=true;consentDeadline=double.PositiveInfinity;int generation=++revision;
            foreach(var slot in rewards.Values){++slot.Generation;slot.Loading=false;slot.Ad?.Destroy();slot.Ad=null;slot.RetryAt=Now;}
            ++interstitialGeneration;loadingInterstitial=false;interstitial?.Destroy();interstitial=null;
            try{ConsentForm.ShowPrivacyOptionsForm(e=>Dispatch(()=>ConsentFinished(generation,e?.Message)));}
            catch(Exception e){ConsentFinished(generation,e.Message);}
        }
        public void Retry(){if(IsBusy)return;if(!initialized)GatherConsent();else{foreach(var slot in rewards.Values)slot.RetryAt=Math.Max(slot.RetryAt,Now+1);}}
        public void OpenInspector()
        {
#if DEVELOPMENT_BUILD
            if(initialized&&!IsBusy)MobileAds.OpenAdInspector(e=>Dispatch(()=>SetStatus(e==null?"Đã đóng Ad Inspector":"Ad Inspector chưa sẵn sàng")));
#endif
        }
        void OnApplicationPause(bool value){paused=value;TrackForeground();}
        void OnApplicationFocus(bool value){focused=value;TrackForeground();}
        void TrackForeground()
        {
            if(active==null)return;
            if(paused||!focused){active.SawBackground=true;active.ReturnedAt=-1;}
            else if(active.SawBackground)active.ReturnedAt=Now;
        }
        void OnDestroy()
        {
            SceneManager.sceneLoaded-=AfterStartupIntro;
            if(Instance!=this)return;
            if(active!=null){active.Cancelled=true;Finish(active,RewardOutcome.Cancelled);}
            alive=false;++revision;++interstitialGeneration;
            interstitial?.Destroy();foreach(var s in rewards.Values){++s.Generation;s.Ad?.Destroy();}
            Changed=null;Instance=null;
        }
    }
}
