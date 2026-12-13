using System;
using System.IO;
using System.Linq;
using System.Reflection;
using PixelAdventure.Gameplay;
using PixelAdventure.Monetization;
using PixelAdventure.Services;
using PixelAdventure.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
internal static class JumpberryMonetizationChecks
{
    const string Request="Logs/Monetization/Check.command";
    static JumpberryMonetizationChecks(){EditorApplication.delayCall+=Requested;}
    static void Requested()
    {
        if(!File.Exists(Request)||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(Request);
        try{Run();}catch(Exception e){File.WriteAllText("Logs/Monetization/Verification.result","FAIL "+e);Debug.LogException(e);}
    }
    public static void RunBatch()
    {
        PixelAdventure.Editor.HomeMenuBuilder.SetUpMonetization();
        Run();
    }
    [MenuItem("Tools/Jumpberry/Ads/Check Setup Without Building")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode before checks.");
        int count=0;
        Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception(name);count++;};
        var config=JumpberryAdsSettings.Load();check(config!=null,"Settings resource");
        check(config.androidAppId=="ca-app-pub-1158986668295280~7287118483","Jumpberry App ID");
        check(config.interstitialId=="ca-app-pub-1158986668295280/5072018680","Interstitial unit");
        check(config.reviveRewardedId=="ca-app-pub-1158986668295280/2379948725","Revive unit");
        check(config.trialRewardedId=="ca-app-pub-1158986668295280/6931895264","Character trial unit");
        check(config.teenAudience&&!config.childDirected&&config.tagForUnderAgeOfConsent,"Confirmed 13-15 target treatment");
        check(config.privacyPolicyUrl=="https://bavien2005.github.io/jumpberry-privacy/","Privacy URL");
        var defaults=JumpberryRemoteParameters.Defaults(null);
        check(defaults.ContainsKey("ads_enabled")&&defaults.ContainsKey("ads_deaths_before_revive"),"Remote defaults");
        check(JumpberryRemoteParameters.Booleans.Contains("ads_enabled"),"Remote bool reader");
        // Assert the actual gate used by BetweenLevels, without requesting an ad.
        var policy=typeof(JumpberryAds).Assembly.GetType("PixelAdventure.Monetization.JumpberryAdPolicy");
        var due=policy.GetMethod("TransitionDue",BindingFlags.Static|BindingFlags.NonPublic);
        Func<bool,int,int,double,double,bool> eligible=(enabled,wins,every,elapsed,cooldown)=>(bool)due.Invoke(null,new object[]{enabled,wins,every,elapsed,cooldown});
        check(!eligible(true,2,3,180,120),"Two wins do not show");
        check(!eligible(true,3,3,119,120),"Three wins before cooldown do not show");
        check(eligible(true,3,3,120,120),"Three wins plus cooldown allow transition");
        check(!eligible(false,8,3,1000,120),"Remote disabled blocks transition");
        check(!eligible(true,0,3,1000,120),"Time alone cannot show an ad");
        JumpberryTrialCharacter.Grant("qa-character");
        check(JumpberryTrialCharacter.Resolve("QA-A","mask-dude")=="qa-character","Trial on chosen level");
        check(JumpberryTrialCharacter.Resolve("QA-A","mask-dude")=="qa-character","Trial survives retry");
        check(JumpberryTrialCharacter.Resolve("QA-B","mask-dude")=="mask-dude","Trial expires on another level");
        JumpberryTrialCharacter.Clear();
        foreach(string path in new[]{"Assets/_Project/Prefabs/UI/GameplayUI.prefab","Assets/_Project/Prefabs/UI/RunnerGameplayUI.prefab"})
        {
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var offers=root.GetComponent<JumpberryGameplayOffers>();
                check(offers!=null,path+" offer component");
                var data=new SerializedObject(offers);
                var button=(Button)data.FindProperty("reviveButton").objectReferenceValue;
                check(button!=null&&button.onClick.GetPersistentEventCount()==0,path+" explicit ad-only button");
                check(data.FindProperty("owner").objectReferenceValue==root.GetComponent<ChapterRun>(),path+" correct run owner");
                check(data.FindProperty("reviveLabel").objectReferenceValue!=null&&data.FindProperty("reviveHint").objectReferenceValue!=null,path+" text bindings");
                check(!button.gameObject.activeSelf,path+" no forced offer at startup");
                foreach(var t in root.GetComponentsInChildren<Transform>(true))check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0,path+" missing script "+t.name);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        var home=PrefabUtility.LoadPrefabContents("Assets/_Project/Prefabs/UI/HomeMenu.prefab");
        try
        {
            var trial=home.GetComponent<JumpberryCharacterTrialOffer>();check(trial!=null,"Home trial component");
            check(new SerializedObject(trial).FindProperty("watchButton").objectReferenceValue!=null,"Home explicit watch button");
            check(home.GetComponent<PixelAdventure.UI.HomeSettingsPanel>()!=null,"Home settings panel");
            check(home.GetComponent<JumpberryPrivacyMenu>()==null,"No ad privacy choices button");
        }
        finally{PrefabUtility.UnloadPrefabContents(home);}
        File.WriteAllText("Logs/Monetization/Verification.result","PASS "+count+" structural/policy/trial-state checks. No Play Mode, SDK ad request or APK/AAB build.\nNative reward callbacks, Android mediation and Firebase event delivery require the USB phone test.");
        Debug.Log("[Jumpberry] Monetization checks passed: "+count);
    }
}
