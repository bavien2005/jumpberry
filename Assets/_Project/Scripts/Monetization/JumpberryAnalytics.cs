using System;
using System.Collections.Generic;
using Firebase;
using Firebase.Analytics;
using PixelAdventure.Services;
using UnityEngine;

namespace PixelAdventure.Monetization
{
    public static class JumpberryAnalytics
    {
        static readonly Queue<Action> queued=new Queue<Action>();
        static bool initializing,ready;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){queued.Clear();initializing=ready=false;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static async void Start()
        {
            var settings=JumpberryAdsSettings.Load();
            if(Application.isEditor||Application.platform!=RuntimePlatform.Android||settings==null||!settings.analyticsEnabled)return;
            initializing=true;
            try
            {
                if(await JumpberryFirebaseStartup.EnsureAsync()!=DependencyStatus.Available)return;
                if(!Application.isPlaying)return;
                FirebaseAnalytics.SetConsent(new Dictionary<ConsentType,ConsentStatus>{
                    {ConsentType.AdStorage,ConsentStatus.Denied},
                    {ConsentType.AdUserData,ConsentStatus.Denied},
                    {ConsentType.AdPersonalization,ConsentStatus.Denied}});
                FirebaseAnalytics.SetUserProperty("allow_ad_personalization_signals","false");
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                FirebaseAnalytics.SetUserProperty("game_version",Application.version);
                FirebaseAnalytics.SetUserProperty("build_channel",Application.identifier=="com.bavien.jumpberry.test"||Debug.isDebugBuild?"test":"release");
                ready=true;
                while(queued.Count>0)queued.Dequeue()();
            }
            catch(Exception e){Debug.LogWarning("[Jumpberry Analytics] "+e.GetType().Name);}
            finally{initializing=false;queued.Clear();}
        }
        public static Parameter S(string key,string value)=>new Parameter(key,(value??"").Length>100?value.Substring(0,100):value??"");
        public static Parameter N(string key,long value)=>new Parameter(key,value);
        public static void Event(string name,params Parameter[] parameters)
        {
            Action send=()=>FirebaseAnalytics.LogEvent(name,parameters);
            if(!ready){if(initializing&&queued.Count<64)queued.Enqueue(send);return;}
            try{send();}catch(Exception e){Debug.LogWarning("[Jumpberry Analytics] "+e.GetType().Name);}
        }
        public static void Ad(string name,string placement,string outcome="")=>Event(name,S("placement",placement),S("outcome",outcome));
        public static void Paid(string placement,long micros,string currency,string unit,string source,bool test)
        {
            // Firebase's automatic AdMob ad_impression event owns standard revenue metrics.
            // This distinct event is an audit trail, never a duplicate ad_impression.
            if(test)return;
            Event("ad_paid",S("placement",placement),new Parameter("value",micros/1000000d),
                S("currency",currency),S("ad_unit_id",unit),S("ad_source",source));
        }
    }
}
