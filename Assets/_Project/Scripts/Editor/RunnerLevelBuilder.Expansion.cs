using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using PixelAdventure.Gameplay;
using PixelAdventure.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static partial class RunnerLevelBuilder
    {
        public const string WindSceneName = "Level 02 - Windmill Mischief";
        public const string JamSceneName = "Level 03 - Jam Factory";
        public const string WindScenePath = "Assets/_Project/Scenes/Levels/Chapter02/" + WindSceneName + ".unity";
        public const string JamScenePath = "Assets/_Project/Scenes/Levels/Chapter02/" + JamSceneName + ".unity";
        const string ExpansionArt = "Assets/_Project/Art/Environments/RunnerExpansion";
        [MenuItem("Tools/Jumpberry/Chapter 2/Create Levels 2 And 3")]
        public static void BuildAdditionalLevels()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            if (EditorSceneManager.GetSceneManagerSetup().Any(s=>SceneManager.GetSceneByPath(s.path).isDirty))
                throw new InvalidOperationException("Save edited scenes first; no edits were discarded.");
            Directory.CreateDirectory("Logs/Chapter2Expansion");
            Folder(ExpansionArt);
            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Resources/Fonts & Materials/BeVietnamPro-ExtraBold.ttf");
            material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("9dfc825aed78fcd4ba02077103263b40"));
            tiles = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Tilemaps/Pixel Adventure Maps/Terrain Tiles.asset").OfType<Tile>().ToDictionary(t=>t.name);
            props = AssetDatabase.LoadAllAssetsAtPath(Art+"/Orchard Props.png").OfType<Sprite>().ToDictionary(s=>s.name);
            square = WhiteSquare();
            Scene original = SceneManager.GetActiveScene();
            var built = new List<string>();
            var createdPaths = new List<string>();
            foreach(bool factory in new[]{false,true})
            {
                string path = factory ? JamScenePath : WindScenePath;
                if (File.Exists(path)) { built.Add("Kept existing "+path); continue; }
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                try
                {
                    var cam = New("Main Camera"); cam.tag="MainCamera";
                    camera=cam.AddComponent<Camera>(); cam.AddComponent<AudioListener>();
                    camera.orthographic=true; camera.orthographicSize=1.2f; camera.allowHDR=false; camera.allowMSAA=false;
                    camera.clearFlags=CameraClearFlags.SolidColor;
                    camera.backgroundColor=factory ? new Color32(49,31,65,255) : new Color32(255,192,103,255);
                    cam.transform.position=new Vector3(2.23f,.35f,-10);
                    var actor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath),scene);
                    actor.name="Runner Player"; actor.transform.position=new Vector3(1.28f,.14f,0); player=actor.GetComponent<PlayerController>();
                    var follow=cam.AddComponent<RunnerCamera>(); Set(follow,d=>Ref(d,"target",actor.transform));
                    var scenery=New(factory?"Night jam workshop - editable scenery":"Golden windmill orchard - editable scenery").transform;
                    if(factory) FactoryScenery(scenery); else WindScenery(scenery);
                    var gaps=factory ? new[]{new Vector2Int(44,47),new Vector2Int(200,203),new Vector2Int(246,249)}
                        : new[]{new Vector2Int(40,43),new Vector2Int(146,149),new Vector2Int(250,253)};
                    BuildExpansionGround(gaps,factory);
                    var traps=New("Troll traps - triggers and destinations are editable").transform;
                    if(factory) FactoryTraps(traps); else WindTraps(traps);
                    var fruits=New("Optional fruit - editable pickups").transform;
                    var positions=factory
                        ? new[]{new Vector2(3,.18f),new Vector2(4.5f,.18f),new Vector2(7.2f,.65f),new Vector2(7.55f,.4f),
                            new Vector2(10,.18f),new Vector2(14.6f,.07f),new Vector2(15.1f,.07f),new Vector2(18,.18f),
                            new Vector2(23.2f,.07f),new Vector2(23.6f,.07f),new Vector2(27,.18f),new Vector2(30,.18f),
                            new Vector2(32.2f,.65f),new Vector2(32.55f,.38f),new Vector2(35,.18f),new Vector2(37,.18f),
                            new Vector2(39.6f,.62f),new Vector2(39.9f,.35f),new Vector2(42.4f,.07f),new Vector2(43,.07f),
                            new Vector2(46.3f,.07f),new Vector2(46.65f,.07f),new Vector2(48,.18f),new Vector2(48.6f,.18f)}
                        : new[]{new Vector2(3,.18f),new Vector2(4.5f,.18f),new Vector2(6.6f,.65f),new Vector2(6.95f,.38f),
                            new Vector2(10,.18f),new Vector2(13.6f,.7f),new Vector2(14.5f,.07f),new Vector2(15,.07f),
                            new Vector2(18,.18f),new Vector2(20,.18f),new Vector2(23.55f,.65f),new Vector2(23.9f,.35f),
                            new Vector2(26,.18f),new Vector2(29,.18f),new Vector2(32.8f,.07f),new Vector2(33.2f,.07f),
                            new Vector2(36,.18f),new Vector2(38,.18f),new Vector2(40.2f,.65f),new Vector2(40.55f,.35f),
                            new Vector2(44.3f,.07f),new Vector2(44.7f,.07f),new Vector2(47,.18f),new Vector2(48,.18f)};
                    for(int i=0;i<positions.Length;i++) Fruit(fruits,positions[i],i);
                    // Reuse the existing prefab without rebuilding or replacing its authored buttons.
                    var ui=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HomeMenuBuilder.RunnerUiPath),scene);
                    var run=ui.GetComponent<ChapterRun>(); var hud=ui.GetComponentInChildren<GameplayHud>(true);
                    hud.stageLabel.text=factory?"CHƯƠNG 2 · MÀN 3":"CHƯƠNG 2 · MÀN 2"; hud.fruitLabel.text="0 / "+positions.Length;
                    var level=New("Gameplay Level").AddComponent<GameplayLevel>(); level.Configure(player,run,positions.Length);
                    Set(level,d=>d.FindProperty("finishAtExit").boolValue=true);
                    var course=New("Runner Course - 400m").AddComponent<RunnerCourse>();
                    Transform start=New("Start - 0m",course.transform).transform; start.position=new Vector2(1.28f,0);
                    Transform finish=New("Finish - 400m",course.transform).transform; finish.position=new Vector2(49.28f,0);
                    Prop("Finish arch",finish,"FinishArch",new Vector2(49.28f,0),1.0f,4);
                    WorldText("Finish caption",finish,new Vector2(49.28f,1.1f),factory?"XUẤT XƯỞNG!":"HẾT GIÓ!",1.1f,38);
                    Set(course,d=>{Ref(d,"level",level);Ref(d,"startPoint",start);Ref(d,"finishPoint",finish);
                        Ref(d,"distanceLabel",ui.GetComponentsInChildren<Text>(true).Single(t=>t.name=="Distance Label"));
                        Ref(d,"distanceFill",ui.GetComponentsInChildren<Image>(true).Single(t=>t.name=="Distance Fill"));});
                    EditorSceneManager.SaveScene(scene,path);
                    built.Add("Created "+path);
                    createdPaths.Add(path);
                }
                finally { EditorSceneManager.CloseScene(scene,true); }
            }
            if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
            WireChapter(); AssetDatabase.SaveAssets();
            if(createdPaths.Count>0&&File.Exists(ExpansionArt+"/Workshop and Windmill Props.png"))PolishScenes(createdPaths.ToArray());
            File.WriteAllText("Logs/Chapter2Expansion/Build.result",string.Join("\n",built)+"\nPASS: authored scenes, shared player/HUD, chapter and build settings wired.");
        }
        static void BuildExpansionGround(Vector2Int[] gaps,bool factory,int columns=324)
        {
            Transform root=New("Terrain - editable Tilemap").transform;
            root.gameObject.AddComponent<Grid>().cellSize=new Vector3(Cell,Cell,0);
            var ground=Map("Running Ground - paint here",root);
            for(int x=0;x<columns;x++)
            {
                if(gaps.Any(g=>x>=g.x&&x<=g.y))continue;
                for(int y=-5;y<0;y++) ground.SetTile(new Vector3Int(x,y,0),tiles[$"Green Grass 07-{(y==-1?0:y==-5?2:1):00}"]);
            }
            if(factory)ground.color=new Color(.58f,.49f,.63f,1);
            var body=ground.gameObject.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Static;
            var collider=ground.gameObject.AddComponent<TilemapCollider2D>();collider.extrusionFactor=.0005f;
            collider.sharedMaterial=PhysicsMaterial();collider.compositeOperation=Collider2D.CompositeOperation.Merge;
            var composite=ground.gameObject.AddComponent<CompositeCollider2D>();composite.geometryType=CompositeCollider2D.GeometryType.Polygons;composite.vertexDistance=.001f;
            foreach(var gap in gaps)
            {
                float x=gap.x*Cell,w=(gap.y-gap.x+1)*Cell;
                Quad(factory?"Strawberry jam":"Canal water",root,new Vector2(x+w*.5f,-.28f),new Vector2(w,.55f),factory?new Color32(229,39,87,255):new Color32(53,191,206,255),-2);
                Quad("Surface highlight",root,new Vector2(x+w*.5f,-.075f),new Vector2(w,.035f),factory?new Color32(255,142,143,255):new Color32(193,247,224,255),2);
                var hazard=New("Pit danger",root).AddComponent<BoxCollider2D>();hazard.transform.position=new Vector2(x+w*.5f,-.24f);
                hazard.size=new Vector2(w,.38f);hazard.isTrigger=true;hazard.gameObject.AddComponent<GameplayHazard>();
            }
            collider.ProcessTilemapChanges();composite.GenerateGeometry();
        }
        static GameObject SolidShape(string name,Transform parent,Vector2 position,Vector2 size,Color color,bool lethal=false)
        {
            var root=New(name,parent); root.transform.position=position;
            Quad("Editable surface artwork",root.transform,position,size,color,5);
            var box=root.AddComponent<BoxCollider2D>(); box.size=size;box.sharedMaterial=PhysicsMaterial();
            if(lethal)
            {
                var danger=New("Danger hitbox",root.transform).AddComponent<BoxCollider2D>();danger.size=size+Vector2.one*.008f;danger.isTrigger=true;
                danger.gameObject.AddComponent<GameplayHazard>();
            }
            return root;
        }
        static void WindTraps(Transform root)
        {
            var bridge=New("01 - Cầu rất chắc - collapsing planks",root);
            var planks=new List<Transform>();var surfaces=new List<Collider2D>();
            for(int i=0;i<4;i++)
            {
                var plank=SolidShape("Plank "+(i+1),bridge.transform,new Vector2(6.48f+i*.16f,-.045f),new Vector2(.158f,.09f),new Color32(157,88,47,255));
                Quad("Plank highlight",plank.transform,(Vector2)plank.transform.position+Vector2.up*.025f,new Vector2(.14f,.018f),new Color32(230,168,89,255),6);
                planks.Add(plank.transform);surfaces.Add(plank.GetComponent<Collider2D>());
            }
            Sign("Very strong promise",root,new Vector2(5.35f,0),"RẤT CHẮC!");
            var intact=WorldText("Bridge crack warning",root,new Vector2(6.7f,.78f),"CÓ BẢO HÀNH!",1.1f,32);
            var broken=WorldText("Bridge joke",root,new Vector2(6.7f,.78f),"HẾT BẢO HÀNH!",1.2f,34);broken.SetActive(false);
            var line=New("Bridge trigger line - move to tune warning",root).transform;line.position=new Vector2(5.4f,0);
            var trap=bridge.AddComponent<RunnerCollapsingBridge>();Set(trap,d=>{
                Ref(d,"player",player);Ref(d,"triggerLine",line);Ref(d,"intactLabel",intact);Ref(d,"brokenLabel",broken);
                var p=d.FindProperty("planks");p.arraySize=planks.Count;for(int i=0;i<planks.Count;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=planks[i];
                var c=d.FindProperty("surfaces");c.arraySize=surfaces.Count;for(int i=0;i<surfaces.Count;i++)c.GetArrayElementAtIndex(i).objectReferenceValue=surfaces[i];});
            Branch(root,"02 - Dâu có chủ - lowering branch",14.2f,.85f,.16f,12.85f,"DÂU NGON!","DÂU CÓ CHỦ!");
            Branch(root,"03 - Như cũ mà - raised branch over pit",23.36f,.16f,1.4f,21.9f,"Y NHƯ CŨ!","LẦN NÀY NHẢY!");
            Branch(root,"04 - Cối xay cúi chào",32.5f,.85f,.16f,31.1f,"GIÓ MÁT!","CÚI CHÀO ĐI!");
            Prop("Working windmill",root,"Windmill",new Vector2(33.2f,.02f),1.55f,-13);
            var rotor=New("Windmill rotor - visual only",root);rotor.transform.position=new Vector2(33.2f,1.13f);
            for(int i=0;i<4;i++){var vane=New("Sail "+i,rotor.transform);vane.transform.localRotation=Quaternion.Euler(0,0,i*90);
                Quad("Wooden sail",vane.transform,(Vector2)rotor.transform.position+new Vector2(.24f,0),new Vector2(.42f,.065f),new Color32(242,216,155,255),-10);
                // Restore local placement after setting world coordinates.
                vane.transform.GetChild(0).localPosition=new Vector3(.24f,0,0);}
            Set(rotor.AddComponent<RunnerSceneryMotion>(),d=>d.FindProperty("degreesPerSecond").floatValue=-45);
            Sign("Last gap warning",root,new Vector2(38.9f,0),"NHẢY NỮA!");
            Branch(root,"05 - Final branch",44,.8f,.16f,42.65f,"SẮP TỚI!","TRƯỢT NỮA!");
        }
        static void Branch(Transform root,string name,float x,float initialY,float endY,float triggerX,string promise,string joke)
        {
            var branch=SolidShape(name,root,new Vector2(x,initialY),new Vector2(.96f,.16f),new Color32(129,73,47,255),true);
            // Collider center is offset so markers describe the leading edge and underside.
            branch.GetComponent<BoxCollider2D>().offset=new Vector2(.48f,.08f);
            branch.transform.GetChild(0).localPosition=new Vector3(.48f,.08f,0);
            branch.GetComponentInChildren<GameplayHazard>().GetComponent<BoxCollider2D>().offset=new Vector2(.48f,.08f);
            Prop("Leaves and strawberries",branch.transform,"Bush",new Vector2(x+.48f,initialY+.1f),.25f,6);
            var before=WorldText(name+" before",root,new Vector2(x+.45f,1.15f),promise,1.35f,35);
            var after=WorldText(name+" reaction",root,new Vector2(x+.45f,1.15f),joke,1.4f,35);after.SetActive(false);
            MovingTroll(branch,root,new Vector2(x,endY),triggerX,.24f,false,before,after,"Single use approach trigger. Slide below the low branch; jump only when the branch rises over the canal.");
        }
        static void FactoryTraps(Transform root)
        {
            Conveyor(root,5.12f,7.04f,5.9f,"01 - Băng chuyền quay xe");
            Press(root,14.2f,12.7f,"02 - Máy ép an toàn");
            Packing(root,23,21.6f,"03 - Đóng gói nhầm");
            Conveyor(root,30.08f,32,30.85f,"04 - Băng chuyền đảo nhịp");
            Sign("Final jump warning",root,new Vector2(38.1f,0),"NHẢY!");
            Press(root,42,40.65f,"05 - Máy ép cuối");
            Packing(root,46,44.6f,"06 - Cửa xuất xưởng");
        }
        static void Conveyor(Transform parent,float left,float right,float triggerX,string name)
        {
            float width=right-left;
            var belt=SolidShape(name,parent,new Vector2((left+right)*.5f,-.075f),new Vector2(width,.15f),new Color32(47,40,57,255));
            var rollers=new List<Transform>();
            for(float x=left+.1f;x<right;x+=.22f)
            {
                var roller=Sprite("Roller",belt.transform,new Vector2(x,-.075f),AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),7);
                roller.color=new Color32(161,140,161,255);roller.transform.localScale=Vector3.one*.13f/roller.sprite.bounds.size.y;
                Quad("Spoke",roller.transform,(Vector2)roller.transform.position,new Vector2(.065f,.012f),new Color32(55,40,63,255),8);
                // Quad uses world dimensions; keep the spoke as a separate visual to avoid scaled child geometry.
                rollers.Add(roller.transform);
            }
            for(float x=left+.15f;x<right;x+=.32f)Quad("Safety stripe",belt.transform,new Vector2(x,-.005f),new Vector2(.16f,.025f),new Color32(245,178,50,255),8);
            var line=New("Reverse trigger line",parent).transform;line.position=new Vector2(triggerX,0);
            var lamp=Lamp(parent,new Vector2(left+.25f,.43f),new Color32(255,180,48,255));
            var forward=WorldText(name+" arrow",parent,new Vector2(left+width*.5f,.42f),"ĐI THẲNG →",1.4f,34);
            var reverse=WorldText(name+" joke",parent,new Vector2(left+width*.5f,.42f),"← QUAY XE!",1.4f,34);reverse.SetActive(false);
            var trap=belt.AddComponent<RunnerConveyor>();Set(trap,d=>{
                Ref(d,"player",player);Ref(d,"movementSettings",AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>("Assets/_Project/Settings/Chapter2PlayerSettings.asset"));
                Ref(d,"triggerLine",line);Ref(d,"warningLamp",lamp);Ref(d,"forwardLabel",forward);Ref(d,"reverseLabel",reverse);
                var list=d.FindProperty("rollers");list.arraySize=rollers.Count;for(int i=0;i<rollers.Count;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=rollers[i];});
        }
        static void Press(Transform parent,float x,float triggerX,string name)
        {
            FactoryFrame(parent,x,1.12f);
            var head=SolidShape(name,parent,new Vector2(x,.8f),new Vector2(1.12f,.17f),new Color32(151,88,61,255),true);
            head.GetComponent<BoxCollider2D>().offset=new Vector2(.56f,.085f);head.transform.GetChild(0).localPosition=new Vector3(.56f,.085f);
            head.GetComponentInChildren<GameplayHazard>().GetComponent<BoxCollider2D>().offset=new Vector2(.56f,.085f);
            for(int i=0;i<6;i++)Quad("Press warning stripe",head.transform,new Vector2(x+.1f+i*.18f,.84f),new Vector2(.09f,.06f),new Color32(255,192,54,255),9);
            var before=WorldText("Safety promise",parent,new Vector2(x+.56f,1.17f),"✓ AN TOÀN ✓",1.35f,35);
            var after=WorldText("Press joke",parent,new Vector2(x+.56f,1.17f),"TRỪ NGƯỜI ĐỨNG!",1.6f,34);after.SetActive(false);
            Lamp(parent,new Vector2(x+.56f,1.43f),new Color32(127,223,62,255));
            MovingTroll(head,parent,new Vector2(x,.16f),triggerX,.26f,false,before,after,"Green lamp is the joke. Piston stops with a real .16m sliding corridor; standing/jumping hits the head.");
        }
        static void Packing(Transform parent,float x,float triggerX,string name)
        {
            FactoryFrame(parent,x,.8f);
            var head=New(name+" - grabber",parent);head.transform.position=new Vector2(x,.8f);
            Quad("Crossbar",head.transform,new Vector2(x+.4f,1.35f),new Vector2(.8f,.09f),new Color32(163,147,164,255),7);
            Quad("Left claw",head.transform,new Vector2(x+.12f,1.1f),new Vector2(.09f,.2f),new Color32(191,160,131,255),7);
            Quad("Right claw",head.transform,new Vector2(x+.68f,1.1f),new Vector2(.09f,.2f),new Color32(191,160,131,255),7);
            var trigger=head.AddComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=new Vector2(.8f,.5f);trigger.offset=new Vector2(.4f,.45f);
            var jar=Jar(parent,new Vector2(x+.5f,0));jar.SetActive(false);
            var pose=New("Packed player pose",parent).transform;pose.position=new Vector2(x+.5f,.17f);
            var failure=WorldText("Packing failure joke",parent,new Vector2(x+.5f,.75f),"HÀNG KHÔNG ĐỔI TRẢ!",1.8f,35);failure.SetActive(false);
            var catchTrap=head.AddComponent<RunnerPackingTrap>();Set(catchTrap,d=>{
                Ref(d,"player",player);Ref(d,"motor",player.GetComponent<RunnerMotor>());Ref(d,"packedPose",pose);Ref(d,"packedJar",jar);Ref(d,"failureLabel",failure);});
            var before=WorldText(name+" promise",parent,new Vector2(x+.4f,1.18f),"ĐÓNG HÀNG, KHÔNG ĐÓNG NGƯỜI",2.1f,28);
            var after=WorldText(name+" warning",parent,new Vector2(x+.4f,1.18f),"TRƯỢT KẺO VÀO LỌ!",1.8f,34);after.SetActive(false);
            MovingTroll(head,parent,new Vector2(x,-.02f),triggerX,.25f,false,before,after,"Authored grabber trigger catches standing players; the slide capsule passes below the catch zone.");
        }
    }
}
