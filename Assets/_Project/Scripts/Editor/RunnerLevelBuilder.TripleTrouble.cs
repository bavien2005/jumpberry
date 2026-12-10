using System;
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

namespace PixelAdventure.Editor
{
    public static partial class RunnerLevelBuilder
    {
        public const string TripleSceneName = "Level 05 - Triple Trouble";
        public const string TripleScenePath = "Assets/_Project/Scenes/Levels/Chapter02/" + TripleSceneName + ".unity";

        [MenuItem("Tools/Jumpberry/Chapter 2/Create Level 5 - Triple Trouble")]
        public static void BuildTripleTrouble()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            if (EditorSceneManager.GetSceneManagerSetup().Any(s => SceneManager.GetSceneByPath(s.path).isDirty))
                throw new InvalidOperationException("Save your scene with Ctrl+S before creating Level 5.");
            if (File.Exists(TripleScenePath)) { WireChapter(); Debug.Log("Kept existing Level 5, including your edits."); return; }
            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Resources/Fonts & Materials/BeVietnamPro-ExtraBold.ttf");
            material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("9dfc825aed78fcd4ba02077103263b40"));
            tiles = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Tilemaps/Pixel Adventure Maps/Terrain Tiles.asset").OfType<Tile>().ToDictionary(t => t.name);
            props = AssetDatabase.LoadAllAssetsAtPath(Art + "/Orchard Props.png").OfType<Sprite>().ToDictionary(s => s.name);
            square = WhiteSquare();
            Scene original = SceneManager.GetActiveScene();
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            bool saved = false;
            try
            {
                var cam = New("Main Camera"); cam.tag = "MainCamera";
                camera = cam.AddComponent<Camera>(); cam.AddComponent<AudioListener>();
                camera.orthographic = true; camera.orthographicSize = 1.2f;
                camera.allowHDR = camera.allowMSAA = false; camera.backgroundColor = new Color32(177,201,218,255);
                cam.transform.position = new Vector3(2.23f,.35f,-10);
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath),scene);
                actor.name = "Runner Player"; actor.transform.position = new Vector3(1.28f,.14f,0);
                player = actor.GetComponent<PlayerController>();
                Set(cam.AddComponent<RunnerCamera>(), d => { Ref(d,"target",actor.transform); d.FindProperty("maximumX").floatValue=33.5f; });
                var scenery = New("Simple blue backdrop - editable").transform;
                var backdrop = Sprite("Blue backdrop",scenery,new Vector2(24,.35f),Frames("Background/Blue.png")[0],-100);
                // Repeat ordinary sprites: no changes to the shared texture importer.
                float tileWidth = backdrop.sprite.bounds.size.x;
                backdrop.transform.position=new Vector2(-tileWidth,.35f);
                for(float x=0;x<55;x+=tileWidth) Sprite("Backdrop tile",scenery,new Vector2(x,.35f),backdrop.sprite,-100);
                // Backdrop sprite is one tile high; stretch only vertically for full camera coverage.
                foreach(var r in scenery.GetComponentsInChildren<SpriteRenderer>())
                    r.transform.localScale=new Vector3(1,4/r.sprite.bounds.size.y,1);
                BuildExpansionGround(new[]{new Vector2Int(84,94),new Vector2Int(157,160)},false);
                var traps = New("Three deterministic triple-troll chains").transform;
                TripleCrate(traps);
                DoubleBridge(traps);
                var bridgeGroup = traps.Find("02 - Jump, land, jump again");
                bridgeGroup.name = "02 - Jump - jump - slide";
                TripleHighSaw(bridgeGroup);
                TriplePress(traps);

                var positions = new[]{new Vector2(3,.18f),new Vector2(4.5f,.18f),new Vector2(6.5f,.62f),
                    new Vector2(8.5f,.065f),new Vector2(10.2f,.62f),new Vector2(11.8f,.18f),
                    new Vector2(13.8f,.6f),new Vector2(14.9f,.6f),new Vector2(16.9f,.065f),
                    new Vector2(18.5f,.18f),new Vector2(20.2f,.18f),new Vector2(21.5f,.18f),
                    new Vector2(23.5f,.065f),new Vector2(25.4f,.62f),new Vector2(26.7f,.62f),
                    new Vector2(28.4f,.18f),new Vector2(30,.18f),new Vector2(31.5f,.18f)};
                var fruits=New("Optional fruit - editable pickups").transform;
                for(int i=0;i<positions.Length;i++)Fruit(fruits,positions[i],i);
                var ui=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HomeMenuBuilder.RunnerUiPath),scene);
                var run=ui.GetComponent<ChapterRun>();var hud=ui.GetComponentInChildren<GameplayHud>(true);
                hud.stageLabel.text="CHƯƠNG 2 · MÀN 5";hud.fruitLabel.text="0 / "+positions.Length;
                var level=New("Gameplay Level").AddComponent<GameplayLevel>();level.Configure(player,run,positions.Length);
                Set(level,d=>d.FindProperty("finishAtExit").boolValue=true);
                var course=New("Runner Course - 400m").AddComponent<RunnerCourse>();
                var start=New("Start - 0m",course.transform).transform;start.position=new Vector2(1.28f,0);
                var finish=New("Finish - 400m",course.transform).transform;finish.position=new Vector2(33.28f,0);
                Prop("Finish arch",finish,"FinishArch",new Vector2(33.28f,0),1,4);
                WorldText("Finish caption",finish,new Vector2(33.28f,.97f),"LẦN NÀY HẾT THẬT!",1.8f,32);
                Set(course,d=>{Ref(d,"level",level);Ref(d,"startPoint",start);Ref(d,"finishPoint",finish);
                    Ref(d,"distanceLabel",ui.GetComponentsInChildren<Text>(true).Single(t=>t.name=="Distance Label"));
                    Ref(d,"distanceFill",ui.GetComponentsInChildren<Image>(true).Single(t=>t.name=="Distance Fill"));});
                // Structural audit only. The player will do the full route and feel test.
                foreach(var go in scene.GetRootGameObjects())
                    foreach(var t in go.GetComponentsInChildren<Transform>(true))
                        if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)
                            throw new InvalidOperationException("Missing script on "+t.name);
                if(scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<FruitPickup>(true)).Count()!=positions.Length)
                    throw new InvalidOperationException("Fruit count mismatch.");
                saved=EditorSceneManager.SaveScene(scene,TripleScenePath);
                if(!saved)throw new IOException("Could not save Level 5.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene,true);
                if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
            }
            if(saved)
            {
                WireChapter();AssetDatabase.SaveAssets();
                Directory.CreateDirectory("Logs/Chapter2Level5");
                File.WriteAllText("Logs/Chapter2Level5/Build.result",
                    "PASS: Level 5 scene saved; 9 trap stages; 18 fruit; shared HUD/player/settings; no missing scripts; chapter slot 5 wired.\nManual gameplay test pending. No APK/AAB build.");
                EditorSceneManager.OpenScene(TripleScenePath,OpenSceneMode.Single);
                Debug.Log("Level 5 ready for your manual test. No APK/AAB build. "+TripleScenePath);
            }
        }
        static void TripleCrate(Transform parent)
        {
            var group=New("01 - Jump - slide - jump",parent).transform;
            var crate=New("A - Rolling crate",group);crate.transform.position=new Vector2(7.2f,.11f);
            var hit=crate.AddComponent<BoxCollider2D>();hit.size=new Vector2(.22f,.22f);hit.isTrigger=true;crate.AddComponent<GameplayHazard>();
            var art=Sprite("Crate artwork",crate.transform,(Vector2)crate.transform.position,Frames("Items/Boxes/Box1/Idle.png")[0],7);
            art.transform.localScale=Vector3.one*.22f/art.sprite.bounds.size.y;
            MovingTroll(crate,group,new Vector2(6.4f,.11f),5.2f,.5f,false,null,null,"A: jump over the incoming crate.");
            var beam=TripleLowBlock(group,"B - Low block after landing",new Vector2(10.6f,.16f),1.12f,.2f);
            var before=WorldText("Crate promise",group,new Vector2(7,.98f),"MỚI KHỞI ĐỘNG!",1.7f,32);
            var after=WorldText("Second stage tease",group,new Vector2(8.6f,.98f),"CÚI XUỐNG!",1.4f,34);after.SetActive(false);
            MovingTroll(beam,group,new Vector2(8,.16f),6.55f,.55f,false,before,after,"B: slide immediately after landing from the crate.");
            TripleSpikes(group,10.16f,9.25f,"C - Spikes at slide exit");
        }
        static GameObject TripleLowBlock(Transform parent,string name,Vector2 underside,float width,float height)
        {
            var root=SolidShape(name,parent,underside,new Vector2(width,height),Color.white,true);
            root.GetComponent<BoxCollider2D>().offset=new Vector2(width*.5f,height*.5f);
            root.GetComponentInChildren<GameplayHazard>().GetComponent<BoxCollider2D>().offset=new Vector2(width*.5f,height*.5f);
            UnityEngine.Object.DestroyImmediate(root.transform.GetChild(0).gameObject);
            var art=Sprite("Gray artwork",root.transform,underside+new Vector2(width*.5f,height*.5f),Frames("Traps/Platforms/Grey Off.png")[0],7);
            art.transform.localScale=new Vector3(width/art.sprite.bounds.size.x,height/art.sprite.bounds.size.y,1);
            return root;
        }
        static void TripleSpikes(Transform parent,float x,float trigger,string name)
        {
            var root=New(name,parent);root.transform.position=new Vector2(x,-.25f);
            var hit=root.AddComponent<BoxCollider2D>();hit.size=new Vector2(.32f,.12f);hit.isTrigger=true;root.AddComponent<GameplayHazard>();
            for(int i=0;i<2;i++)Sprite("Spike "+i,root.transform,new Vector2(x-.08f+i*.16f,-.25f),Frames("Traps/Spikes/Idle.png")[0],7);
            var tease=WorldText("Third trap reaction",parent,new Vector2(x,.98f),"CHƯA XONG ĐÂU!",1.6f,32);tease.SetActive(false);
            MovingTroll(root,parent,new Vector2(x,.06f),trigger,.16f,false,null,tease,"C: after clearing the low block, release slide and jump again.");
        }
        static void TripleHighSaw(Transform parent)
        {
            var root=New("C - Head-height saw on far bank",parent);root.transform.position=new Vector2(18.5f,.30f);
            var hit=root.AddComponent<CircleCollider2D>();hit.radius=.13f;hit.isTrigger=true;root.AddComponent<GameplayHazard>();
            var art=Sprite("Saw blade",root.transform,(Vector2)root.transform.position,Frames("Traps/Saw/Off.png")[0],8);
            art.transform.localScale=Vector3.one*.3f/art.sprite.bounds.size.y;
            Set(art.gameObject.AddComponent<RunnerSceneryMotion>(),d=>d.FindProperty("degreesPerSecond").floatValue=-650);
            var tease=WorldText("Third bridge reaction",parent,new Vector2(16.7f,.98f),"CÒN CÁI ĐẦU!",1.55f,32);tease.SetActive(false);
            MovingTroll(root,parent,new Vector2(16.4f,.30f),14.5f,.6f,false,null,tease,"C: land on the far bank, then slide below the saw (bottom 0.17).");
            for(float x=16.2f;x<18.7f;x+=.2f)Quad("Thin saw rail",parent,new Vector2(x,.3f),new Vector2(.18f,.018f),new Color32(100,110,125,255),5);
        }
        static void TriplePress(Transform parent)
        {
            var group=New("03 - Slide - jump - jump",parent).transform;
            var press=TripleLowBlock(group,"A - Descending press",new Vector2(23,.85f),1.12f,.2f);
            Quad("Press support left",group,new Vector2(23.06f,.75f),new Vector2(.035f,1.5f),new Color32(88,103,122,255),-3);
            Quad("Press support right",group,new Vector2(24.06f,.75f),new Vector2(.035f,1.5f),new Color32(88,103,122,255),-3);
            var before=WorldText("Press promise",group,new Vector2(23.55f,1.02f),"CỨ ĐI BÌNH TĨNH!",1.8f,32);
            var after=WorldText("Press reaction",group,new Vector2(23.55f,1.02f),"BÌNH TĨNH CÚI!",1.8f,32);after.SetActive(false);
            MovingTroll(press,group,new Vector2(23,.16f),21.8f,.4f,false,before,after,"A: slide under press, then stand up for the trapdoor jump.");
            var floor=New("B - Trapdoor immediately after press",group);
            var planks=new Transform[4];var surfaces=new Collider2D[4];
            for(int i=0;i<4;i++)
            {
                var p=SolidShape("Trapdoor plank "+i,floor.transform,new Vector2(25.2f+i*.16f,-.04f),new Vector2(.16f,.08f),new Color32(148,101,66,255));
                planks[i]=p.transform;surfaces[i]=p.GetComponent<Collider2D>();
                Quad("Wood highlight",p.transform,(Vector2)p.transform.position+Vector2.up*.025f,new Vector2(.14f,.012f),new Color32(215,175,118,255),6);
            }
            var line=New("Trapdoor trigger line",group).transform;line.position=new Vector2(24.2f,0);
            var reaction=WorldText("Trapdoor reaction",group,new Vector2(25.45f,.98f),"DƯỚI CHÂN KÌA!",1.7f,32);reaction.SetActive(false);
            Set(floor.AddComponent<RunnerCollapsingBridge>(),d=>{Ref(d,"player",player);Ref(d,"triggerLine",line);Ref(d,"brokenLabel",reaction);
                d.FindProperty("warningSeconds").floatValue=.18f;d.FindProperty("plankInterval").floatValue=.025f;
                var a=d.FindProperty("planks");var b=d.FindProperty("surfaces");a.arraySize=b.arraySize=4;
                for(int i=0;i<4;i++){a.GetArrayElementAtIndex(i).objectReferenceValue=planks[i];b.GetArrayElementAtIndex(i).objectReferenceValue=surfaces[i];}});
            var chase=New("C - Saw chases after landing",group);chase.transform.position=new Vector2(25,.135f);
            var blade=Sprite("Chase saw artwork",chase.transform,(Vector2)chase.transform.position,Frames("Traps/Saw/Off.png")[0],8);
            blade.transform.localScale=Vector3.one*.3f/blade.sprite.bounds.size.y;
            var body=chase.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.interpolation=RigidbodyInterpolation2D.Interpolate;
            var danger=chase.AddComponent<CircleCollider2D>();danger.radius=.13f;danger.isTrigger=true;chase.AddComponent<GameplayHazard>();
            var trigger=New("Chase trigger after landing",group).transform;trigger.position=new Vector2(25.95f,0);
            var destination=New("Chase finish",group).transform;destination.position=new Vector2(28.8f,.135f);
            var retract=New("Saw retract below floor",group).transform;retract.position=new Vector2(28.8f,-.6f);
            var joke=WorldText("Chase reaction",group,new Vector2(27,.98f),"SAU LƯNG NỮA!",1.7f,32);joke.SetActive(false);
            Set(chase.AddComponent<RunnerChaseSaw>(),d=>{Ref(d,"player",player);Ref(d,"movingBody",body);Ref(d,"danger",danger);
                Ref(d,"triggerLine",trigger);Ref(d,"destination",destination);Ref(d,"retractPoint",retract);Ref(d,"blade",blade.transform);Ref(d,"reaction",joke);});
        }
    }
}
