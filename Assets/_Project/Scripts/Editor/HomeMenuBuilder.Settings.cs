using System;
using System.IO;
using PixelAdventure.Audio;
using PixelAdventure.UI;
using PixelAdventure.Monetization;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static partial class HomeMenuBuilder
    {
        [MenuItem("Tools/Jumpberry/UI/Set Up Home Settings")]
        public static void SetUpHomeSettings()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first.");
            LoadResultsResources();
            var home=PrefabUtility.LoadPrefabContents(HomeMenuPrefabPath);
            try
            {
                ConfigureHomeSettings(home);
                var settings=home.GetComponent<HomeSettingsPanel>();
                var data=new SerializedObject(settings);
                foreach(string field in new[]{"panel","openButton","closeButton","closeIcon","policyButton","music","effects","musicPercent","effectsPercent"})
                    if(data.FindProperty(field).objectReferenceValue==null)throw new InvalidOperationException("Missing settings reference: "+field);
                foreach(var slider in home.GetComponentsInChildren<Slider>(true))
                    if(slider.transform.IsChildOf(((GameObject)data.FindProperty("panel").objectReferenceValue).transform)&&
                        (slider.handleRect==null||slider.fillRect==null))throw new InvalidOperationException("Incomplete audio slider.");
                var overlay=(GameObject)data.FindProperty("panel").objectReferenceValue;
                foreach(var image in overlay.GetComponentsInChildren<Image>(true))
                    if(image.sprite==resultFrame||image.sprite==resultHeader||image.sprite==resultGreen)
                        throw new InvalidOperationException("Settings must not use artwork with baked-in labels: "+image.name);
                PrefabUtility.SaveAsPrefabAsset(home,HomeMenuPrefabPath);
                AssetDatabase.SaveAssets();
                RenderHomeSettingsPreview(home,overlay);
                Directory.CreateDirectory("Logs/HomeSettings");
                File.WriteAllText("Logs/HomeSettings/Setup.result","PASS: clean text-free pixel frames; Home gear/settings panel; 2 audio sliders; policy/X/Close; 9 assigned references; no ad privacy choices button. Actual UI previews exported to Logs/HomeSettings. No Play or APK/AAB build.");
                Debug.Log("[Jumpberry] Home settings ready. Press Play to inspect; no build started.");
            }
            finally{audio=null;PrefabUtility.UnloadPrefabContents(home);}
        }
        private static void ConfigureHomeSettings(GameObject home)
        {
            var menu=home.GetComponent<HomeMenuController>();
            var manager=home.GetComponentInChildren<AudioManager>(true);audio=manager!=null?manager.EffectsSource:null;
            var oldPrivacy=home.GetComponent<JumpberryPrivacyMenu>();
            if(oldPrivacy!=null)Object.DestroyImmediate(oldPrivacy);
            var footer=menu.homePage.transform.Find("Privacy Footer");
            if(footer!=null)Object.DestroyImmediate(footer.gameObject);
            var existing=menu.homePage.transform.Find("Settings Overlay");
            if(existing!=null)Object.DestroyImmediate(existing.gameObject);
            var oldGear=menu.homePage.transform.Find("Settings Gear");
            if(oldGear!=null)Object.DestroyImmediate(oldGear.gameObject);
            var gear=SolidButton("Settings Gear",menu.homePage.transform,new Rect(1550,14,94,90),"");
            StyleSettingsButton(gear,"Red",31);
            var gearArt=gear.transform.Find("Artwork").GetComponent<Image>();
            Image("Gear Icon",gearArt.transform,new Rect(21,19,52,52),SettingsIcon("Gear"));
            var shade=Solid("Settings Overlay",menu.homePage.transform,new Rect(0,0,1672,941),new Color(0.10f,.055f,.08f,.64f));
            Stretch(shade.rectTransform);shade.raycastTarget=true;
            var body=Image("Settings Panel",shade.transform,new Rect(476,144,720,660),SettingsFrame("Paper"));
            body.type=UnityEngine.UI.Image.Type.Sliced;body.raycastTarget=true;
            var heading=Image("Settings Heading",body.transform,new Rect(140,-34,440,94),SettingsFrame("Red"));
            heading.type=UnityEngine.UI.Image.Type.Sliced;
            Text("Settings Title",heading.transform,new Rect(18,5,404,79),"CÀI ĐẶT",43,Cream);
            var x=SolidButton("Close Settings X",body.transform,new Rect(625,24,66,66),"X");
            StyleSettingsButton(x,"Red",34);
            x.GetComponentInChildren<Text>().color=Cream;
            Image("Music Icon",body.transform,new Rect(48,141,70,70),SettingsIcon("Music"));
            Image("Effects Icon",body.transform,new Rect(48,285,70,70),SettingsIcon("Speaker"));
            Text("Music Label",body.transform,new Rect(142,111,380,48),"NHẠC NỀN",31,Ink).alignment=TextAnchor.MiddleLeft;
            Text("Effects Label",body.transform,new Rect(142,255,380,48),"HIỆU ỨNG",31,Ink).alignment=TextAnchor.MiddleLeft;
            Text mp,ep;
            var music=SettingsSlider(body.transform,"Music Volume",new Rect(142,165,390,56),out mp);
            var effects=SettingsSlider(body.transform,"Effects Volume",new Rect(142,309,390,56),out ep);
            music.SetValueWithoutNotify(manager!=null?manager.MusicVolume:.45f);
            effects.SetValueWithoutNotify(manager!=null?manager.EffectsVolume:.65f);
            mp.text=Mathf.RoundToInt(music.value*100)+"%";ep.text=Mathf.RoundToInt(effects.value*100)+"%";
            Solid("Divider",body.transform,new Rect(48,407,624,3),new Color32(181,130,108,255));
            var policy=SolidButton("Privacy Policy",body.transform,new Rect(48,446,624,77),"CHÍNH SÁCH QUYỀN RIÊNG TƯ");
            StyleSettingsButton(policy,"Paper",25);
            var close=SolidButton("Close Settings",body.transform,new Rect(140,555,440,79),"ĐÓNG");
            StyleSettingsButton(close,"Green",34);
            var component=home.GetComponent<HomeSettingsPanel>()??home.AddComponent<HomeSettingsPanel>();
            component.Configure(shade.gameObject,gear,close,x,policy,music,effects,mp,ep);
            shade.gameObject.SetActive(false);EditorUtility.SetDirty(component);
        }
        private static void StyleSettingsButton(Button button,string theme,int textSize)
        {
            var visual=button.transform.Find("Artwork").GetComponent<Image>();
            var outline=visual.GetComponent<UnityEngine.UI.Outline>();
            if(outline!=null)Object.DestroyImmediate(outline);
            Stretch(visual.rectTransform);visual.rectTransform.pivot=Vector2.one*.5f;
            visual.sprite=SettingsFrame(theme);visual.type=UnityEngine.UI.Image.Type.Sliced;visual.color=Color.white;
            var label=button.GetComponentInChildren<Text>(true);
            Stretch(label.rectTransform);label.rectTransform.offsetMin=new Vector2(18,0);label.rectTransform.offsetMax=new Vector2(-18,0);
            label.color=theme=="Paper"?Ink:Cream;label.fontSize=textSize;
            button.targetGraphic=visual;
        }
        // Dedicated code-drawn UI frames. These textures contain no glyphs or chapter labels.
        private static Sprite SettingsFrame(string theme)
        {
            const string folder="Assets/_Project/Art/UI/Settings";Folder(folder);
            string path=folder+"/Clean"+theme+"Frame.png";
            if(!File.Exists(path))
            {
                const int n=64;var texture=new Texture2D(n,n,TextureFormat.RGBA32,false);
                var pixels=new Color32[n*n];
                Color32 light=theme=="Red"?new Color32(189,91,62,255):theme=="Green"?new Color32(175,219,31,255):new Color32(255,232,192,255);
                Color32 dark=theme=="Red"?new Color32(132,47,48,255):theme=="Green"?new Color32(103,150,4,255):new Color32(246,207,153,255);
                bool Inside(int x,int y,int inset)
                {
                    int a=x-inset,b=y-inset,size=n-inset*2;
                    return a>=0&&b>=0&&a<size&&b<size&&
                        !(a<6&&b<6&&a+b<6)&&!(a<6&&b>=size-6&&a+size-1-b<6)&&
                        !(a>=size-6&&b<6&&size-1-a+b<6)&&!(a>=size-6&&b>=size-6&&size-1-a+size-1-b<6);
                }
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                {
                    Color32 c=new Color32(0,0,0,0);
                    if(Inside(x,y,0))c=(Color32)Ink;
                    if(Inside(x,y,2))c=new Color32(145,83,61,255);
                    if(Inside(x,y,3))c=light;
                    if(Inside(x,y,5))c=(Color32)Ink;
                    if(Inside(x,y,6))c=(Color32)Color.Lerp(dark,light,(float)y/(n-1));
                    pixels[y*n+x]=c;
                }
                texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer.textureType!=TextureImporterType.Sprite||importer.spriteBorder!=new Vector4(12,12,12,12))
            {
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.spriteBorder=new Vector4(12,12,12,12);importer.spritePixelsPerUnit=100;
                importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        private static void RenderHomeSettingsPreview(GameObject home,GameObject overlay)
        {
            var canvas=home.GetComponentInChildren<Canvas>(true);
            var layout=home.GetComponentInChildren<HomeMenuLayout>(true);
            if(layout!=null)
            {
                layout.enabled=false;
                layout.safeArea.anchorMin=Vector2.zero;layout.safeArea.anchorMax=Vector2.one;
                layout.safeArea.offsetMin=layout.safeArea.offsetMax=Vector2.zero;
                layout.design.localScale=Vector3.one;
            }
            foreach(var nested in home.GetComponentsInChildren<Canvas>(true))
                if(nested!=canvas)nested.gameObject.SetActive(false);
            var scaler=canvas.GetComponent<CanvasScaler>();if(scaler!=null)scaler.enabled=false;
            var cameraObject=new GameObject("Settings Preview Camera");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject,home.scene);
            var camera=cameraObject.AddComponent<Camera>();camera.enabled=false;camera.scene=home.scene;
            camera.transform.position=new Vector3(0,0,-10);camera.orthographic=true;camera.orthographicSize=941f/2;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.14f,.09f,.11f,1);
            camera.nearClipPlane=.01f;camera.farClipPlane=100;
            var target=new RenderTexture(1672,941,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            try
            {
                camera.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=camera;canvas.planeDistance=1;canvas.scaleFactor=1;
                Directory.CreateDirectory("Logs/HomeSettings");
                foreach(bool open in new[]{false,true})
                {
                    overlay.SetActive(open);Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
                    var image=new Texture2D(1672,941,TextureFormat.RGB24,false);
                    image.ReadPixels(new Rect(0,0,1672,941),0,0);image.Apply();
                    File.WriteAllBytes("Logs/HomeSettings/"+(open?"SettingsOpen":"SettingsClosed")+".png",image.EncodeToPNG());
                    Object.DestroyImmediate(image);
                }
            }
            finally
            {
                overlay.SetActive(false);RenderTexture.active=previous;camera.targetTexture=null;
                target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(cameraObject);
            }
        }
        private static Slider SettingsSlider(Transform parent,string name,Rect bounds,out Text percent)
        {
            var root=Rect(name,parent,bounds);
            // Large transparent target remains usable on a phone; the visible track stays slim.
            var hit=root.gameObject.AddComponent<Image>();hit.color=Color.clear;
            var track=Solid("Track",root,new Rect(0,16,bounds.width,24),new Color32(172,139,116,255));
            Outline(track.gameObject,Ink,new Vector2(2,-2));
            var fillArea=Rect("Fill Area",root,new Rect(0,16,bounds.width,24));
            var fill=Solid("Fill",fillArea,new Rect(0,0,bounds.width,24),new Color32(154,207,8,255));Stretch(fill.rectTransform);
            var handleArea=Rect("Handle Area",root,new Rect(0,0,bounds.width,56));
            var handle=Image("Handle",handleArea,new Rect(0,3,46,50),SettingsFrame("Paper"));handle.type=UnityEngine.UI.Image.Type.Sliced;
            var slider=root.gameObject.AddComponent<Slider>();slider.minValue=0;slider.maxValue=1;
            slider.wholeNumbers=false;slider.fillRect=fill.rectTransform;slider.handleRect=handle.rectTransform;
            slider.targetGraphic=handle;slider.direction=Slider.Direction.LeftToRight;
            handle.rectTransform.sizeDelta=new Vector2(46,-6);handle.rectTransform.anchoredPosition=Vector2.zero;
            slider.navigation=new Navigation{mode=Navigation.Mode.Automatic};
            percent=Text(name+" Percent",parent,new Rect(bounds.x+bounds.width+23,bounds.y,96,56),"",29,Ink);
            return slider;
        }
        private static Sprite SettingsIcon(string kind)
        {
            const string folder="Assets/_Project/Art/UI/Settings";Folder(folder);
            string path=folder+"/"+kind+".png";
            if(!File.Exists(path))
            {
                const int n=64;var texture=new Texture2D(n,n,TextureFormat.RGBA32,false);
                var pixels=new Color32[n*n];var mask=new bool[n*n];
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                {
                    float dx=x-31.5f,dy=y-31.5f,r=Mathf.Sqrt(dx*dx+dy*dy);
                    if(kind=="Gear")
                    {
                        float a=Mathf.Atan2(dy,dx);float rim=Mathf.Cos(a*8)>.30f?29:23;
                        mask[y*n+x]=r>11&&r<rim;
                    }
                    else if(kind=="Music")
                        mask[y*n+x]=(x>=18&&x<23&&y>=17&&y<48)||(x>=43&&x<48&&y>=23&&y<54)||
                            (x>=20&&x<46&&y>=43+(x-20)/4&&y<51+(x-20)/4)||
                            ((x-13)*(x-13)/100f+(y-16)*(y-16)/49f<1)||((x-38)*(x-38)/100f+(y-22)*(y-22)/49f<1);
                    else
                        mask[y*n+x]=(x>=8&&x<19&&y>=23&&y<41)||(x>=19&&x<=32&&Mathf.Abs(y-32)<=x-10)||
                            (dx>6&&r>18&&r<22&&Mathf.Abs(dy)<16)||(dx>14&&r>27&&r<30&&Mathf.Abs(dy)<23);
                }
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                {
                    bool edge=false;
                    if(!mask[y*n+x])for(int yy=Mathf.Max(0,y-2);yy<=Mathf.Min(n-1,y+2);yy++)for(int xx=Mathf.Max(0,x-2);xx<=Mathf.Min(n-1,x+2);xx++)edge|=mask[yy*n+xx];
                    pixels[y*n+x]=mask[y*n+x]?(kind=="Gear"?(Color32)Cream:new Color32(176,78,46,255)):edge?(Color32)Ink:new Color32(0,0,0,0);
                }
                texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer.textureType!=TextureImporterType.Sprite||importer.filterMode!=FilterMode.Point)
            {importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();}
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
    [InitializeOnLoad]
    internal static class HomeSettingsImport
    {
        private const string Request="Logs/HomeSettings/Setup.command";
        static HomeSettingsImport(){EditorApplication.delayCall+=Run;}
        private static void Run()
        {
            if(!File.Exists(Request))return;
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)
            {EditorApplication.delayCall+=Run;return;}
            try{HomeMenuBuilder.SetUpHomeSettings();File.Delete(Request);}
            catch(Exception e){File.WriteAllText("Logs/HomeSettings/Setup.result","FAIL: "+e);Debug.LogException(e);}
        }
    }
}
