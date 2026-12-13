using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PixelAdventure.Gameplay;
using PixelAdventure.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static partial class GravityLevelBuilder
    {
        public const string SceneName="Level 01 - Outsmart the Saboteur";
        public const string ScenePath="Assets/_Project/Scenes/Levels/Chapter03/"+SceneName+".unity";
        public const string PlayerPath="Assets/_Project/Prefabs/Gameplay/GravityPlayer.prefab";
        public const string SettingsPath="Assets/_Project/Settings/Chapter3PlayerSettings.asset";
        const string Pack="Assets/Pixel Adventure 1/Assets/";
        const string UI="Assets/_Project/Prefabs/UI/GameplayUI.prefab";
        const string Home="Assets/_Project/Prefabs/UI/HomeMenu.prefab";
        const string Art="Assets/_Project/Art/Environments/GravityOrchard";
        const float Height=2.6f,Length=33.28f;
        static Material material;static Sprite square;static Font font;static Camera camera;
        static Dictionary<string,Tile> tiles;static PlayerController player;static Scene scene;
        static List<GravityBerry> berries;

        [MenuItem("Tools/Jumpberry/Chapter 3/Create Level 1 - Outsmart the Saboteur")]
        public static void Create()=>CreateSaboteurLevel();
        static PlayerMovementSettings EnsureSettings()
        {
            var settings=AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>(SettingsPath);if(settings!=null)return settings;
            settings=ScriptableObject.CreateInstance<PlayerMovementSettings>();Set(settings,d=>{
                d.FindProperty("moveSpeed").floatValue=1.8f;d.FindProperty("jumpSpeed").floatValue=4.8f;d.FindProperty("gravityScale").floatValue=1.3f;
                d.FindProperty("maxFallSpeed").floatValue=5.2f;d.FindProperty("jumpCutMultiplier").floatValue=.65f;
                d.FindProperty("autoRun").boolValue=false;d.FindProperty("allowWallJump").boolValue=false;d.FindProperty("allowDoubleJump").boolValue=false;});
            AssetDatabase.CreateAsset(settings,SettingsPath);return settings;
        }
        static GameObject EnsurePlayer(PlayerMovementSettings settings)
        {
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);if(existing!=null)return existing;
            var sets=AssetDatabase.FindAssets("t:CharacterAnimations",new[]{"Assets/_Project/Animation/Characters"}).Select(g=>AssetDatabase.LoadAssetAtPath<CharacterAnimations>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            var preview=sets.Single(x=>x.characterId=="mask-dude");var root=New("Gravity Player");
            try
            {
                var sr=root.AddComponent<SpriteRenderer>();sr.sprite=preview.idle[0];sr.sharedMaterial=material;sr.sortingOrder=12;
                var body=root.AddComponent<Rigidbody2D>();body.gravityScale=settings.GravityScale;body.freezeRotation=true;body.interpolation=RigidbodyInterpolation2D.Interpolate;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
                var capsule=root.AddComponent<CapsuleCollider2D>();capsule.size=new Vector2(.14f,.24f);capsule.offset=new Vector2(0,-.02f);capsule.sharedMaterial=PhysicsMaterial();
                var actor=root.AddComponent<PlayerController>();actor.Configure(sets,-1.4f);Set(actor,d=>{Ref(d,"movementSettings",settings);d.FindProperty("deathUpperY").floatValue=4.2f;});
                PlayerAnimationSetup.ConfigurePlayer(actor,preview);return PrefabUtility.SaveAsPrefabAsset(root,PlayerPath);
            }
            finally{Object.DestroyImmediate(root);}
        }
        static void Terrain()
        {
            var root=New("Terrain - paintable floor and ceiling").transform;
            Surface("Floor",root,0,false);Surface("Ceiling",root,Height,true);
            foreach(float x in new[]{-.08f,Length+.08f})
            {var wall=New("Boundary wall",root).AddComponent<BoxCollider2D>();wall.transform.position=new Vector2(x,Height*.5f);wall.size=new Vector2(.16f,Height);wall.sharedMaterial=PhysicsMaterial();}
        }
        static void Surface(string name,Transform parent,float y,bool upside)
        {
            var grid=New(name,parent);grid.transform.position=new Vector2(0,y);grid.transform.localScale=new Vector3(1,upside?-1:1,1);
            grid.AddComponent<Grid>().cellSize=new Vector3(.16f,.16f,1);
            var map=New("Terrain tiles - edit here",grid.transform).AddComponent<Tilemap>();var sr=map.gameObject.AddComponent<TilemapRenderer>();sr.sharedMaterial=material;
            if(upside)map.color=new Color(.83f,.72f,1,1);
            for(int x=0;x<208;x++)for(int row=-4;row<0;row++)map.SetTile(new Vector3Int(x,row,0),tiles["Green Grass 07-"+(row==-1?"00":row==-4?"02":"01")]);
            var box=grid.AddComponent<BoxCollider2D>();box.offset=new Vector2(Length*.5f,-.32f);box.size=new Vector2(Length,.64f);box.sharedMaterial=PhysicsMaterial();
        }
        static void SpikeBed(Transform parent,string name,float start,float end,bool ceiling)
        {
            var group=New(name,parent).transform;var image=Frames("Traps/Spikes/Idle.png").First();
            for(float x=start+.08f;x<end;x+=.16f)
            {
                var sr=Sprite("Spike",group,new Vector2(x,ceiling?Height-.08f:.08f),image,7);sr.flipY=ceiling;
                var box=sr.gameObject.AddComponent<BoxCollider2D>();box.isTrigger=true;box.size=new Vector2(.115f,.10f);
                sr.gameObject.AddComponent<GameplayHazard>();
            }
        }
        static void Block(string name,Transform parent,Vector2 p,Vector2 size)
        {
            var block=New(name,parent);block.transform.position=p;var box=block.AddComponent<BoxCollider2D>();box.size=size;box.sharedMaterial=PhysicsMaterial();
            Quad("Wood block",block.transform,p,size,new Color32(170,108,60,255),4);
            Quad("Light edge",block.transform,p+Vector2.up*(size.y*.5f-.025f),new Vector2(size.x,.04f),new Color32(244,195,101,255),5);
        }
        static void Saw(Transform parent)
        {
            var group=New("Optional fruit saw - walking underneath is safe",parent).transform;
            var a=New("Lower waypoint",group).transform;a.position=new Vector2(22.8f,.96f);
            var b=New("Upper waypoint",group).transform;b.position=new Vector2(22.8f,1.85f);
            Quad("Guide rail",group,new Vector2(22.8f,1.4f),new Vector2(.035f,.94f),new Color32(115,113,145,255),3);
            var sr=Sprite("Moving saw",group,a.position,Frames("Traps/Saw/On (38x38).png").First(),8);
            sr.gameObject.AddComponent<SpriteAnimation>().Play(Frames("Traps/Saw/On (38x38).png"));
            var body=sr.gameObject.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.interpolation=RigidbodyInterpolation2D.Interpolate;
            var circle=sr.gameObject.AddComponent<CircleCollider2D>();circle.radius=.16f;circle.isTrigger=true;sr.gameObject.AddComponent<GameplayHazard>();
            sr.gameObject.AddComponent<GravityPatrol>().Configure(body,a,b,player);
        }
        static void Berry(Transform parent,string name,Vector2 p,bool up,string purpose)
        {
            var sr=Sprite(name,parent,p,Frames("Items/Fruits/Strawberry.png").First(),10);sr.color=new Color(1,.2f,1,1);sr.transform.localScale=Vector3.one*1.25f;
            var glow=Sprite("Purple aura",sr.transform,p,sr.sprite,9);glow.transform.localScale=Vector3.one*1.45f;glow.color=new Color(.8f,.25f,1,.22f);
            var circle=sr.gameObject.AddComponent<CircleCollider2D>();circle.isTrigger=true;circle.radius=name.StartsWith("F -",StringComparison.Ordinal)?.22f:.17f;
            var berry=sr.gameObject.AddComponent<GravityBerry>();berry.Configure(up,sr,glow,purpose);berries.Add(berry);
            // Arrow points toward the target surface and is editable geometry, not an ambiguous font glyph.
            float y=up?p.y+.43f:p.y-.43f;float sign=up?1:-1;
            Quad("Arrow stem",sr.transform,new Vector2(p.x,y),new Vector2(.035f,.18f),new Color32(241,204,255,255),11);
            var left=Quad("Arrow left",sr.transform,new Vector2(p.x-.045f,y+sign*.055f),new Vector2(.035f,.13f),new Color32(241,204,255,255),11);left.transform.rotation=Quaternion.Euler(0,0,-sign*42);
            var right=Quad("Arrow right",sr.transform,new Vector2(p.x+.045f,y+sign*.055f),new Vector2(.035f,.13f),new Color32(241,204,255,255),11);right.transform.rotation=Quaternion.Euler(0,0,sign*42);
        }
        static void Fruit(Transform parent,Vector2 p,int index)
        {
            var sr=Sprite("Fruit "+(index+1),parent,p,Frames("Items/Fruits/Cherries.png").First(),8);
            sr.gameObject.AddComponent<SpriteAnimation>().Play(Frames("Items/Fruits/Cherries.png"));
            var circle=sr.gameObject.AddComponent<CircleCollider2D>();circle.isTrigger=true;circle.radius=.065f;
            sr.gameObject.AddComponent<FruitPickup>().Configure(Frames("Items/Fruits/Collected.png"));
        }
        static void AddGravityBadge(GameObject ui)
        {
            var canvas=ui.GetComponentsInChildren<Canvas>(true).First(x=>x.renderMode==RenderMode.ScreenSpaceOverlay);
            var go=new GameObject("Gravity Direction - editable HUD",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));go.transform.SetParent(canvas.transform,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=Vector2.one*.5f;rect.anchoredPosition=new Vector2(0,-145);rect.sizeDelta=new Vector2(680,50);
            var text=go.GetComponent<Text>();text.font=font;text.fontSize=30;text.alignment=TextAnchor.MiddleCenter;text.color=new Color32(225,255,158,255);text.text="TRỌNG LỰC: XUỐNG SÀN";text.raycastTarget=false;
            var outline=go.AddComponent<Outline>();outline.effectColor=new Color32(25,15,50,255);outline.effectDistance=new Vector2(2,-2);
            go.AddComponent<GravityFeedback>().Configure(player,text);
        }
        static void Scenery()
        {
            var root=New("Twilight orchard - editable scenery").transform;
            var sky=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Environments/Orchard/Orchard Sky.png").OfType<Sprite>().FirstOrDefault();
            if(sky!=null){var sr=Sprite("Orchard at twilight",root,new Vector2(Length*.5f,1.3f),sky,-20);sr.transform.localScale=new Vector3((Length+8)/sky.bounds.size.x,5/sky.bounds.size.y,1);sr.color=new Color(.42f,.48f,.78f,1);}
            else Quad("Twilight backdrop",root,new Vector2(Length*.5f,1.3f),new Vector2(Length+8,5),new Color32(35,48,91,255),-20);
            var props=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Environments/Orchard/Orchard Props.png").OfType<Sprite>().ToArray();
            var tree=props.FirstOrDefault(x=>x.name.IndexOf("Tree",StringComparison.OrdinalIgnoreCase)>=0);
            if(tree!=null)for(int i=0;i<12;i++){var sr=Sprite("Distant orchard tree "+i,root,new Vector2(i*3-.4f,.9f),tree,-10);sr.color=new Color(.32f,.3f,.52f,.65f);sr.transform.localScale=Vector3.one*(1.1f+(i%3)*.2f);}
            for(int i=0;i<38;i++)Quad("Firefly "+i,root,new Vector2(.6f+i*.85f, .6f+(i*7%19)*.085f),new Vector2(.025f,.025f),new Color32(221,249,156,150),-8);
        }
        static GameObject Sign(string name,Transform parent,Vector2 p,string message,float width)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Canvas));go.transform.SetParent(parent,false);go.transform.position=p;go.transform.localScale=Vector3.one*.0035f;
            var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;canvas.overrideSorting=true;canvas.sortingOrder=25;
            var rect=go.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(width/.0035f,100);
            var textObject=new GameObject("Text",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));textObject.transform.SetParent(go.transform,false);
            var textRect=textObject.GetComponent<RectTransform>();textRect.anchorMin=Vector2.zero;textRect.anchorMax=Vector2.one;textRect.offsetMin=textRect.offsetMax=Vector2.zero;
            var text=textObject.GetComponent<Text>();text.font=font;text.fontSize=34;text.color=new Color32(255,238,184,255);text.alignment=TextAnchor.MiddleCenter;text.text=message;text.raycastTarget=false;
            var outline=textObject.AddComponent<Outline>();outline.effectColor=new Color32(36,17,50,255);outline.effectDistance=new Vector2(2,-2);return go;
        }
        static void Wire()
        {
            var home=PrefabUtility.LoadPrefabContents(Home);
            try
            {
                var data=new SerializedObject(home.GetComponent<HomeMenuController>());var levels=data.FindProperty("chapters").GetArrayElementAtIndex(2).FindPropertyRelative("levelScenes");
                if(levels.arraySize<6)levels.arraySize=6;levels.GetArrayElementAtIndex(0).stringValue=SceneName;
                data.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(home,Home);
            }
            finally{PrefabUtility.UnloadPrefabContents(home);}
            var list=EditorBuildSettings.scenes.Select(s=>s.path==LegacyGravityPath?new EditorBuildSettingsScene(ScenePath,s.enabled):s).ToList();var index=list.FindIndex(s=>s.path==ScenePath);
            if(index<0)list.Add(new EditorBuildSettingsScene(ScenePath,true));else list[index]=new EditorBuildSettingsScene(ScenePath,true);
            EditorBuildSettings.scenes=list.ToArray();
        }
        static void ValidateScene(Scene current)
        {
            if(Components<SaboteurGoal>(current).Length==1){ValidateSaboteurScene(current);return;}
            T[] Find<T>() where T:Component=>current.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
            if(Find<PlayerController>().Length!=1||Find<ChapterRun>().Length!=1||Find<GameplayLevel>().Length!=1)throw new InvalidOperationException("Expected one player, gameplay level and shared UI.");
            var orbs=Find<GravityBerry>();if(orbs.Length!=6||orbs.Count(x=>x.TargetInverted)!=3)throw new InvalidOperationException("Expected 3 UP and 3 DOWN berries.");
            if(Find<FruitPickup>().Length!=20||Find<GravityLevelGoal>().Length!=1)throw new InvalidOperationException("Fruit count or exit is wrong.");
            if(Find<RunnerMotor>().Length!=0)throw new InvalidOperationException("Chapter 3 must use manual movement, not RunnerMotor.");
            foreach(var root in current.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)throw new InvalidOperationException("Missing script: "+t.name);
        }
        [MenuItem("Tools/Jumpberry/Chapter 3/Check Level 1 Without Playing")]
        public static void CheckExisting()
        {
            var current=SceneManager.GetSceneByPath(ScenePath);bool open=current.IsValid()&&current.isLoaded;
            if(!open)current=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try{ValidateSaboteurScene(current);CheckSaboteurRules();}finally{if(!open)EditorSceneManager.CloseScene(current,true);}
            Directory.CreateDirectory("Logs/Chapter3Saboteur");
            File.WriteAllText("Logs/Chapter3Saboteur/Checks.result","PASS: committed targets cannot track a dodge, three mandatory hammer gates, follow-up attacks, no tutorial text, shared gameplay UI and serialized references checked. Manual playthrough remains; no Play Mode or Android build.");
        }
        static void RenderOverview(Scene current)
        {
            var previous=RenderTexture.active;var target=new RenderTexture(3200,600,24);var position=camera.transform.position;float size=camera.orthographicSize;
            ulong originalMask=EditorSceneManager.GetSceneCullingMask(current),cameraMask=camera.overrideSceneCullingMask;
            ulong isolatedMask=EditorSceneManager.CalculateAvailableSceneCullingMask();EditorSceneManager.SetSceneCullingMask(current,isolatedMask);camera.overrideSceneCullingMask=isolatedMask;
            try
            {
                camera.scene=current;camera.targetTexture=target;camera.transform.position=new Vector3(Length*.5f,1.3f,-10);camera.orthographicSize=3.12f;
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
                var texture=new Texture2D(3200,600,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,3200,600),0,0);texture.Apply();
                File.WriteAllBytes("Logs/Chapter3Gravity/Overview.png",texture.EncodeToPNG());Object.DestroyImmediate(texture);
            }
            finally{EditorSceneManager.SetSceneCullingMask(current,originalMask);camera.overrideSceneCullingMask=cameraMask;RenderTexture.active=previous;camera.targetTexture=null;camera.transform.position=position;camera.orthographicSize=size;target.Release();Object.DestroyImmediate(target);}
        }
        static Sprite Square()
        {
            string path=Art+"/Pixel.png";
            if(!File.Exists(path)){var t=new Texture2D(1,1,TextureFormat.RGBA32,false);t.SetPixel(0,0,Color.white);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);}
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=1;importer.filterMode=FilterMode.Point;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.mipmapEnabled=false;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static Sprite[] Frames(string path)=>AssetDatabase.LoadAllAssetsAtPath(Pack+path).OfType<Sprite>().OrderBy(x=>x.rect.x).ToArray();
        static GameObject New(string name,Transform parent=null){var go=new GameObject(name);if(parent!=null)go.transform.SetParent(parent,false);return go;}
        static SpriteRenderer Sprite(string name,Transform parent,Vector2 p,Sprite image,int order)
        {var sr=New(name,parent).AddComponent<SpriteRenderer>();sr.transform.position=p;sr.sprite=image;sr.sharedMaterial=material;sr.sortingOrder=order;return sr;}
        static SpriteRenderer Quad(string name,Transform parent,Vector2 p,Vector2 size,Color color,int order)
        {var sr=Sprite(name,parent,p,square,order);sr.transform.localScale=new Vector3(size.x,size.y,1);sr.color=color;return sr;}
        static PhysicsMaterial2D PhysicsMaterial()=>AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/_Project/Settings/PlayerPhysics.physicsMaterial2D");
        static void Set(Object target,Action<SerializedObject> edit){var data=new SerializedObject(target);edit(data);data.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(target);}
        static void Ref(SerializedObject data,string name,Object value)=>data.FindProperty(name).objectReferenceValue=value;
        static void Folder(string path){if(AssetDatabase.IsValidFolder(path))return;int i=path.LastIndexOf('/');Folder(path.Substring(0,i));AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1));}
    }
    [InitializeOnLoad]
    static class GravityLevelImport
    {
        const string Request="Logs/Chapter3Gravity/Create.command";
        static GravityLevelImport(){EditorApplication.delayCall+=Run;}
        static void Run()
        {
            if(!File.Exists(Request)||File.Exists("Logs/Chapter3Expansion/Create.command"))return;
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=Run;return;}
            try{GravityLevelBuilder.Create();File.Delete(Request);}
            catch(Exception e){File.WriteAllText("Logs/Chapter3Gravity/Build.result","FAIL: "+e);Debug.LogException(e);}
        }
    }
}
