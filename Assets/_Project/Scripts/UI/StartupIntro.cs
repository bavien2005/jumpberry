using System.Collections;
using PixelAdventure.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PixelAdventure.UI
{
    public sealed class StartupIntro : MonoBehaviour
    {
        public const string SceneName="Startup Intro";
        [SerializeField] private StartupIntroSettings settings;
        [SerializeField] private Image artwork;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private RectTransform progressFill;
        [SerializeField] private Text progressLabel, status;
        [SerializeField] private Image fade;
        [SerializeField] private AudioSource music;
        [SerializeField] private CanvasGroup[] sparkles;
        private AsyncOperation loading;
        private float elapsed,displayProgress,baseVolume;
        public void Configure(StartupIntroSettings config,Image art,CanvasGroup group,RectTransform safe,
            RectTransform fill,Text percent,Text message,Image curtain,AudioSource source,CanvasGroup[] stars)
        {settings=config;artwork=art;content=group;safeArea=safe;progressFill=fill;progressLabel=percent;status=message;fade=curtain;music=source;sparkles=stars;}
        private IEnumerator Start()
        {
            if(settings==null){Debug.LogError("Startup intro settings are missing.",this);yield break;}
            ApplySafeArea();
            if(settings.artwork!=null)artwork.sprite=settings.artwork;
            content.alpha=0;SetFade(0);SetProgress(0);
            status.text="ĐANG CHUẨN BỊ CHUYẾN PHIÊU LƯU…";
            baseVolume=Mathf.Clamp01(PlayerPrefs.GetFloat(AudioManager.MusicVolumeKey,.45f))*Mathf.Clamp01(settings.musicGain);
            if(settings.music!=null){music.clip=settings.music;music.volume=baseVolume;music.Play();}
            yield return null; // Draw the intro before beginning the asynchronous scene load.
            if(!Application.CanStreamedLevelBeLoaded(settings.homeScene))
            {content.alpha=1;status.text="Chưa có Home trong danh sách scene. Hãy chạy Set Up Icon And Intro.";Debug.LogError(status.text,this);yield break;}
            loading=SceneManager.LoadSceneAsync(settings.homeScene,LoadSceneMode.Single);
            if(loading==null){status.text="Không tải được Home.";yield break;}
            loading.allowSceneActivation=false;
            while(loading.progress<.9f||elapsed<settings.minimumSeconds||displayProgress<.999f)
            {
                elapsed+=Mathf.Min(Time.unscaledDeltaTime,.1f);
                content.alpha=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/settings.fadeInSeconds));
                artwork.rectTransform.localScale=Vector3.one*Mathf.Lerp(1.018f,1,Mathf.Clamp01(elapsed/settings.minimumSeconds));
                float ready=Mathf.Clamp01(loading.progress/.9f);
                displayProgress=Mathf.MoveTowards(displayProgress,ready,Time.unscaledDeltaTime*1.8f);
                SetProgress(displayProgress);AnimateStars();
                if(ready>=1)status.text="SẴN SÀNG PHIÊU LƯU!";
                yield return null;
            }
            SetProgress(1);status.text="VÀO GAME…";
            float fadeTime=0;
            while(fadeTime<settings.fadeOutSeconds)
            {
                fadeTime+=Mathf.Min(Time.unscaledDeltaTime,.1f);
                float t=Mathf.Clamp01(fadeTime/settings.fadeOutSeconds);
                SetFade(Mathf.SmoothStep(0,1,t));music.volume=baseVolume*(1-t);
                yield return null;
            }
            loading.allowSceneActivation=true;
        }
        private void AnimateStars()
        {
            for(int i=0;i<sparkles.Length;i++)
            {float pulse=.5f+.5f*Mathf.Sin(elapsed*3+i*1.7f);sparkles[i].alpha=.15f+.7f*pulse;sparkles[i].transform.localScale=Vector3.one*(.7f+.3f*pulse);}
        }
        private void SetProgress(float value)
        {progressFill.anchorMax=new Vector2(Mathf.Clamp01(value),1);progressLabel.text=Mathf.RoundToInt(value*100)+"%";}
        private void SetFade(float alpha){Color c=fade.color;c.a=alpha;fade.color=c;}
        private void Update(){ApplySafeArea();}
        private void ApplySafeArea()
        {
            if(safeArea==null||Screen.width<=0||Screen.height<=0)return;
            Rect safe=Screen.safeArea;if(safe.width<=0||safe.height<=0)safe=new Rect(0,0,Screen.width,Screen.height);
            safeArea.anchorMin=new Vector2(safe.xMin/Screen.width,safe.yMin/Screen.height);
            safeArea.anchorMax=new Vector2(safe.xMax/Screen.width,safe.yMax/Screen.height);
            safeArea.offsetMin=safeArea.offsetMax=Vector2.zero;
        }
        private void OnApplicationPause(bool paused)
        {if(music==null||music.clip==null)return;if(paused)music.Pause();else music.UnPause();}
        private void OnDestroy(){if(loading!=null&&!loading.isDone)loading.allowSceneActivation=true;}
    }
}
