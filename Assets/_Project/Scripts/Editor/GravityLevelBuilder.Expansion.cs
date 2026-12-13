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
        const string ExpansionFolder="Assets/_Project/Scenes/Levels/Chapter03/";
        static readonly string[] MixedNames={SceneName,RunawayName,"Level 03 - Bad Company","Level 04 - Ceiling Ambush","Level 05 - No Easy Way Home","Level 06 - The Orchard Strikes Back"};
        static readonly float[] MixedLengths={Length,34,34,38,40,48};
        static GameplayLevel mixedLevel;static Text mixedObjective;static Transform world;
        static readonly Color Metal=new Color32(88,80,114,255),Gold=new Color32(255,208,78,255);
        [MenuItem("Tools/Jumpberry/Chapter 3/Create Mixed Troll Levels 2-6")]
        public static void CreateMixedLevels()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first.");
            if(EditorSceneManager.GetSceneManagerSetup().Any(s=>SceneManager.GetSceneByPath(s.path).isDirty))throw new InvalidOperationException("Save edited scenes first. No scene edits were discarded.");
            Directory.CreateDirectory("Logs/Chapter3Expansion");Folder(ExpansionFolder.TrimEnd('/'));Folder(Art);
            GravityLevelChecks.CheckPhysics();if(!File.Exists(ScenePath))Create();
            material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("9dfc825aed78fcd4ba02077103263b40"));
            if(material==null)throw new InvalidOperationException("SRP sprite material is missing.");
            font=AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Resources/Fonts & Materials/BeVietnamPro-ExtraBold.ttf");
            if(font==null)throw new InvalidOperationException("Vietnamese font is missing.");
            tiles=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Tilemaps/Pixel Adventure Maps/Terrain Tiles.asset").OfType<Tile>().ToDictionary(t=>t.name);
            square=Square();var settings=EnsureSettings();CheckMixedRoutes(settings);var actorPrefab=EnsurePlayer(settings);
            for(int index=1;index<6;index++)
            {string path=ExpansionFolder+MixedNames[index]+".unity";if(!File.Exists(path)){if(index==1)CreateRunawayDoorLevel();else CreateMixedScene(index,actorPrefab,path);}}
            WireMixedLevels();CheckMixedLevels();AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(ExpansionFolder+MixedNames[1]+".unity");
        }
        static void CreateMixedScene(int index,GameObject actorPrefab,string path)
        {
            float length=MixedLengths[index];var previous=SceneManager.GetActiveScene();scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try
            {
                world=New("Chapter 3 - editable route and mechanisms").transform;berries=new List<GravityBerry>();
                var cam=New("Main Camera");cam.tag="MainCamera";camera=cam.AddComponent<Camera>();cam.AddComponent<AudioListener>();
                camera.orthographic=true;camera.orthographicSize=2.3f;camera.transform.position=new Vector3(4.1f,1.3f,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(28,39,70,255);camera.allowHDR=false;camera.allowMSAA=false;
                var actor=(GameObject)PrefabUtility.InstantiatePrefab(actorPrefab,scene);actor.name="Gravity Player";actor.transform.position=new Vector2(1.3f,.14f);player=actor.GetComponent<PlayerController>();
                var follow=cam.AddComponent<RunnerCamera>();Set(follow,d=>{Ref(d,"target",actor.transform);d.FindProperty("cameraY").floatValue=1.3f;d.FindProperty("minimumX").floatValue=4.1f;d.FindProperty("maximumX").floatValue=length-4.1f;d.FindProperty("lookAhead").floatValue=.7f;});
                MixedScenery(length,index);var terrain=New("Paintable terrain",world).transform;
                if(index==1||index==4){MixedSurface(terrain,"Floor west",0,9.5f,false);MixedSurface(terrain,"Floor east",12.1f,length,false);}
                else if(index==2){MixedSurface(terrain,"Floor west",0,27.8f,false);MixedSurface(terrain,"Floor east",30.2f,length,false);}
                else MixedSurface(terrain,"Floor",0,length,false);
                MixedSurface(terrain,"Ceiling",0,length,true);
                foreach(float x in new[]{-.08f,length+.08f}){var wall=New("Boundary wall",terrain).AddComponent<BoxCollider2D>();wall.transform.position=new Vector2(x,1.3f);wall.size=new Vector2(.16f,2.6f);wall.sharedMaterial=PhysicsMaterial();}
                var ui=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(UI),scene);var run=ui.GetComponent<ChapterRun>();Set(run,d=>d.FindProperty("previewChapterIndex").intValue=2);
                var hud=ui.GetComponentInChildren<GameplayHud>(true);hud.stageLabel.text="CHƯƠNG 3 · MÀN "+(index+1);
                mixedLevel=New("Gameplay Level").AddComponent<GameplayLevel>();mixedObjective=MixedHud(ui,"Route objective",-192,"ĐẾN CỔNG CUỐI MÀN");AddGravityBadge(ui);
                if(index==1)BuildHeist();else if(index==2)BuildShadow();else if(index==3)BuildAmbush();else if(index==4)BuildHardHeist();else BuildFinale();
                var count=Components<FruitPickup>(scene).Length;mixedLevel.Configure(player,run,count);Set(mixedLevel,d=>d.FindProperty("finishAtExit").boolValue=true);hud.fruitLabel.text="0 / "+count;
                ValidateMixedScene(scene,index);Physics2D.SyncTransforms();EditorSceneManager.SaveScene(scene,path);MixedOverview(index,length);
            }
            finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        }
        static void BuildHeist()
        {
            var outbound=New("OUTBOUND - disappears after taking the gold berry",world);var returning=New("RETURN - activates after taking the gold berry",world);var heist=Heist(32,outbound,returning);
            Bridge(outbound.transform,"Wood bridge - one way only",9.5f,12.1f,0);Bridge(returning.transform,"Return step east",10.95f,11.85f,.38f);Bridge(returning.transform,"Return step west",9.85f,10.65f,.7f);Pit(9.5f,12.1f);
            Block("Small outbound hop",world,new Vector2(17,.10f),new Vector2(.38f,.2f));
            Gun(returning.transform,"01 - Surprise patrol from the west",22,Vector2.right,new[]{.2f,.95f,.2f},new Vector2(22.8f,27),true,.7f);
            Gun(returning.transform,"02 - The second corner",14.7f,Vector2.right,new[]{.2f,1.05f,.2f},new Vector2(16,19.5f),true,.75f);
            var press=Press(returning.transform,"03 - Home is almost safe",4.5f,.75f);PlayerPlate(returning.transform,"Warn the last press",5.8f,null,press,heist);
            Sign("Instructions",world,new Vector2(3.2f,1.25f),"LẤY DÂU VÀNG RỒI QUAY VỀ NHÀ",3.8f);Sign("Bridge hint",world,new Vector2(10.8f,1.65f),"CẦU CHỈ BẢO HÀNH LƯỢT ĐI",3);
            Sign("Return hint",returning.transform,new Vector2(29,1.25f),"LỐI CŨ… BẪY MỚI!",2.8f);
            AddFruit(world,new[]{new Vector2(7,.25f),new Vector2(10.7f,.28f),new Vector2(16,.27f),new Vector2(20,.25f),new Vector2(28,.25f),new Vector2(30,.25f)});returning.SetActive(false);
        }
        static void BuildShadow()
        {
            Echo();mixedObjective.text="BÓNG CHẬM 1,35 GIÂY · NÓ CŨNG ĐẠP CÔNG TẮC";
            var gate=Gate(world,"First gate - wait for the echo",7.8f);EchoPlate(world,"01 - Helpful shadow",5.5f,null,new[]{gate});
            var press=Press(world,"02 - The shadow presses the wrong button",14.8f,.6f);EchoPlate(world,"02 - Unhelpful shadow",11.1f,null,null,null,press);
            var gun=Gun(world,"03 - Delayed welcome volley",25,Vector2.left,new[]{.2f,.95f,.2f},Vector2.zero,false,.7f);EchoPlate(world,"03 - A second favour",19,null,null,gun);
            var bridge=New("Last bridge - latched open",world);Bridge(bridge.transform,"Echo bridge",27.8f,30.2f,0);bridge.SetActive(false);Pit(27.8f,30.2f);EchoPlate(world,"04 - Wait at the ledge",26.7f,new[]{bridge},null);Exit(32,world);
            Sign("Shadow lesson",world,new Vector2(3.1f,1.3f),"BÓNG ĐẠP NÚT TÍM SAU MÀY 1,35 GIÂY",4);Sign("Press warning",world,new Vector2(13.4f,1.45f),"NGHE CẠCH THÌ KHOAN VỘI!",3);Sign("Bridge hint",world,new Vector2(27,1.5f),"CHỜ BÓNG MỞ CẦU",2.4f);
            AddFruit(world,new[]{new Vector2(3,.25f),new Vector2(8.7f,.25f),new Vector2(12,.25f),new Vector2(17,.25f),new Vector2(24,.25f),new Vector2(29,.25f)});
        }
        static void BuildAmbush()
        {
            mixedObjective.text="ĐỌC TIA CẢNH BÁO · NHẢY LẦN NÀO CŨNG CHƯA CHẮC ĐÚNG";
            SpikeBed(world,"01 - Floor spikes",6,9,false);SpikeBed(world,"02 - Ceiling spikes",12,15,true);SpikeBed(world,"03 - Floor spikes",19,22,false);SpikeBed(world,"04 - Ceiling spikes",26,29,true);
            Berry(world,"A - UP before the floor bed",new Vector2(4,.24f),true,"Ascend before x6.");Berry(world,"B - DOWN before the ceiling bed",new Vector2(10.1f,2.36f),false,"Descend before x12.");Berry(world,"C - UP before the second floor bed",new Vector2(17,.24f),true,"Ascend before x19.");Berry(world,"D - DOWN before the last ceiling bed",new Vector2(23.5f,2.36f),false,"Descend before x26.");
            Gun(world,"05 - Ceiling ambush",9.7f,Vector2.left,new[]{2.45f,1.65f,2.45f},new Vector2(5.5f,8.8f),true,.7f);Gun(world,"06 - Floor ambush",16,Vector2.left,new[]{.2f,1.05f,.2f},new Vector2(11.7f,14.9f),true,.7f);
            var press=Press(world,"07 - Down is not automatically safe",25.2f,.75f);PlayerPlate(world,"Warn landing crusher",23.9f,null,press);MovingSaw(world,"08 - Final greedy jump",32,1,1.9f);Exit(36.5f,world);
            Sign("Ceiling hint",world,new Vector2(6.9f,1.15f),"TIA Ở TRẦN: BẬT XUỐNG!",3.1f);Sign("Second shot hint",world,new Vector2(13.5f,1.55f),"VIÊN SAU KHÔNG CÙNG ĐỘ CAO",3.4f);
            AddFruit(world,new[]{new Vector2(2.5f,.25f),new Vector2(7,2.35f),new Vector2(13,.25f),new Vector2(20,2.35f),new Vector2(28,.25f),new Vector2(32,.65f),new Vector2(35,.25f)});
        }
        static void BuildHardHeist()
        {
            Echo();var outbound=New("OUTBOUND - familiar path",world);var returning=New("RETURN - reverse route",world);var heist=Heist(38,outbound,returning);
            Bridge(outbound.transform,"Bridge before the heist",9.5f,12.1f,0);Pit(9.5f,12.1f);
            var outboundGate=Gate(outbound.transform,"Outbound echo gate",20.6f);EchoPlate(outbound.transform,"The shadow still helps on the way out",17.8f,null,new[]{outboundGate});
            var outboundPress=Press(outbound.transform,"Outbound false shortcut",31,.7f);EchoPlate(outbound.transform,"Outbound shortcut plate",27.3f,null,null,null,outboundPress);
            Gun(returning.transform,"01 - Guards face the returning thief",19,Vector2.right,new[]{.2f,1.05f,.2f},new Vector2(20.2f,24.8f),true,.75f);
            var press=Press(returning.transform,"02 - Your own shadow betrays you",19.8f,.65f);EchoPlate(returning.transform,"Return only echo plate",23.4f,null,null,null,press,heist);
            Berry(returning.transform,"A - Return UP to bypass the missing bridge",new Vector2(16,.24f),true,"Returning left: ascend at x16, pass over the missing bridge.");Berry(returning.transform,"B - Return DOWN to the west bank",new Vector2(8,2.36f),false,"Returning left: descend onto the west bank before going home.");
            Gun(returning.transform,"03 - One last low high low",4.5f,Vector2.right,new[]{.2f,.95f,.2f},new Vector2(6.2f,8.2f),true,.8f);
            Sign("Starting clue",world,new Vector2(3.2f,1.3f),"LƯỢT VỀ ĐỪNG TIN CẢ CÁI BÓNG",4);Sign("Return orbit hint",returning.transform,new Vector2(15.5f,1.25f),"CẦU MẤT? ĐI BẰNG TRẦN!",3.2f);
            AddFruit(world,new[]{new Vector2(7,.25f),new Vector2(11,.25f),new Vector2(18,.25f),new Vector2(26,.25f),new Vector2(31,.25f),new Vector2(35,.25f)});returning.SetActive(false);
        }
        static void BuildFinale()
        {
            Echo();var outbound=New("OUTBOUND - resets when the berry is taken",world);var returning=New("RETURN - the orchard strikes back",world);var heist=Heist(46,outbound,returning);
            Berry(outbound.transform,"A - Outbound UP",new Vector2(4,.24f),true,"Ascend over the first bed.");Berry(outbound.transform,"B - Outbound DOWN",new Vector2(11,2.36f),false,"Descend before the ceiling bed.");SpikeBed(outbound.transform,"01 - Outbound floor bed",6,9,false);SpikeBed(outbound.transform,"02 - Outbound ceiling bed",13,15.5f,true);
            var gate=Gate(outbound.transform,"03 - Shadow toll gate",20.8f);EchoPlate(outbound.transform,"Open outbound gate",18,null,new[]{gate});
            Gun(outbound.transform,"04 - Triple welcome",27,Vector2.left,new[]{.2f,1.05f,.2f},new Vector2(23,26),true,.7f);
            var firstPress=Press(outbound.transform,"05 - A favour from your shadow",33.7f,.65f);EchoPlate(outbound.transform,"Outbound press plate",30,null,null,null,firstPress);
            SpikeBed(returning.transform,"06 - Return floor bed east",33,37,false);Berry(returning.transform,"C - Return UP east",new Vector2(39.8f,.24f),true,"Return above the new floor bed.");Berry(returning.transform,"D - Return DOWN central",new Vector2(31,2.36f),false,"Land west of the east bed.");
            var secondPress=Press(returning.transform,"07 - Shadow betrayal on the return",25.5f,.65f);EchoPlate(returning.transform,"Return press plate",29,null,null,null,secondPress,heist);
            SpikeBed(returning.transform,"08 - Return floor bed west",18,22,false);Berry(returning.transform,"E - Return UP west",new Vector2(23.5f,.24f),true,"The old ceiling traps are now off. Cross the new floor spikes.");Berry(returning.transform,"F - Return DOWN before home",new Vector2(10.5f,2.36f),false,"Leave the ceiling at x10.5. The old floor bed is off.");
            Gun(returning.transform,"09 - Final three shots",6.3f,Vector2.right,new[]{.2f,.95f,.2f},new Vector2(7.4f,10),true,.8f);
            var lastGate=Gate(returning.transform,"10 - Last word belongs to the shadow",2.5f);EchoPlate(returning.transform,"Wait for your shadow at home",4,null,new[]{lastGate},null,null,heist);
            Sign("First clue",world,new Vector2(2.5f,1.4f),"ĐI LẤY DÂU… RỒI CÒN PHẢI VỀ!",4.1f);Sign("Middle clue",outbound.transform,new Vector2(29.5f,1.6f),"BÓNG GIÚP HAY HẠI?",3);Sign("Long return clue",returning.transform,new Vector2(43,1.3f),"CẢ KHU VƯỜN ĐỔI BẪY KHI MÀY QUAY LẠI",4.4f);Sign("Last clue",returning.transform,new Vector2(3.8f,1.3f),"CHƯA VỀ ĐƯỢC ĐÂU… CHỜ BÓNG!",3.8f);
            AddFruit(world,new[]{new Vector2(2.6f,.25f),new Vector2(7,2.35f),new Vector2(14,.25f),new Vector2(22,.25f),new Vector2(29,.25f),new Vector2(36,.25f),new Vector2(41,.25f),new Vector2(44,.25f)});returning.SetActive(false);
        }
        static Chapter3Heist Heist(float treasureX,GameObject outbound,GameObject returning)
        {
            var heist=mixedLevel.gameObject.AddComponent<Chapter3Heist>();
            var treasure=Sprite("Gold strawberry - take it then return home",world,new Vector2(treasureX,.32f),Frames("Items/Fruits/Strawberry.png").First(),11);treasure.color=new Color(1,.8f,.15f,1);treasure.transform.localScale=Vector3.one*1.6f;
            var circle=treasure.gameObject.AddComponent<CircleCollider2D>();circle.isTrigger=true;circle.radius=.15f;treasure.gameObject.AddComponent<Chapter3Treasure>().Configure(heist);
            var carry=Sprite("Carried golden strawberry",player.transform,new Vector2(1.3f,.54f),treasure.sprite,14);carry.color=treasure.color;carry.transform.localScale=Vector3.one*.8f;carry.gameObject.SetActive(false);
            heist.Configure(player,treasure.gameObject,carry.gameObject,new[]{outbound},new[]{returning},mixedObjective);mixedObjective.text="LẤY DÂU VÀNG Ở CUỐI ĐƯỜNG · MANG VỀ NHÀ";
            House();Exit(1.3f,world,heist);Sign("Gold berry clue",world,new Vector2(treasureX,1.2f),"DÂU ĐÂY! LẤY RỒI CHẠY VỀ",3.1f);return heist;
        }
        static void House()
        {
            var home=New("Home - return here with the gold berry",world).transform;
            Quad("House body",home,new Vector2(1.3f,.5f),new Vector2(.95f,1),new Color32(205,154,90,255),2);
            var roof=Quad("Roof left",home,new Vector2(1.02f,1.05f),new Vector2(.7f,.16f),new Color32(147,72,85,255),3);roof.transform.rotation=Quaternion.Euler(0,0,32);
            roof=Quad("Roof right",home,new Vector2(1.58f,1.05f),new Vector2(.7f,.16f),new Color32(147,72,85,255),3);roof.transform.rotation=Quaternion.Euler(0,0,-32);
            Quad("Door",home,new Vector2(1.3f,.3f),new Vector2(.35f,.6f),new Color32(69,46,69,255),3);Sign("Home sign",home,new Vector2(1.3f,1.65f),"NHÀ",1.1f);
        }
        static void Exit(float x,Transform parent,Chapter3Heist heist=null)
        {
            var go=New(heist!=null?"Home goal - gold berry required":"Exit goal - reach on the floor",parent);go.transform.position=new Vector2(x,.43f);
            var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(.55f,.86f);box.isTrigger=true;var goal=go.AddComponent<GravityLevelGoal>();goal.Configure(mixedLevel);goal.RequireTreasure(heist);
            if(heist!=null)return;
            Quad("Gate post west",go.transform,new Vector2(x-.3f,.5f),new Vector2(.1f,1),Metal,4);Quad("Gate post east",go.transform,new Vector2(x+.3f,.5f),new Vector2(.1f,1),Metal,4);Quad("Finish lintel",go.transform,new Vector2(x,1),new Vector2(.74f,.12f),Gold,5);Sign("Finish",parent,new Vector2(x,1.4f),"VỀ ĐÍCH!",1.8f);
        }
        static GameObject Gate(Transform parent,string name,float x)
        {
            var go=New(name,parent);go.transform.position=new Vector2(x,.75f);var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(.24f,1.5f);box.sharedMaterial=PhysicsMaterial();
            Quad("Gate frame",go.transform,new Vector2(x,.75f),new Vector2(.24f,1.5f),Metal,6);for(int i=0;i<6;i++)Quad("Gate stripe "+i,go.transform,new Vector2(x,.12f+i*.25f),new Vector2(.27f,.07f),Gold,7);return go;
        }
        static void Echo()
        {
            var sr=Sprite("Delayed Shadow - records real poses",world,player.transform.position,player.GetComponent<SpriteRenderer>().sprite,10);sr.color=new Color(.55f,.25f,.9f,.55f);
            var body=sr.gameObject.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.gravityScale=0;body.interpolation=RigidbodyInterpolation2D.Interpolate;body.useFullKinematicContacts=true;
            var box=sr.gameObject.AddComponent<BoxCollider2D>();box.size=new Vector2(.14f,.24f);box.offset=new Vector2(0,-.02f);box.isTrigger=true;sr.gameObject.AddComponent<DelayedShadow>().Configure(player,body,sr,box,1.35f);
        }
        static Chapter3EchoSwitch EchoPlate(Transform parent,string name,float x,GameObject[] on=null,GameObject[] off=null,Chapter3Turret gun=null,Chapter3Crusher press=null,Chapter3Heist heist=null)
        {
            var go=New(name+" - ECHO ONLY",parent);go.transform.position=new Vector2(x,.12f);var box=go.AddComponent<BoxCollider2D>();box.isTrigger=true;box.size=new Vector2(.5f,.36f);
            var lamp=Quad("Purple pressure plate",go.transform,new Vector2(x,.025f),new Vector2(.5f,.05f),new Color32(202,91,255,255),5);var plate=go.AddComponent<Chapter3EchoSwitch>();plate.Configure(on??new GameObject[0],off??new GameObject[0],gun,press,heist,lamp);
            Quad("Echo plate centre",go.transform,new Vector2(x,.055f),new Vector2(.12f,.025f),new Color32(244,218,255,255),6);return plate;
        }
        static Chapter3Trigger PlayerPlate(Transform parent,string name,float x,Chapter3Turret gun,Chapter3Crusher press,Chapter3Heist heist=null)
        {
            var go=New(name+" - PLAYER ONLY",parent);go.transform.position=new Vector2(x,1.3f);var box=go.AddComponent<BoxCollider2D>();box.isTrigger=true;box.size=new Vector2(.35f,2.6f);var trigger=go.AddComponent<Chapter3Trigger>();trigger.Configure(gun,press,heist);return trigger;
        }
        static Chapter3Turret Gun(Transform parent,string name,float x,Vector2 direction,float[] heights,Vector2 zone,bool auto,float warn)
        {
            var root=New(name,parent).transform;var gun=root.gameObject.AddComponent<Chapter3Turret>();var points=new Transform[heights.Length];
            for(int i=0;i<heights.Length;i++)
            {
                var point=new Vector2(x,heights[i]);points[i]=New("Muzzle "+(i+1),root).transform;points[i].position=point;
                Quad("Turret casing "+i,root,point-direction*.15f,new Vector2(.28f,.20f),Metal,7);Quad("Barrel "+i,root,point-direction*.035f,new Vector2(.18f,.065f),new Color32(225,194,126,255),8);
            }
            var beam=Quad("WARNING - red shot path",root,new Vector2(x+direction.x*3.5f,heights[0]),new Vector2(7,.025f),new Color(1,.16f,.14f,.55f),9).gameObject;beam.SetActive(false);var pool=new Chapter3Projectile[5];
            for(int i=0;i<pool.Length;i++)
            {
                var bullet=New("Pooled shot "+i,root);bullet.transform.position=new Vector2(x,heights[0]);var body=bullet.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.gravityScale=0;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;body.useFullKinematicContacts=true;
                var hit=bullet.AddComponent<CircleCollider2D>();hit.radius=.045f;hit.isTrigger=true;Quad("Hot core",bullet.transform,bullet.transform.position,new Vector2(.16f,.055f),new Color32(255,225,90,255),13);pool[i]=bullet.AddComponent<Chapter3Projectile>();bullet.SetActive(false);
            }
            gun.Configure(player,points,pool,beam,direction,zone,auto,heights.Length,warn);return gun;
        }
        static Chapter3Crusher Press(Transform parent,string name,float x,float warn)
        {
            var root=New(name,parent).transform;var press=root.gameObject.AddComponent<Chapter3Crusher>();var raised=New("Raised waypoint",root).transform;raised.position=new Vector2(x,2.96f);var lowered=New("Lowered waypoint",root).transform;lowered.position=new Vector2(x,.34f);
            Quad("Crusher guide",root,new Vector2(x,1.6f),new Vector2(.05f,2.6f),new Color32(108,91,117,150),1);
            var go=New("Falling head - solid with separate damage sensor",root);go.transform.position=raised.position;var body=go.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.interpolation=RigidbodyInterpolation2D.Interpolate;
            var solid=go.AddComponent<BoxCollider2D>();solid.size=new Vector2(.7f,.64f);solid.sharedMaterial=PhysicsMaterial();Quad("Metal head",go.transform,raised.position,new Vector2(.7f,.64f),Metal,7);Quad("Yellow lip",go.transform,(Vector2)raised.position+Vector2.down*.27f,new Vector2(.72f,.08f),Gold,8);
            var hurt=New("Crusher damage trigger",go.transform);var box=hurt.AddComponent<BoxCollider2D>();box.isTrigger=true;box.size=new Vector2(.74f,.67f);hurt.AddComponent<GameplayHazard>();
            var warning=Quad("WARNING - crusher landing column",root,new Vector2(x,1.25f),new Vector2(.8f,2.5f),new Color(1,.2f,.1f,.17f),3).gameObject;warning.SetActive(false);press.Configure(player,body,raised,lowered,warning,warn);return press;
        }
        static void Bridge(Transform parent,string name,float left,float right,float top){Block(name,parent,new Vector2((left+right)*.5f,top-.075f),new Vector2(right-left,.15f));}
        static void Pit(float left,float right)
        {
            Quad("Pit - dark water",world,new Vector2((left+right)*.5f,-.45f),new Vector2(right-left,.65f),new Color32(40,26,65,255),1);var go=New("Pit damage below the stepping stones",world);go.transform.position=new Vector2((left+right)*.5f,-.4f);var box=go.AddComponent<BoxCollider2D>();box.isTrigger=true;box.size=new Vector2(right-left,.12f);go.AddComponent<GameplayHazard>();
        }
        static void MovingSaw(Transform parent,string name,float x,float low,float high)
        {
            var root=New(name,parent).transform;var a=New("Low waypoint",root).transform;a.position=new Vector2(x,low);var b=New("High waypoint",root).transform;b.position=new Vector2(x,high);var frames=Frames("Traps/Saw/On (38x38).png");var sr=Sprite("Moving saw",root,a.position,frames[0],7);sr.gameObject.AddComponent<SpriteAnimation>().Play(frames);
            var body=sr.gameObject.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.interpolation=RigidbodyInterpolation2D.Interpolate;var circle=sr.gameObject.AddComponent<CircleCollider2D>();circle.isTrigger=true;circle.radius=.16f;sr.gameObject.AddComponent<GameplayHazard>();sr.gameObject.AddComponent<GravityPatrol>().Configure(body,a,b,player);
        }
        static void AddFruit(Transform parent,Vector2[] positions){for(int i=0;i<positions.Length;i++)Fruit(parent,positions[i],i);}
        static void MixedSurface(Transform parent,string name,float left,float right,bool upside)
        {
            var go=New(name,parent);go.transform.position=new Vector2(left,upside?Height:0);go.transform.localScale=new Vector3(1,upside?-1:1,1);go.AddComponent<Grid>().cellSize=new Vector3(.16f,.16f,1);
            var map=New("Paint terrain here",go.transform).AddComponent<Tilemap>();var renderer=map.gameObject.AddComponent<TilemapRenderer>();renderer.sharedMaterial=material;if(upside)map.color=new Color(.8f,.7f,1,1);
            for(int x=0;x<Mathf.CeilToInt((right-left)/.16f);x++)for(int y=-4;y<0;y++)map.SetTile(new Vector3Int(x,y,0),tiles["Green Grass 07-"+(y==-1?"00":y==-4?"02":"01")]);
            var box=go.AddComponent<BoxCollider2D>();box.offset=new Vector2((right-left)*.5f,-.32f);box.size=new Vector2(right-left,.64f);box.sharedMaterial=PhysicsMaterial();
        }
        static Text MixedHud(GameObject ui,string name,float y,string value)
        {
            var canvas=ui.GetComponentsInChildren<Canvas>(true).First(x=>x.renderMode==RenderMode.ScreenSpaceOverlay);var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));go.transform.SetParent(canvas.transform,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.anchoredPosition=new Vector2(0,y);rect.sizeDelta=new Vector2(960,42);var text=go.GetComponent<Text>();text.font=font;text.fontSize=24;text.alignment=TextAnchor.MiddleCenter;text.color=new Color32(255,228,153,255);text.text=value;text.raycastTarget=false;var outline=go.AddComponent<Outline>();outline.effectColor=new Color32(25,15,50,255);outline.effectDistance=new Vector2(2,-2);return text;
        }
        static void MixedScenery(float length,int index)
        {
            var root=New("Orchard dusk - editable scenery",world).transform;var sky=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Environments/Orchard/Orchard Sky.png").OfType<Sprite>().FirstOrDefault();
            var palette=new[]{Color.white,new Color(.55f,.55f,.72f),new Color(.47f,.44f,.7f),new Color(.50f,.55f,.76f),new Color(.4f,.46f,.62f),new Color(.38f,.35f,.6f)};
            if(sky!=null){var sr=Sprite("Evening orchard",root,new Vector2(length*.5f,1.3f),sky,-20);sr.transform.localScale=new Vector3((length+8)/sky.bounds.size.x,5/sky.bounds.size.y,1);sr.color=palette[index];}
            var props=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Environments/Orchard/Orchard Props.png").OfType<Sprite>().ToArray();var tree=props.FirstOrDefault(x=>x.name.IndexOf("Tree",StringComparison.OrdinalIgnoreCase)>=0);
            if(tree!=null)for(int i=0;i<Mathf.CeilToInt(length/3);i++){var sr=Sprite("Distant tree "+i,root,new Vector2(i*3,.9f),tree,-10);sr.transform.localScale=Vector3.one*(1.1f+i%3*.15f);sr.color=new Color(.4f,.35f,.6f,.6f);}
            for(int i=0;i<length;i++)Quad("Firefly "+i,root,new Vector2(i+.6f,.65f+(i*7%17)*.08f),new Vector2(.025f,.025f),new Color32(226,234,144,170),-8);
        }
        static void WireMixedLevels()
        {
            var home=PrefabUtility.LoadPrefabContents(Home);
            try
            {
                var data=new SerializedObject(home.GetComponent<HomeMenuController>());var levels=data.FindProperty("chapters").GetArrayElementAtIndex(2).FindPropertyRelative("levelScenes");if(levels.arraySize<6)levels.arraySize=6;for(int i=0;i<6;i++)levels.GetArrayElementAtIndex(i).stringValue=MixedNames[i];data.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(home,Home);
            }
            finally{PrefabUtility.UnloadPrefabContents(home);}
            var list=EditorBuildSettings.scenes.ToList();foreach(string name in MixedNames){string path=ExpansionFolder+name+".unity";int i=list.FindIndex(s=>s.path==path);if(i<0)list.Add(new EditorBuildSettingsScene(path,true));else list[i]=new EditorBuildSettingsScene(path,true);}EditorBuildSettings.scenes=list.ToArray();
        }
        static void CheckMixedRoutes(PlayerMovementSettings settings)
        {
            Require(settings!=null,"Chapter 3 movement profile is missing.");
            float g=Mathf.Abs(Physics2D.gravity.y)*settings.GravityScale;
            Require(g>0&&settings.MoveSpeed>0&&settings.JumpSpeed>0,"movement profile must allow movement/jumping");
            float apex=settings.JumpSpeed*settings.JumpSpeed/(2*g);
            Require(apex>.78f&&apex<1.3f,"jump height must reach return steps and stay below locked gates");
            Require(!settings.AutoRun,"heist levels require moving left to return home");
            float y=0,v=0,t=0;
            while(y<2.32f&&t<5){v=Mathf.Min(v+g*.005f,settings.MaxFallSpeed);y+=v*.005f;t+=.005f;}
            float flipDistance=t*settings.MoveSpeed+.12f;
            // Distance from each directed berry to the first dangerous edge, in travel direction.
            foreach(float margin in new[]{2f,1.9f,2f,2.5f,3.9f,2.8f,1.5f})Require(flipDistance<margin,"a gravity change cannot finish before a spike bed/bank with this movement profile");
            // Gate height is above a full single jump; its echo switch is reachable from either side.
            Require(apex+.24f<1.5f,"shadow gates must require a switch");
            Require(settings.MoveSpeed*settings.MoveSpeed/(2*Mathf.Max(settings.Acceleration,.01f))<.3f,"braking distance is too long for warned crushers");
            File.WriteAllText("Logs/Chapter3Expansion/RouteChecks.result","PASS: directed flip clearances, return step jump height, gate height and braking margins. These are trajectory checks, not a simulated playthrough.");
        }
        static T[] Components<T>(Scene s) where T:Component=>s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
        static void Require(bool value,string message){if(!value)throw new InvalidOperationException("Chapter 3: "+message);}
        static void ValidateMixedScene(Scene s,int index)
        {
            if(index==1){ValidateRunawayDoorScene(s);return;}
            Require(Components<PlayerController>(s).Length==1&&Components<GameplayLevel>(s).Length==1&&Components<ChapterRun>(s).Length==1,"one player, level and shared UI: "+s.name);Require(Components<GravityLevelGoal>(s).Length==1,"one finish trigger: "+s.name);
            bool heist=index==1||index==4||index==5,echo=index==2||index==4||index==5;
            Require(Components<Chapter3Heist>(s).Length==(heist?1:0),"heist state: "+s.name);Require(Components<DelayedShadow>(s).Length==(echo?1:0),"shadow: "+s.name);Require(Components<RunnerMotor>(s).Length==0,"manual input: "+s.name);
            foreach(var root in s.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0,"missing script on "+t.name);
            foreach(var gun in Components<Chapter3Turret>(s))
            {
                var d=new SerializedObject(gun);Require(gun.WarningSeconds>=.35f,"turret must warn");foreach(string key in new[]{"player","warning"})Require(d.FindProperty(key).objectReferenceValue!=null,"turret reference "+key);
                foreach(string key in new[]{"muzzles","projectiles"}){var a=d.FindProperty(key);Require(a.arraySize>=3,"turret pool/muzzles");for(int n=0;n<a.arraySize;n++)Require(a.GetArrayElementAtIndex(n).objectReferenceValue!=null,"empty turret slot");}
            }
            foreach(var press in Components<Chapter3Crusher>(s))
            {var d=new SerializedObject(press);foreach(string key in new[]{"player","head","raised","lowered","warning"})Require(d.FindProperty(key).objectReferenceValue!=null,"crusher reference "+key);}
            foreach(var sw in Components<Chapter3EchoSwitch>(s)){var d=new SerializedObject(sw);Require(d.FindProperty("lamp").objectReferenceValue!=null,"echo plate light");}
            if(heist)
            {
                var d=new SerializedObject(Components<Chapter3Heist>(s)[0]);foreach(string key in new[]{"player","treasure","carriedIcon","objective"})Require(d.FindProperty(key).objectReferenceValue!=null,"heist reference "+key);Require(d.FindProperty("outboundOnly").arraySize>0&&d.FindProperty("returnOnly").arraySize>0,"two heist phases");Require(!((GameObject)d.FindProperty("returnOnly").GetArrayElementAtIndex(0).objectReferenceValue).activeSelf,"return phase starts inactive");
            }
        }
        [MenuItem("Tools/Jumpberry/Chapter 3/Check Mixed Levels Without Playing")]
        public static void CheckMixedLevels()
        {
            GravityLevelChecks.CheckPhysics();CheckMixedRoutes(AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>(SettingsPath));
            for(int i=1;i<6;i++)
            {
                string path=ExpansionFolder+MixedNames[i]+".unity";var current=SceneManager.GetSceneByPath(path);bool open=current.IsValid()&&current.isLoaded;if(!open)current=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);try{ValidateMixedScene(current,i);}finally{if(!open)EditorSceneManager.CloseScene(current,true);}
            }
            File.WriteAllText("Logs/Chapter3Expansion/Build.result","PASS: levels 2-6 authored, linked to Chapter 3, existing scenes preserved. Heist/echo/gravity phases, player-only vs echo-only triggers, turret warning/pool references and missing-script checks passed. No Play Mode or Android build. Manual phone playthrough remains.");
        }
        static void MixedOverview(int index,float length)
        {
            var previous=RenderTexture.active;var target=new RenderTexture(3200,500,24);var position=camera.transform.position;float size=camera.orthographicSize;
            ulong originalMask=EditorSceneManager.GetSceneCullingMask(scene),cameraMask=camera.overrideSceneCullingMask;
            ulong isolatedMask=EditorSceneManager.CalculateAvailableSceneCullingMask();EditorSceneManager.SetSceneCullingMask(scene,isolatedMask);camera.overrideSceneCullingMask=isolatedMask;
            try
            {camera.scene=scene;camera.targetTexture=target;camera.transform.position=new Vector3(length*.5f,1.3f,-10);camera.orthographicSize=length/12.8f+.06f;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;var texture=new Texture2D(3200,500,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,3200,500),0,0);texture.Apply();File.WriteAllBytes("Logs/Chapter3Expansion/Level0"+(index+1)+".png",texture.EncodeToPNG());Object.DestroyImmediate(texture);}
            finally{EditorSceneManager.SetSceneCullingMask(scene,originalMask);camera.overrideSceneCullingMask=cameraMask;RenderTexture.active=previous;camera.targetTexture=null;camera.transform.position=position;camera.orthographicSize=size;target.Release();Object.DestroyImmediate(target);}
        }
    }
    [InitializeOnLoad]
    static class Chapter3ExpansionImport
    {
        const string Request="Logs/Chapter3Expansion/Create.command";
        static Chapter3ExpansionImport(){EditorApplication.delayCall+=Run;}
        static void Run()
        {
            if(!File.Exists(Request))return;
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=Run;return;}
            try{GravityLevelBuilder.CreateMixedLevels();File.Delete(Request);if(File.Exists("Logs/Chapter3Gravity/Create.command"))File.Delete("Logs/Chapter3Gravity/Create.command");}
            catch(Exception e){File.WriteAllText("Logs/Chapter3Expansion/Build.result","FAIL: "+e);Debug.LogException(e);}
        }
    }
}
