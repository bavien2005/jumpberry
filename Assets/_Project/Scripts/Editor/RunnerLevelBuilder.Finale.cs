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
        public const string FinaleSceneName = "Level 06 - Last Laugh";
        public const string FinaleScenePath = "Assets/_Project/Scenes/Levels/Chapter02/" + FinaleSceneName + ".unity";

        [MenuItem("Tools/Jumpberry/Chapter 2/Create Level 6 - Last Laugh")]
        public static void BuildFinale()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            if (EditorSceneManager.GetSceneManagerSetup().Any(s => SceneManager.GetSceneByPath(s.path).isDirty))
                throw new InvalidOperationException("Save your scene with Ctrl+S before creating Level 6.");
            if (File.Exists(FinaleScenePath) && !replacingFinale) { WireChapter(); Debug.Log("Kept existing Level 6, including your edits."); return; }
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
                Set(cam.AddComponent<RunnerCamera>(), d => { Ref(d,"target",actor.transform); d.FindProperty("maximumX").floatValue=79.75f; });
                var scenery = New("Simple blue backdrop - editable").transform;
                var backdrop = Sprite("Blue backdrop",scenery,new Vector2(24,.35f),Frames("Background/Blue.png")[0],-100);
                // Repeat ordinary sprites: no changes to the shared texture importer.
                float tileWidth = backdrop.sprite.bounds.size.x;
                backdrop.transform.position=new Vector2(-tileWidth,.35f);
                for(float x=0;x<90;x+=tileWidth) Sprite("Backdrop tile",scenery,new Vector2(x,.35f),backdrop.sprite,-100);
                // Backdrop sprite is one tile high; stretch only vertically for full camera coverage.
                foreach(var r in scenery.GetComponentsInChildren<SpriteRenderer>())
                    r.transform.localScale=new Vector3(1,4/r.sprite.bounds.size.y,1);
                BuildExpansionGround(new[]{new Vector2Int(84,94),new Vector2Int(219,222),new Vector2Int(360,363),new Vector2Int(460,463)},false,530);
                var traps = New("Finale chains - fixed sequence every attempt").transform;
                FinaleOpening(traps);
                FinaleBridge(traps);
                FinaleSlalom(traps);
                TriplePress(traps);
                traps.Find("03 - Slide - jump - jump").position=Vector3.right*9.92f;
                traps.Find("03 - Slide - jump - jump").name="04 - Press trapdoor chase";
                FinaleRhythm(traps);
                FinaleFalseAdvice(traps);
                FinaleFakeFinish(traps);
                traps.Find("03 - False finish - jump slide jump").position=Vector3.right*42.24f;
                traps.Find("03 - False finish - jump slide jump").name="07 - Runaway finish - final triple";

                var positions = new[]{new Vector2(3,.18f),new Vector2(4.5f,.18f),new Vector2(6.6f,.62f),
                    new Vector2(8.3f,.065f),new Vector2(9.9f,.62f),new Vector2(11.8f,.18f),
                    new Vector2(13.8f,.6f),new Vector2(14.9f,.6f),new Vector2(16.6f,.065f),new Vector2(18.4f,.62f),
                    new Vector2(21,.18f),new Vector2(24,.065f),new Vector2(25.8f,.62f),new Vector2(27.8f,.065f),
                    new Vector2(30,.18f),new Vector2(33.5f,.065f),new Vector2(35.4f,.62f),new Vector2(36.7f,.62f),
                    new Vector2(39,.18f),new Vector2(41,.18f),new Vector2(43.2f,.065f),new Vector2(45.2f,.62f),
                    new Vector2(47.2f,.065f),new Vector2(49.2f,.62f),new Vector2(52,.18f),new Vector2(55,.18f),
                    new Vector2(57.9f,.62f),new Vector2(60,.62f),new Vector2(61.8f,.065f),new Vector2(65,.18f),
                    new Vector2(68,.18f),new Vector2(70.5f,.18f),new Vector2(73.7f,.62f),new Vector2(75.8f,.065f),
                    new Vector2(77.3f,.62f),new Vector2(78.6f,.18f)};
                var fruits=New("Optional fruit - editable pickups").transform;
                for(int i=0;i<positions.Length;i++)Fruit(fruits,positions[i],i);
                var ui=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HomeMenuBuilder.RunnerUiPath),scene);
                var run=ui.GetComponent<ChapterRun>();var hud=ui.GetComponentInChildren<GameplayHud>(true);
                hud.stageLabel.text="CHƯƠNG 2 · MÀN 6";hud.fruitLabel.text="0 / "+positions.Length;
                var level=New("Gameplay Level").AddComponent<GameplayLevel>();level.Configure(player,run,positions.Length);
                Set(level,d=>d.FindProperty("finishAtExit").boolValue=true);
                var course=New("Runner Course - 400m").AddComponent<RunnerCourse>();
                var start=New("Start - 0m",course.transform).transform;start.position=new Vector2(1.28f,0);
                var finish=New("Finish - 400m",course.transform).transform;finish.position=new Vector2(79.52f,0);
                // The approaching false arch moves here; only this fixed course marker completes the level.
                WorldText("Finish caption",finish,new Vector2(79.52f,.97f),"HẾT CHƯƠNG THẬT RỒI!",1.8f,32);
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
                saved=EditorSceneManager.SaveScene(scene,FinaleScenePath);
                if(!saved)throw new IOException("Could not save Level 6.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene,true);
                if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
            }
            if(saved)
            {
                WireChapter();AssetDatabase.SaveAssets();
                Directory.CreateDirectory("Logs/Chapter2Level6");
                File.WriteAllText("Logs/Chapter2Level6/Build.result",
                    "PASS: Level 6 scene saved; 7 sections; 23 hazard stages plus runaway finish; 36 fruit; shared HUD/player/settings; no missing scripts; chapter slot 6 wired.\nManual gameplay test pending. No APK/AAB build.");
                EditorSceneManager.OpenScene(FinaleScenePath,OpenSceneMode.Single);
                Debug.Log("Level 6 ready for your manual test. No APK/AAB build. "+FinaleScenePath);
            }
        }


        // Explicit revision entry point: preserve the first Level 6 in Logs before extending it.
        [MenuItem("Tools/Jumpberry/Chapter 2/Extend Level 6 - Long Finale")]
        public static void ExtendFinale()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first.");
            if(EditorSceneManager.GetSceneManagerSetup().Any(s=>SceneManager.GetSceneByPath(s.path).isDirty))
                throw new InvalidOperationException("Save edited scenes with Ctrl+S first.");
            var setup=EditorSceneManager.GetSceneManagerSetup();
            Directory.CreateDirectory("Logs/Chapter2Level6/BeforeLongVersion");
            if(File.Exists(FinaleScenePath))
                File.Copy(FinaleScenePath,"Logs/Chapter2Level6/BeforeLongVersion/Level06-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity",false);
            var loaded=SceneManager.GetSceneByPath(FinaleScenePath);
            if(loaded.IsValid()&&loaded.isLoaded)EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            replacingFinale=true;
            try { BuildFinale(); }
            catch { EditorSceneManager.RestoreSceneManagerSetup(setup); throw; }
            finally { replacingFinale=false; }
        }
        static bool replacingFinale;
        static void FinaleStaticSaw(Transform parent,string name,float x,bool high)
        {
            var saw=New(name,parent);saw.transform.position=new Vector2(x,high?.30f:.135f);
            var hit=saw.AddComponent<CircleCollider2D>();hit.radius=.13f;hit.isTrigger=true;saw.AddComponent<GameplayHazard>();
            var blade=Sprite("Blade",saw.transform,(Vector2)saw.transform.position,Frames("Traps/Saw/Off.png")[0],8);
            blade.transform.localScale=Vector3.one*.3f/blade.sprite.bounds.size.y;
            Set(blade.gameObject.AddComponent<RunnerSceneryMotion>(),d=>d.FindProperty("degreesPerSecond").floatValue=high?-600:600);
        }
        static void FinaleSlalom(Transform parent)
        {
            var group=New("03 - Slide jump slide - mixed obstacles",parent).transform;
            FinaleStaticSaw(group,"A - High saw - slide",24,true);
            var crate=New("B - Ground crate - jump",group);crate.transform.position=new Vector2(25.8f,.11f);
            var hit=crate.AddComponent<BoxCollider2D>();hit.size=new Vector2(.22f,.22f);hit.isTrigger=true;crate.AddComponent<GameplayHazard>();
            var art=Sprite("Crate",crate.transform,(Vector2)crate.transform.position,Frames("Items/Boxes/Box1/Idle.png")[0],7);
            art.transform.localScale=Vector3.one*.22f/art.sprite.bounds.size.y;
            var block=TripleLowBlock(group,"C - Descending block - slide again",new Vector2(27.4f,.9f),.8f,.2f);
            MovingTroll(block,group,new Vector2(27.4f,.16f),25.9f,.32f,false,null,null,"Land after the crate, then slide again.");
        }
        static void FinaleRhythm(Transform parent)
        {
            var group=New("05 - Saw rhythm - high low high low",parent).transform;
            WorldText("Rhythm tease",group,new Vector2(42.2f,.98f),"NHỚ ĐÚNG NHỊP!",1.8f,32);
            for(int i=0;i<4;i++)FinaleStaticSaw(group,(i+1)+" - "+(i%2==0?"Slide under high saw":"Jump over low saw"),43.2f+i*2,i%2==0);
        }
        static void FinaleFalseAdvice(Transform parent)
        {
            var group=New("06 - False advice - jump jump slide",parent).transform;
            Sign("Wrong advice - deliberate troll",group,new Vector2(56.5f,0),"TRƯỢT!");
            var beam=TripleLowBlock(group,"A - Beam rises to reveal open pit",new Vector2(57.6f,.16f),.64f,.16f);
            var tease=WorldText("False advice reaction",group,new Vector2(58.1f,.98f),"TIN THẬT À?",1.7f,34);tease.SetActive(false);
            MovingTroll(beam,group,new Vector2(57.6f,1.25f),56.6f,.28f,false,null,tease,"The sign lies. The beam rises over a pit, so jump instead of sliding.");
            var crate=New("B - Crate after pit landing",group);crate.transform.position=new Vector2(60.7f,.11f);
            var hit=crate.AddComponent<BoxCollider2D>();hit.size=new Vector2(.22f,.22f);hit.isTrigger=true;crate.AddComponent<GameplayHazard>();
            var art=Sprite("Crate artwork",crate.transform,(Vector2)crate.transform.position,Frames("Items/Boxes/Box1/Idle.png")[0],7);
            art.transform.localScale=Vector3.one*.22f/art.sprite.bounds.size.y;
            MovingTroll(crate,group,new Vector2(60.0f,.11f),58.7f,.4f,false,null,null,"Land beyond the pit, then jump the incoming crate.");
            FinaleStaticSaw(group,"C - Head-height saw after second jump",61.8f,true);
        }

        static void FinaleOpening(Transform parent)
        {
            var group=New("01 - Jump - slide - chased jump",parent).transform;
            TripleSpikes(group,6.56f,5.3f,"A - Opening spikes");
            var saw=New("B - Head-height saw after landing",group);saw.transform.position=new Vector2(10.4f,.30f);
            var hit=saw.AddComponent<CircleCollider2D>();hit.radius=.13f;hit.isTrigger=true;saw.AddComponent<GameplayHazard>();
            var art=Sprite("Blade",saw.transform,(Vector2)saw.transform.position,Frames("Traps/Saw/Off.png")[0],8);
            art.transform.localScale=Vector3.one*.3f/art.sprite.bounds.size.y;
            Set(art.gameObject.AddComponent<RunnerSceneryMotion>(),d=>d.FindProperty("degreesPerSecond").floatValue=-650);
            var joke=WorldText("Saw tease",group,new Vector2(8.4f,.98f),"CÚI ĐẦU CHÀO!",1.6f,32);joke.SetActive(false);
            MovingTroll(saw,group,new Vector2(8.3f,.30f),6.8f,.4f,false,null,joke,"B: after jumping the spikes, slide below the head-height saw.");
            FinaleChase(group,7.4f,9.05f,11.8f,.72f,"C - Saw chasing from behind","ĐỪNG NẰM LÂU!");
        }
        static void FinaleBridge(Transform parent)
        {
            DoubleBridge(parent);
            var group=parent.Find("02 - Jump, land, jump again");
            group.name="02 - Four beats - jump jump slide jump";
            var low=TripleLowBlock(group,"C - Low beam on far bank",new Vector2(18.5f,.16f),1.12f,.2f);
            var reaction=WorldText("Bridge third tease",group,new Vector2(16.7f,.98f),"LÊN BỜ CHƯA YÊN!",1.8f,32);reaction.SetActive(false);
            MovingTroll(low,group,new Vector2(16.1f,.16f),14.5f,.6f,false,null,reaction,"C: slide on the far bank after the second grounded jump.");
            TripleSpikes(group,18.4f,17.5f,"D - Spikes after safe bank");
        }
        static void FinaleFakeFinish(Transform parent)
        {
            var group=New("03 - False finish - jump slide jump",parent).transform;
            var gate=New("False finish - decoration only, never completes the level",group);
            gate.transform.position=new Vector2(30.8f,0);
            Prop("Runaway finish arch",gate.transform,"FinishArch",new Vector2(30.8f,0),1,4);
            WorldText("Runaway gate sign",gate.transform,new Vector2(30.8f,.97f),"VỀ ĐÍCH!",1.4f,34);
            var joke=WorldText("False finish reaction",group,new Vector2(31.2f,1.12f),"ĐÍCH CHẠY RỒI!",1.8f,34);joke.SetActive(false);
            MovingTroll(gate,group,new Vector2(37.28f,0),29.4f,1,false,null,joke,
                "The arch is visual only. The real RunnerCourse finish stays fixed at 79.52.");
            var floor=New("A - Trapdoor hidden below false finish",group);
            var planks=new Transform[4];var surfaces=new Collider2D[4];
            for(int i=0;i<4;i++)
            {
                var p=SolidShape("Trapdoor plank "+i,floor.transform,new Vector2(31.44f+i*.16f,-.04f),new Vector2(.16f,.08f),new Color32(148,101,66,255));
                planks[i]=p.transform;surfaces[i]=p.GetComponent<Collider2D>();
                Quad("Wood highlight",p.transform,(Vector2)p.transform.position+Vector2.up*.025f,new Vector2(.14f,.012f),new Color32(220,175,118,255),6);
            }
            var trigger=New("False finish floor trigger",group).transform;trigger.position=new Vector2(30.5f,0);
            Set(floor.AddComponent<RunnerCollapsingBridge>(),d=>{
                Ref(d,"player",player);Ref(d,"triggerLine",trigger);d.FindProperty("warningSeconds").floatValue=.18f;d.FindProperty("plankInterval").floatValue=.025f;
                var a=d.FindProperty("planks");var b=d.FindProperty("surfaces");a.arraySize=b.arraySize=4;
                for(int i=0;i<4;i++){a.GetArrayElementAtIndex(i).objectReferenceValue=planks[i];b.GetArrayElementAtIndex(i).objectReferenceValue=surfaces[i];}});
            var beam=TripleLowBlock(group,"B - Beam after false finish pit",new Vector2(35.5f,.16f),1.12f,.2f);
            MovingTroll(beam,group,new Vector2(33,.16f),31.5f,.55f,false,null,null,"B: land, then slide under the last low beam.");
            var crate=New("C - Last incoming crate",group);crate.transform.position=new Vector2(35.7f,.11f);
            var danger=crate.AddComponent<BoxCollider2D>();danger.size=new Vector2(.22f,.22f);danger.isTrigger=true;crate.AddComponent<GameplayHazard>();
            var art=Sprite("Last crate artwork",crate.transform,(Vector2)crate.transform.position,Frames("Items/Boxes/Box1/Idle.png")[0],7);
            art.transform.localScale=Vector3.one*.22f/art.sprite.bounds.size.y;
            var last=WorldText("Last crate reaction",group,new Vector2(35.2f,.98f),"MỘT CÁI NỮA THÔI!",1.9f,32);last.SetActive(false);
            MovingTroll(crate,group,new Vector2(34.9f,.11f),33.8f,.5f,false,null,last,"C: clear the beam, release slide and jump the last crate before the true finish.");
        }
        static void FinaleChase(Transform parent,float startX,float triggerX,float endX,float seconds,string name,string words)
        {
            var saw=New(name,parent);saw.transform.position=new Vector2(startX,.135f);
            var art=Sprite("Chase blade",saw.transform,(Vector2)saw.transform.position,Frames("Traps/Saw/Off.png")[0],8);
            art.transform.localScale=Vector3.one*.3f/art.sprite.bounds.size.y;
            var body=saw.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.interpolation=RigidbodyInterpolation2D.Interpolate;
            var danger=saw.AddComponent<CircleCollider2D>();danger.radius=.13f;danger.isTrigger=true;saw.AddComponent<GameplayHazard>();
            var trigger=New("Chase trigger",parent).transform;trigger.position=new Vector2(triggerX,0);
            var end=New("Chase endpoint",parent).transform;end.position=new Vector2(endX,.135f);
            var retract=New("Retract below floor",parent).transform;retract.position=new Vector2(endX,-.6f);
            var reaction=WorldText("Chase reaction",parent,new Vector2(triggerX+.8f,.98f),words,1.85f,32);reaction.SetActive(false);
            Set(saw.AddComponent<RunnerChaseSaw>(),d=>{Ref(d,"player",player);Ref(d,"movingBody",body);Ref(d,"danger",danger);
                Ref(d,"blade",art.transform);Ref(d,"triggerLine",trigger);Ref(d,"destination",end);Ref(d,"retractPoint",retract);
                Ref(d,"reaction",reaction);d.FindProperty("chaseSeconds").floatValue=seconds;});
        }
    }
}
