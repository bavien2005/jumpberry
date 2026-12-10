using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using PixelAdventure.Services;

namespace PixelAdventure.Monetization
{
    public enum RewardPlacement { Revive, CharacterTrial }
    public enum RewardOutcome { Earned, Skipped, Unavailable, Failed, Cancelled }

    [CreateAssetMenu(menuName="Jumpberry/Ads Settings",fileName="JumpberryAdsSettings")]
    public sealed class JumpberryAdsSettings : ScriptableObject
    {
        public const string ResourcePath="Monetization/JumpberryAdsSettings";
        public const string SampleAppId="ca-app-pub-3940256099942544~3347511713";
        public const string SampleInterstitial="ca-app-pub-3940256099942544/1033173712";
        public const string SampleRewarded="ca-app-pub-3940256099942544/5224354917";
        [Header("Jumpberry Android - AdMob")]
        public bool adsEnabled=true;
        public string androidAppId="";
        public string interstitialId="";
        public string reviveRewardedId="";
        public string trialRewardedId="";
        [Tooltip("Same real SDK, official sample inventory only for Editor/development builds. Release uses Jumpberry IDs.")]
        public bool sampleAdsInDevelopment=true;
        public List<string> testDeviceIds=new List<string>();
        [Header("Placements - also configurable in Firebase")]
        [Min(1)] public int completedLevelsPerInterstitial=3;
        [Min(30)] public float interstitialCooldownSeconds=120;
        [Min(0)] public int deathsBeforeReviveOffer=3;
        [Min(0)] public int revivesPerAttempt=1;
        public bool characterTrialsEnabled=true;
        [Header("Privacy / Analytics")]
        public bool analyticsEnabled=true;
        public bool tagForUnderAgeOfConsent;
        public bool childDirected;
        public bool teenAudience=true;
        public string privacyPolicyUrl="";
        [Header("Reliability")]
        [Min(5)] public float loadRetrySeconds=15;
        [Min(10)] public float loadTimeoutSeconds=45;
        public static JumpberryAdsSettings Load()=>Resources.Load<JumpberryAdsSettings>(ResourcePath);
        public bool SampleRequests=>(Debug.isDebugBuild||Application.identifier=="com.bavien.jumpberry.test")&&sampleAdsInDevelopment;
        public bool Enabled=>Flag("ads_enabled",adsEnabled);
        public int LevelsPerAd=>Mathf.RoundToInt(Number("ads_levels_per_interstitial",completedLevelsPerInterstitial));
        public float Cooldown=>Number("ads_interstitial_cooldown_seconds",interstitialCooldownSeconds);
        public int ReviveThreshold=>Mathf.RoundToInt(Number("ads_deaths_before_revive",deathsBeforeReviveOffer));
        public int ReviveLimit=>Mathf.RoundToInt(Number("ads_revives_per_attempt",revivesPerAttempt));
        public bool TrialsEnabled=>Flag("ads_character_trials_enabled",characterTrialsEnabled);
        public string Unit(RewardPlacement p)=>SampleRequests?SampleRewarded:(p==RewardPlacement.Revive?reviveRewardedId:trialRewardedId).Trim();
        public string InterstitialUnit=>SampleRequests?SampleInterstitial:interstitialId.Trim();
        static bool Flag(string key,bool fallback)=>JumpberryRemoteConfig.Instance!=null&&JumpberryRemoteConfig.Instance.TryGetBool(key,out bool value)?value:fallback;
        static float Number(string key,float fallback)=>JumpberryRemoteConfig.Instance!=null&&JumpberryRemoteConfig.Instance.TryGetFloat(key,out float value)?value:fallback;
        public static bool ValidApp(string id)=>!string.IsNullOrWhiteSpace(id)&&Regex.IsMatch(id.Trim(),@"^ca-app-pub-\d{16}~\d{10}$");
        public static bool ValidUnit(string id)=>!string.IsNullOrWhiteSpace(id)&&Regex.IsMatch(id.Trim(),@"^ca-app-pub-\d{16}/\d{10}$");
    }
}
