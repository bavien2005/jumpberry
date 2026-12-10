using System;
using System.IO;
using System.Linq;
using PixelAdventure.Audio;
using PixelAdventure.Monetization;
using PixelAdventure.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static partial class HomeMenuBuilder
    {
        public const string AdsSettingsPath="Assets/_Project/Resources/Monetization/JumpberryAdsSettings.asset";
        [MenuItem("Tools/Jumpberry/Ads/Set Up Ads And Analytics UI")]
        public static void SetUpMonetization()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first.");
            LoadResultsResources();
            var settings=AssetDatabase.LoadAssetAtPath<JumpberryAdsSettings>(AdsSettingsPath);
            if(settings==null)
            {
                Folder("Assets/_Project/Resources/Monetization");
                settings=ScriptableObject.CreateInstance<JumpberryAdsSettings>();
                settings.androidAppId="ca-app-pub-1158986668295280~7287118483";
                settings.interstitialId="ca-app-pub-1158986668295280/5072018680";
                settings.reviveRewardedId="ca-app-pub-1158986668295280/2379948725";
                settings.trialRewardedId="ca-app-pub-1158986668295280/6931895264";
                settings.privacyPolicyUrl="https://bavien2005.github.io/jumpberry-privacy/";
                settings.tagForUnderAgeOfConsent=true; settings.teenAudience=true; settings.childDirected=false;
                AssetDatabase.CreateAsset(settings,AdsSettingsPath);
            }
            foreach(string path in new[]{ChapterRunPrefabPath,RunnerUiPath})
            {
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var run=root.GetComponent<ChapterRun>();var data=new SerializedObject(run);
                    var results=(GameObject)data.FindProperty("results").objectReferenceValue;
                    var primary=(Button)data.FindProperty("action").objectReferenceValue;
                    var body=results.transform.Find("Panel").GetComponent<RectTransform>();
                    var group=primary.transform.parent.GetComponent<RectTransform>();
                    var audioManager=root.GetComponentInChildren<AudioManager>(true);audio=audioManager!=null?audioManager.EffectsSource:null;
                    var offers=root.GetComponent<JumpberryGameplayOffers>()??root.AddComponent<JumpberryGameplayOffers>();
                    var button=group.Find("Watch Ad Revive")?.GetComponent<Button>();
                    if(button==null)
                    {
                        button=Object.Instantiate(primary,group);button.name="Watch Ad Revive";
                        button.onClick=new Button.ButtonClickedEvent();
                        StyleResultButton(button,true,76);
                        button.transform.SetAsLastSibling();
                    }
                    var hint=group.Find("Revive Hint")?.GetComponent<Text>();
                    if(hint==null)
                    {
                        hint=Text("Revive Hint",group,new Rect(0,0,680,44),"Tiếp tục tại điểm an toàn",20,Ink);
                        var layout=hint.gameObject.AddComponent<LayoutElement>();layout.preferredWidth=680;layout.preferredHeight=44;
                    }
                    var size=body.sizeDelta;size.y=Mathf.Max(size.y,680);body.sizeDelta=size;
                    size=group.sizeDelta;size.y=Mathf.Max(size.y,370);group.sizeDelta=size;
                    offers.Configure(run,button,button.GetComponentInChildren<Text>(true),hint);
                    button.gameObject.SetActive(false);hint.gameObject.SetActive(false);
                    EditorUtility.SetDirty(offers);PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            var home=PrefabUtility.LoadPrefabContents(HomeMenuPrefabPath);
            try
            {
                var menu=home.GetComponent<HomeMenuController>();
                var audioManager=home.GetComponentInChildren<AudioManager>(true);audio=audioManager!=null?audioManager.EffectsSource:null;
                var trial=home.GetComponent<JumpberryCharacterTrialOffer>()??home.AddComponent<JumpberryCharacterTrialOffer>();
                var card=menu.dialogTitle.transform.parent;
                var watch=card.Find("Watch Ad Trial")?.GetComponent<Button>();
                if(watch==null)
                {
                    watch=SolidButton("Watch Ad Trial",card,new Rect(170,308,500,76),"XEM QC · THỬ 1 MÀN");
                    StyleResultButton(watch,true,76,false);
                }
                var message=menu.dialogMessage.rectTransform;var size=message.sizeDelta;size.y=Mathf.Min(size.y,170);message.sizeDelta=size;
                trial.Configure(menu,watch,watch.GetComponentInChildren<Text>(true));watch.gameObject.SetActive(false);
                var footer=menu.homePage.transform.Find("Privacy Footer") as RectTransform;
                if(footer==null)footer=Rect("Privacy Footer",menu.homePage.transform,new Rect(1070,875,560,44));
                var policy=footer.Find("Privacy Policy")?.GetComponent<Button>();
                if(policy==null){policy=SolidButton("Privacy Policy",footer,new Rect(282,0,270,42),"CHÍNH SÁCH RIÊNG TƯ");StyleResultButton(policy,false,42,false);policy.GetComponentInChildren<Text>(true).fontSize=17;}
                var choices=footer.Find("Privacy Choices")?.GetComponent<Button>();
                if(choices==null){choices=SolidButton("Privacy Choices",footer,new Rect(0,0,270,42),"LỰA CHỌN RIÊNG TƯ");StyleResultButton(choices,false,42,false);choices.GetComponentInChildren<Text>(true).fontSize=17;}
                var privacy=home.GetComponent<JumpberryPrivacyMenu>()??home.AddComponent<JumpberryPrivacyMenu>();
                privacy.Configure(choices,policy);EditorUtility.SetDirty(trial);EditorUtility.SetDirty(privacy);
                PrefabUtility.SaveAsPrefabAsset(home,HomeMenuPrefabPath);
            }
            finally{audio=null;PrefabUtility.UnloadPrefabContents(home);}
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs/Monetization");
            File.WriteAllText("Logs/Monetization/Setup.result","PASS Jumpberry IDs; 2 gameplay prefab revive buttons; Home character trial and privacy UI. No APK/AAB build. Native device and mediation dashboard checks pending.");
            Debug.Log("[Jumpberry] Ads and Analytics UI configured. No APK/AAB build.");
        }
    }
    [InitializeOnLoad]
    static class JumpberryMonetizationImport
    {
        const string Request="Logs/Monetization/Setup.command";
        static JumpberryMonetizationImport(){EditorApplication.delayCall+=Run;}
        static void Run()
        {
            if(!File.Exists(Request)||EditorApplication.isPlayingOrWillChangePlaymode)return;
            File.Delete(Request);
            try{HomeMenuBuilder.SetUpMonetization();}
            catch(Exception e){File.WriteAllText("Logs/Monetization/Setup.result","FAIL "+e);Debug.LogException(e);}
        }
    }
    public sealed class JumpberryAdsBuildGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder=>-500;
        public void OnPreprocessBuild(BuildReport report)
        {
            if(report.summary.platform!=BuildTarget.Android)return;
            var config=JumpberryAdsSettings.Load();
            if(config==null)throw new BuildFailedException("Run Tools > Jumpberry > Ads > Set Up Ads And Analytics UI first.");
            if(!config.adsEnabled)return;
            if(!JumpberryAdsSettings.ValidApp(config.androidAppId)||!JumpberryAdsSettings.ValidUnit(config.interstitialId)
                ||!JumpberryAdsSettings.ValidUnit(config.reviveRewardedId)||!JumpberryAdsSettings.ValidUnit(config.trialRewardedId))
                throw new BuildFailedException("Enter the Jumpberry AdMob App ID and all 3 ad unit IDs in JumpberryAdsSettings.");
            if((int)PlayerSettings.Android.minSdkVersion<24)throw new BuildFailedException("AdMob needs Android minimum API 24 or newer.");
            if(!JumpberryAndroidTestBuild.IsTestBuild&&!report.summary.options.HasFlag(BuildOptions.Development)
                &&!string.Equals(PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android),"com.bavien.jumpberry",StringComparison.Ordinal))
                throw new BuildFailedException("The Jumpberry release package must be com.bavien.jumpberry.");
        }
    }
}
