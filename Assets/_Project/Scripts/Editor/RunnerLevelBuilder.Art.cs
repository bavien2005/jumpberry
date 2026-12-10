using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

namespace PixelAdventure.Editor
{
    public static partial class RunnerLevelBuilder
    {
        static void ImportOrchard()
        {
            string skyPath = Art + "/Orchard Sky.png";
            var sky = (TextureImporter)AssetImporter.GetAtPath(skyPath);
            sky.textureType = TextureImporterType.Sprite; sky.spriteImportMode = SpriteImportMode.Single;
            sky.filterMode = FilterMode.Point; sky.mipmapEnabled = false; sky.textureCompression = TextureImporterCompression.Uncompressed;
            sky.wrapMode = TextureWrapMode.Repeat; sky.maxTextureSize = 2048;
            var settings = new TextureImporterSettings(); sky.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect; sky.SetTextureSettings(settings);
            sky.spritePixelsPerUnit = 941f / 2.7f; sky.SaveAndReimport();
            string path = Art + "/Orchard Props.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true; importer.spritePixelsPerUnit = 256; importer.maxTextureSize = 2048; importer.isReadable = true;
            importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path); Color32[] pixels = texture.GetPixels32();
            var factories = new SpriteDataProviderFactories(); factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
            var old = provider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
            string[] names = { "TreeA", "TreeB", "Windmill", "Bush", "Fence", "Flowers", "Sign", "FinishArch" };
            var rects = new SpriteRect[8]; int split = Mathf.RoundToInt(texture.height * .58f);
            for (int i = 0; i < 8; i++)
            {
                int left = i % 4 * texture.width / 4, right = (i % 4 + 1) * texture.width / 4;
                int bottom = i < 4 ? texture.height - split : 0, top = i < 4 ? texture.height : texture.height - split;
                int minX = right, minY = top, maxX = left, maxY = bottom;
                for (int y = bottom; y < top; y++) for (int x = left; x < right; x++)
                    if (pixels[y * texture.width + x].a > 20) { minX = Mathf.Min(minX,x); minY = Mathf.Min(minY,y); maxX = Mathf.Max(maxX,x); maxY = Mathf.Max(maxY,y); }
                rects[i] = new SpriteRect { name = names[i], rect = new Rect(minX,minY,maxX-minX+1,maxY-minY+1),
                    alignment = SpriteAlignment.Custom, pivot = new Vector2(.5f,0), spriteID = old.TryGetValue(names[i],out GUID id) ? id : GUID.Generate() };
            }
            provider.SetSpriteRects(rects);
            var ids = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            ids.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name,r.spriteID)));
            provider.Apply(); importer.SaveAndReimport();
        }
        static void BuildScenery()
        {
            Transform backdrop = New("Background - editable parallax layers").transform;
            var sky = Sprite("01 - Sky and distant orchard", backdrop, new Vector2(25, 1.3f), AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/Orchard Sky.png"), -60);
            sky.drawMode = SpriteDrawMode.Tiled; sky.size = new Vector2(64,2.7f); sky.tileMode = SpriteTileMode.Continuous;
            Parallax(sky.transform,.9f);
            Transform distant = New("02 - Far orchard and windmills",backdrop).transform; Parallax(distant,.65f);
            for (int i=0;i<15;i++)
            {
                var r=Prop("Distant Tree "+i,distant,i%2==0?"TreeB":"TreeA",new Vector2(i*3.7f-.7f,.08f),1.25f+(i%3)*.08f,-45);
                r.color=new Color(.62f,.88f,.80f,.48f);
            }
            foreach(float x in new[]{3.6f,15.4f,27.3f,39.5f})
            {var r=Prop("Windmill",distant,"Windmill",new Vector2(x,.04f),.65f,-43);r.color=new Color(.8f,.95f,.9f,.8f);}
            Transform trees=New("03 - Near orchard trees",backdrop).transform;Parallax(trees,.38f);
            for(int i=0;i<19;i++)
            {var r=Prop("Orchard Tree "+i,trees,i%2==0?"TreeA":"TreeB",new Vector2(i*2.9f-.8f,-.015f),1.02f+(i%3)*.096f,-32);r.color=new Color(.88f,.98f,.9f,.72f);}
            Transform plants=New("04 - Fences flowers and bushes",backdrop).transform;
            foreach(float x in new[]{.7f,3.5f,8.8f,12.6f,15.1f,20.2f,25.5f,28.6f,34.4f,38.5f,44.4f,47.4f})
            {Prop("Fence",plants,"Fence",new Vector2(x,-.01f),.23f,-8);Prop("Daisies",plants,"Flowers",new Vector2(x+.55f,0),.09f,1);}
            foreach(float x in new[]{.15f,4.5f,8.1f,14.0f,19.8f,24.4f,28.0f,34.8f,38.7f,46.2f,50.5f})
                Prop("Strawberry Bush",plants,"Bush",new Vector2(x,-.015f),.21f,-6);
        }
        static void Parallax(Transform root,float factor)
        {var layer=root.gameObject.AddComponent<PixelAdventure.Gameplay.RunnerParallax>();Set(layer,d=>{Ref(d,"cameraTransform",camera.transform);d.FindProperty("followFactor").floatValue=factor;});}
        static SpriteRenderer Prop(string name,Transform parent,string key,Vector2 position,float height,int order)
        {var r=Sprite(name,parent,position,props[key],order);r.transform.localScale=Vector3.one*(height/r.sprite.bounds.size.y);return r;}
        static GameObject WorldText(string name,Transform parent,Vector2 p,string words,float width,int size)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Canvas));go.transform.SetParent(parent,false);go.transform.position=p;go.transform.localScale=Vector3.one*.002f;
            var rect=go.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(width/.002f,110);
            var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;canvas.overrideSorting=true;canvas.sortingOrder=30;
            var label=new GameObject("Editable Text",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));label.transform.SetParent(go.transform,false);
            var bounds=label.GetComponent<RectTransform>();bounds.anchorMin=Vector2.zero;bounds.anchorMax=Vector2.one;bounds.offsetMin=bounds.offsetMax=Vector2.zero;
            var text=label.GetComponent<Text>();text.font=font;text.text=words;text.fontSize=size;text.alignment=TextAnchor.MiddleCenter;text.color=new Color32(61,34,56,255);text.raycastTarget=false;
            var outline=label.AddComponent<UnityEngine.UI.Outline>();outline.effectColor=new Color32(255,236,186,255);outline.effectDistance=new Vector2(1.5f,-1.5f);
            return go;
        }
        static void Sign(string name,Transform parent,Vector2 p,string words)
        {Prop(name,parent,"Sign",p,.44f,4);WorldText(name+" label",parent,p+Vector2.up*.29f,words,.54f,31);}
        static RuntimeAnimatorController SlideController(PixelAdventure.Gameplay.CharacterAnimations set)
        {
            string path=Animations+"/"+set.name+" Slide.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);if(controller!=null)return controller;
            var clip=new AnimationClip{name="Slide",frameRate=15};
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),new[]{
                new ObjectReferenceKeyframe{time=0,value=set.run[3]},new ObjectReferenceKeyframe{time=.8f,value=set.run[3]}});
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
            AssetDatabase.CreateAsset(clip,Animations+"/"+set.name+" Slide.anim");
            controller=AnimatorController.CreateAnimatorControllerAtPath(path);var state=controller.layers[0].stateMachine.AddState("Slide");state.motion=clip;
            controller.layers[0].stateMachine.defaultState=state;return controller;
        }
        static Sprite WhiteSquare()
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+"/Pixel Square.asset");if(sprite!=null)return sprite;
            var texture=new Texture2D(4,4,TextureFormat.RGBA32,false){name="Pixel White",filterMode=FilterMode.Point};
            texture.SetPixels(Enumerable.Repeat(Color.white,16).ToArray());texture.Apply();AssetDatabase.CreateAsset(texture,Art+"/Pixel White.asset");
            sprite=UnityEngine.Sprite.Create(texture,new Rect(0,0,4,4),Vector2.one*.5f,4,0,SpriteMeshType.FullRect);sprite.name="Pixel Square";
            AssetDatabase.CreateAsset(sprite,Art+"/Pixel Square.asset");return sprite;
        }
        static GameObject WorldConfetti(Transform parent,Vector2 p)
        {
            GameObject root=New("False finish - native confetti animation",parent);root.transform.position=p;
            string path=Animations+"/False Finish Confetti.controller";var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            var clip=new AnimationClip{name="False Finish Confetti",frameRate=30};
            for(int i=0;i<12;i++)
            {
                string name="Paper "+i.ToString("00");float direction=i%2==0?-1:1;
                var r=Sprite(name,root.transform,p,square,16);r.transform.localPosition=Vector3.zero;r.transform.localScale=new Vector3(.018f,.04f,1);
                r.color=i%3==0?new Color(1,.72f,.1f,0):i%3==1?new Color(.4f,.8f,.2f,0):new Color(.9f,.3f,.4f,0);
                clip.SetCurve(name,typeof(Transform),"m_LocalPosition.x",AnimationCurve.Linear(0,0,1,direction*(.24f+i*.025f)));
                clip.SetCurve(name,typeof(Transform),"m_LocalPosition.y",new AnimationCurve(new Keyframe(0,0),new Keyframe(.25f,.25f+i%3*.04f),new Keyframe(1,-.65f)));
                clip.SetCurve(name,typeof(Transform),"localEulerAnglesRaw.z",AnimationCurve.Linear(0,i*21,1,i*21+direction*210));
                clip.SetCurve(name,typeof(SpriteRenderer),"m_Color.a",new AnimationCurve(new Keyframe(0,0),new Keyframe(.05f,1),new Keyframe(.55f,1),new Keyframe(1,0)));
            }
            if(controller==null)
            {
                AssetDatabase.CreateAsset(clip,Animations+"/False Finish Confetti.anim");controller=AnimatorController.CreateAnimatorControllerAtPath(path);
                var state=controller.layers[0].stateMachine.AddState("Burst");state.motion=clip;controller.layers[0].stateMachine.defaultState=state;
            }
            var animator=root.AddComponent<Animator>();animator.runtimeAnimatorController=controller;root.SetActive(false);return root;
        }
        static void Folder(string path)
        {if(AssetDatabase.IsValidFolder(path))return;string parent=path.Substring(0,path.LastIndexOf('/'));Folder(parent);AssetDatabase.CreateFolder(parent,path.Substring(path.LastIndexOf('/')+1));}
    }
}