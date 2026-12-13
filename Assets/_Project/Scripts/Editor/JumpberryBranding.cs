using System;
using System.IO;
using System.Linq;
using PixelAdventure.UI;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static class JumpberryBranding
    {
        public const string IntroPath="Assets/_Project/Scenes/Startup Intro.unity";
        public const string HomePath="Assets/_Project/Scenes/Home.unity";
        public const string SettingsPath="Assets/_Project/Settings/StartupIntroSettings.asset";
        const string Art="Assets/_Project/Art/Branding/";
        const string Music="Assets/_Project/Audio/Music/Jumpberry_Intro_Sting.wav";
        const string FontPath="Assets/_Project/Resources/Fonts & Materials/BeVietnamPro-ExtraBold.ttf";
        static readonly Color Sky=new Color32(21,148,230,255);
        static readonly Color Cream=new Color32(255,232,185,255);

        [MenuItem("Tools/Jumpberry/Branding/Set Up Icon And Intro")]
        public static void SetUp()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||BuildPipeline.isBuildingPlayer)
                throw new InvalidOperationException("Exit Play Mode and wait for builds to finish first.");
            Directory.CreateDirectory("Logs/Branding");
            ImportTexture(Art+"Jumpberry_StartupArtwork.png",true,FilterMode.Point);
            ImportTexture(Art+"Jumpberry_Icon_Original.png",false,FilterMode.Bilinear);
            var icon=ImportTexture(Art+"Jumpberry_Icon_Square.png",false,FilterMode.Bilinear);
            string foreground=Art+"Jumpberry_AdaptiveForeground.png";
            if(!File.Exists(foreground))
            {
                // The approved artwork already contains its scene: render it as one opaque background.
                // A transparent foreground keeps Android's required two-layer adaptive icon valid.
                var clear=new Texture2D(64,64,TextureFormat.RGBA32,false);clear.SetPixels32(new Color32[64*64]);clear.Apply();
                File.WriteAllBytes(foreground,clear.EncodeToPNG());Object.DestroyImmediate(clear);AssetDatabase.ImportAsset(foreground);
            }
            var transparent=ImportTexture(foreground,false,FilterMode.Bilinear);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Any);
            int count=0;
            foreach(var kind in new[]{AndroidPlatformIconKind.Legacy,AndroidPlatformIconKind.Round,AndroidPlatformIconKind.Adaptive})
            {
                var slots=PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android,kind);
                foreach(var slot in slots)
                {
                    if(kind==AndroidPlatformIconKind.Adaptive)slot.SetTextures(transparent,icon);
                    else slot.SetTexture(icon);
                    count++;
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android,kind,slots);
            }
            PlayerSettings.SplashScreen.showUnityLogo=false;
            PlayerSettings.SplashScreen.show=false;
            PlayerSettings.SplashScreen.backgroundColor=Sky;
            var audioImporter=(AudioImporter)AssetImporter.GetAtPath(Music);
            if(audioImporter==null){AssetDatabase.ImportAsset(Music);audioImporter=(AudioImporter)AssetImporter.GetAtPath(Music);}
            audioImporter.forceToMono=true;audioImporter.loadInBackground=false;
            var sample=audioImporter.defaultSampleSettings;sample.loadType=AudioClipLoadType.DecompressOnLoad;
            sample.compressionFormat=AudioCompressionFormat.PCM;audioImporter.defaultSampleSettings=sample;audioImporter.SaveAndReimport();
            var settings=AssetDatabase.LoadAssetAtPath<StartupIntroSettings>(SettingsPath);
            if(settings==null)
            {
                settings=ScriptableObject.CreateInstance<StartupIntroSettings>();
                settings.artwork=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"Jumpberry_StartupArtwork.png");
                settings.music=AssetDatabase.LoadAssetAtPath<AudioClip>(Music);
                AssetDatabase.CreateAsset(settings,SettingsPath);
            }
            if(settings.artwork==null||settings.music==null)throw new InvalidOperationException("Assign artwork and music in StartupIntroSettings.");
            if(!File.Exists(IntroPath))CreateIntroScene(settings);
            var old=EditorBuildSettings.scenes;
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(IntroPath,true),new EditorBuildSettingsScene(HomePath,true)}
                .Concat(old.Where(x=>x.path!=IntroPath&&x.path!=HomePath)).ToArray();
            ExportStoreIcon(icon);
            AssetDatabase.SaveAssets();
            RenderPreview();
            CheckSetup(count);
            Debug.Log("[Jumpberry] Icon + Startup Intro ready. No Play, APK or AAB started.");
        }
        static Texture2D ImportTexture(string path,bool sprite,FilterMode filter)
        {
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=sprite?TextureImporterType.Sprite:TextureImporterType.Default;
            if(sprite)importer.spriteImportMode=SpriteImportMode.Single;
            importer.npotScale=TextureImporterNPOTScale.None;importer.filterMode=filter;
            importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=2048;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static RectTransform Node(string name,Transform parent)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);return rect;
        }
        static void Stretch(RectTransform rect)
        {rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
        static Image Visual(string name,Transform parent,Color color,Sprite sprite=null)
        {
            var image=Node(name,parent).gameObject.AddComponent<Image>();image.color=color;image.sprite=sprite;
            image.raycastTarget=false;return image;
        }
        static Text Label(string name,Transform parent,string value,int size)
        {
            var text=Node(name,parent).gameObject.AddComponent<Text>();text.font=AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            text.text=value;text.fontSize=size;text.color=Cream;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
            var shadow=text.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(.15f,.08f,.11f,.8f);shadow.effectDistance=new Vector2(2,-2);
            return text;
        }
        static void Bounds(RectTransform rect,Vector2 anchor,Vector2 position,Vector2 size)
        {rect.anchorMin=rect.anchorMax=anchor;rect.pivot=Vector2.one*.5f;rect.anchoredPosition=position;rect.sizeDelta=size;}
        static void CreateIntroScene(StartupIntroSettings settings)
        {
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                var root=new GameObject("Jumpberry Startup Intro");var intro=root.AddComponent<StartupIntro>();
                var camera=new GameObject("Intro Camera",typeof(Camera),typeof(AudioListener));camera.transform.SetParent(root.transform,false);
                camera.transform.position=new Vector3(0,0,-10);var cam=camera.GetComponent<Camera>();cam.orthographic=true;
                cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Sky;
                var source=root.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=false;source.spatialBlend=0;
                var canvas=Node("Intro Canvas",root.transform).gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                var scaler=canvas.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
                var backdrop=Visual("Sky Background",canvas.transform,Sky);Stretch(backdrop.rectTransform);
                var safe=Node("Safe Area",canvas.transform);Stretch(safe);
                var content=Node("Animated Content",safe).gameObject.AddComponent<CanvasGroup>();Stretch((RectTransform)content.transform);
                var art=Visual("Startup Artwork",content.transform,Color.white,settings.artwork);Stretch(art.rectTransform);
                art.rectTransform.offsetMin=new Vector2(18,164);art.rectTransform.offsetMax=new Vector2(-18,-12);art.preserveAspect=true;
                var footer=Node("Loading Footer",content.transform);Bounds(footer,new Vector2(.5f,0),new Vector2(0,79),new Vector2(1040,136));
                var status=Label("Load Status",footer,"ĐANG CHUẨN BỊ CHUYẾN PHIÊU LƯU…",27);
                Bounds(status.rectTransform,new Vector2(.5f,1),new Vector2(0,-16),new Vector2(1040,42));
                var frame=Visual("Progress Frame",footer,new Color32(72,30,45,255));
                Bounds(frame.rectTransform,new Vector2(.5f,.5f),new Vector2(-42,0),new Vector2(830,34));
                var track=Visual("Progress Track",frame.transform,new Color32(29,72,113,255));Stretch(track.rectTransform);
                track.rectTransform.offsetMin=new Vector2(5,5);track.rectTransform.offsetMax=new Vector2(-5,-5);
                var fill=Visual("Progress Fill",track.transform,new Color32(169,224,15,255));Stretch(fill.rectTransform);fill.rectTransform.anchorMax=new Vector2(.72f,1);
                var gloss=Visual("Progress Shine",fill.transform,new Color32(224,251,92,255));Stretch(gloss.rectTransform);gloss.rectTransform.anchorMin=new Vector2(0,.64f);
                var percent=Label("Load Percent",footer,"72%",28);
                Bounds(percent.rectTransform,new Vector2(.5f,.5f),new Vector2(438,0),new Vector2(104,44));
                var by=Label("Studio",footer,"VIEN STUDIO",19);by.color=new Color(1,1,1,.72f);
                Bounds(by.rectTransform,new Vector2(.5f,0),new Vector2(0,17),new Vector2(600,28));
                var stars=new CanvasGroup[8];
                Vector2[] spots={new Vector2(.18f,.72f),new Vector2(.52f,.8f),new Vector2(.80f,.76f),new Vector2(.86f,.62f),new Vector2(.43f,.54f),new Vector2(.27f,.39f),new Vector2(.69f,.44f),new Vector2(.61f,.87f)};
                for(int i=0;i<stars.Length;i++)
                {
                    var star=Node("Sparkle "+(i+1),content.transform);star.anchorMin=star.anchorMax=spots[i];star.sizeDelta=new Vector2(26,26);
                    stars[i]=star.gameObject.AddComponent<CanvasGroup>();stars[i].alpha=.55f;
                    var a=Visual("Vertical",star,new Color32(255,244,160,255));Bounds(a.rectTransform,Vector2.one*.5f,Vector2.zero,new Vector2(5,25));
                    var b=Visual("Horizontal",star,Color.white);Bounds(b.rectTransform,Vector2.one*.5f,Vector2.zero,new Vector2(25,5));
                }
                var fade=Visual("Transition Fade",canvas.transform,new Color(0,0,0,0));Stretch(fade.rectTransform);
                intro.Configure(settings,art,content,safe,fill.rectTransform,percent,status,fade,source,stars);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene,IntroPath);
            }
            finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        }
        [MenuItem("Tools/Jumpberry/Branding/Open Intro Scene")]
        public static void OpenIntro()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first.");
            if(!File.Exists(IntroPath))throw new InvalidOperationException("Run Set Up Icon And Intro first.");
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(IntroPath);
        }
        [MenuItem("Tools/Jumpberry/Branding/Check Icon And Intro")]
        public static void CheckSetup()=>CheckSetup(0);
        static void CheckSetup(int slots)
        {
            string[] scenes=EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path).ToArray();
            if(!ValidStartupScenes(scenes)||scenes[0]!=IntroPath)throw new InvalidOperationException("Startup Intro must be first, followed by Home.");
            if(PlayerSettings.SplashScreen.show||PlayerSettings.SplashScreen.showUnityLogo)throw new InvalidOperationException("Unity splash/logo are still enabled.");
            var icons=PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android,AndroidPlatformIconKind.Adaptive);
            if(icons.Length==0||icons.Any(x=>x.GetTexture(0)==null||x.GetTexture(1)==null))throw new InvalidOperationException("Adaptive icon layers are missing.");
            var settings=AssetDatabase.LoadAssetAtPath<StartupIntroSettings>(SettingsPath);
            if(settings==null||settings.artwork==null||settings.music==null)throw new InvalidOperationException("Intro artwork/music are missing.");
            if(!File.Exists("Logs/Branding/IntroPreview.png"))throw new InvalidOperationException("Intro preview has not been rendered.");
            File.WriteAllText("Logs/Branding/Setup.result","PASS: Android icons assigned ("+slots+" slots when setup ran); Unity splash/logo disabled; Startup Intro first; Home present; artwork/music assigned; actual intro preview exported. Native phone launch and audio still need device testing. No APK/AAB built.");
            Debug.Log("[Jumpberry] Icon and intro configuration checks passed.");
        }
        public static bool ValidStartupScenes(string[] scenes)
        {
            if(scenes.Length==0||scenes.Any(x=>!File.Exists(x))||!scenes.Contains(HomePath))return false;
            return scenes[0]==HomePath||(scenes[0]==IntroPath&&scenes.Length>1&&scenes[1]==HomePath);
        }
        static void ExportStoreIcon(Texture2D texture)
        {
            var previous=RenderTexture.active;var target=RenderTexture.GetTemporary(512,512,0,RenderTextureFormat.ARGB32);
            try
            {
                Graphics.Blit(texture,target);RenderTexture.active=target;var copy=new Texture2D(512,512,TextureFormat.RGB24,false);
                copy.ReadPixels(new Rect(0,0,512,512),0,0);copy.Apply();File.WriteAllBytes(Art+"Jumpberry_PlayStore_512.png",copy.EncodeToPNG());Object.DestroyImmediate(copy);
            }
            finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);}
            AssetDatabase.ImportAsset(Art+"Jumpberry_PlayStore_512.png");
        }
        static void RenderPreview()
        {
            var loaded=SceneManager.GetSceneByPath(IntroPath);bool alreadyLoaded=loaded.IsValid()&&loaded.isLoaded;
            if(alreadyLoaded&&loaded.isDirty)throw new InvalidOperationException("Save Startup Intro scene before re-running setup.");
            var scene=alreadyLoaded?loaded:EditorSceneManager.OpenScene(IntroPath,OpenSceneMode.Additive);
            var previous=RenderTexture.active;RenderTexture target=null;Canvas canvas=null;Camera camera=null;CanvasScaler scaler=null;
            RenderMode mode=RenderMode.ScreenSpaceOverlay;Camera oldCamera=null;bool oldScaler=false;
            try
            {
                var root=scene.GetRootGameObjects().Single(x=>x.GetComponent<StartupIntro>()!=null);
                canvas=root.GetComponentInChildren<Canvas>();camera=root.GetComponentInChildren<Camera>();scaler=canvas.GetComponent<CanvasScaler>();
                mode=canvas.renderMode;oldCamera=canvas.worldCamera;oldScaler=scaler.enabled;scaler.enabled=false;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;canvas.scaleFactor=1;
                camera.scene=scene;target=new RenderTexture(1920,1080,24);camera.targetTexture=target;
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
                var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();
                File.WriteAllBytes("Logs/Branding/IntroPreview.png",image.EncodeToPNG());Object.DestroyImmediate(image);
            }
            finally
            {
                RenderTexture.active=previous;if(camera!=null)camera.targetTexture=null;
                if(canvas!=null){canvas.renderMode=mode;canvas.worldCamera=oldCamera;scaler.enabled=oldScaler;}
                if(target!=null){target.Release();Object.DestroyImmediate(target);}
                if(!alreadyLoaded)EditorSceneManager.CloseScene(scene,true);
            }
        }
    }
}
