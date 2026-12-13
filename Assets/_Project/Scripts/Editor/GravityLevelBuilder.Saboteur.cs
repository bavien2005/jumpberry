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
using Object=UnityEngine.Object;
namespace PixelAdventure.Editor
{
    public static partial class GravityLevelBuilder
    {
        const string LegacyGravityPath="Assets/_Project/Scenes/Levels/Chapter03/Level 01 - Upside Down Orchard.unity";
        const string SaboteurReceipt="Logs/Chapter3Saboteur/Build.result";
        [MenuItem("Tools/Jumpberry/Chapter 3/Set Up Level 1 - Outsmart the Saboteur")]
        public static void CreateSaboteurLevel()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first.");
            if(EditorSceneManager.GetSceneManagerSetup().Any(s=>SceneManager.GetSceneByPath(s.path).isDirty))throw new InvalidOperationException("Save edited scenes first. No edits were discarded.");
            Directory.CreateDirectory("Logs/Chapter3Saboteur");
            if(File.Exists(ScenePath)&&File.ReadAllText(ScenePath).Contains("SaboteurGoal"))
            {Wire();CheckExisting();EditorSceneManager.OpenScene(ScenePath);File.WriteAllText(SaboteurReceipt,"PASS: existing saboteur scene preserved and checked.");return;}
            var previous=EditorSceneManager.GetSceneManagerSetup();
            string oldPath=File.Exists(ScenePath)?ScenePath:LegacyGravityPath;
            string originalGuid=AssetDatabase.AssetPathToGUID(oldPath);
            if(File.Exists(oldPath))
            {
                string backup="Logs/Chapter3Saboteur/Backup-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(backup);
                File.Copy(oldPath,backup+"/"+Path.GetFileName(oldPath),false);
                if(File.Exists(oldPath+".meta"))File.Copy(oldPath+".meta",backup+"/"+Path.GetFileName(oldPath)+".meta",false);
            }
            Scene placeholder=default,authored=default;
            try
            {
                var loaded=SceneManager.GetSceneByPath(oldPath);
                if(loaded.IsValid()&&loaded.isLoaded){placeholder=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);EditorSceneManager.CloseScene(loaded,true);}
                if(oldPath==LegacyGravityPath&&File.Exists(oldPath))
                {string error=AssetDatabase.MoveAsset(oldPath,ScenePath);if(!string.IsNullOrEmpty(error))throw new InvalidOperationException(error);}
                Folder(Art);Folder(ExpansionFolder.TrimEnd('/'));
                material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("9dfc825aed78fcd4ba02077103263b40"));
                font=AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Resources/Fonts & Materials/BeVietnamPro-ExtraBold.ttf");
                tiles=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Tilemaps/Pixel Adventure Maps/Terrain Tiles.asset").OfType<Tile>().ToDictionary(t=>t.name);
                if(material==null||font==null)throw new InvalidOperationException("Existing art/font missing.");square=Square();CheckSaboteurRules();
                var actorPrefab=EnsurePlayer(EnsureSettings());authored=placeholder.IsValid()&&placeholder.isLoaded?placeholder:EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);scene=authored;SceneManager.SetActiveScene(scene);
                world=New("Level 1 - Outsmart the Saboteur - authored v1").transform;
                var cam=New("Main Camera");cam.tag="MainCamera";camera=cam.AddComponent<Camera>();cam.AddComponent<AudioListener>();
                camera.orthographic=true;camera.orthographicSize=2.25f;camera.transform.position=new Vector3(4.05f,1.2f,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(30,36,63,255);camera.allowHDR=false;camera.allowMSAA=false;
                var actor=(GameObject)PrefabUtility.InstantiatePrefab(actorPrefab,scene);actor.name="Player";actor.transform.position=new Vector2(1.2f,.14f);player=actor.GetComponent<PlayerController>();
                var follow=cam.AddComponent<RunnerCamera>();Set(follow,d=>{Ref(d,"target",actor.transform);d.FindProperty("minimumX").floatValue=4.05f;d.FindProperty("maximumX").floatValue=Length-4.05f;d.FindProperty("cameraY").floatValue=1.2f;d.FindProperty("lookAhead").floatValue=.6f;});
                MixedScenery(Length,5);var terrain=New("Editable floor - open sky",world).transform;
                MixedSurface(terrain,"Bank 1",0,12,false);MixedSurface(terrain,"Bank 2",12.65f,16,false);MixedSurface(terrain,"Bank 3",16.65f,22.1f,false);MixedSurface(terrain,"Bank 4",22.75f,24.3f,false);MixedSurface(terrain,"Bank 5",24.95f,Length,false);
                foreach(var gap in new[]{new Vector2(12,12.65f),new Vector2(16,16.65f),new Vector2(22.1f,22.75f),new Vector2(24.3f,24.95f)})Pit(gap.x,gap.y);
                foreach(float x in new[]{-.08f,Length+.08f}){var wall=New("Boundary",terrain).AddComponent<BoxCollider2D>();wall.transform.position=new Vector2(x,1.5f);wall.size=new Vector2(.16f,3);wall.sharedMaterial=PhysicsMaterial();}
                SpikeBed(world,"01 - Jump into the first ambush",4.4f,4.82f,false);SpikeBed(world,"02 - No straight walk through",14.1f,14.45f,false);SpikeBed(world,"03 - Landing bait",26,26.42f,false);
                Block("First low hurdle",world,new Vector2(6.3f,.11f),new Vector2(.4f,.22f));Block("Last low hurdle",world,new Vector2(28.1f,.11f),new Vector2(.4f,.22f));
                Quad("Overhead zip wire",world,new Vector2(Length*.5f,2.85f),new Vector2(Length,.025f),new Color32(137,127,146,255),2);
                var gates=new[]{SaboteurBarrier("Lock 1 - one hammer hit",9,1),SaboteurBarrier("Lock 2 - two hammer hits",18.8f,2),SaboteurBarrier("Lock 3 - two hits and retaliation",30,2)};
                var ambushes=new[]{SaboteurSection("01 - Bait the committed slam",new Vector2(3.2f,9.6f),new Vector2(3.4f,9.05f),gates[0],1,.48f,.42f,false),SaboteurSection("02 - The second swing follows the dodge",new Vector2(10.2f,19.4f),new Vector2(10.4f,18.85f),gates[1],2,.36f,.36f,false),SaboteurSection("03 - Last laugh",new Vector2(20,30.6f),new Vector2(20.2f,30.05f),gates[2],2,.32f,.34f,true)};
                CreateSaboteurActor(ambushes);
                Vector2[] positions={new Vector2(2.5f,.24f),new Vector2(4.6f,.8f),new Vector2(7.6f,.24f),new Vector2(11.4f,.24f),new Vector2(14.25f,.84f),new Vector2(20.8f,.24f),new Vector2(26.2f,.84f),new Vector2(31.5f,.24f)};AddFruit(world,positions);
                var ui=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(UI),scene);var run=ui.GetComponent<ChapterRun>();Set(run,d=>d.FindProperty("previewChapterIndex").intValue=2);
                var hud=ui.GetComponentInChildren<GameplayHud>(true);hud.stageLabel.text="CHƯƠNG 3 · MÀN 1";hud.fruitLabel.text="0 / "+positions.Length;
                var level=New("Gameplay Level").AddComponent<GameplayLevel>();level.Configure(player,run,positions.Length);Set(level,d=>d.FindProperty("finishAtExit").boolValue=true);
                SaboteurExit(level,gates);Physics2D.SyncTransforms();ValidateSaboteurScene(scene);
                if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("Could not save the new Level 1.");
                if(!string.IsNullOrEmpty(originalGuid)&&AssetDatabase.AssetPathToGUID(ScenePath)!=originalGuid)throw new InvalidOperationException("Scene GUID changed unexpectedly.");
                SaboteurOverview();Wire();AssetDatabase.SaveAssets();CheckExisting();
                File.WriteAllText(SaboteurReceipt,"PASS: Level 1 replaced with three committed-aim hammer arenas, five required lock hits, double follow-up attacks, dangerous hammer lift, final rebound, no instruction text, shared UI. Old scene backed up and original scene GUID preserved. Source compilation and Edit Mode checks passed. Manual playthrough remains. No Play Mode or Android build.");
                EditorSceneManager.OpenScene(ScenePath);
            }
            catch
            {
                if(authored.IsValid()&&authored.isLoaded&&SceneManager.sceneCount>1)EditorSceneManager.CloseScene(authored,true);
                for(int i=0;i<previous.Length;i++)if(previous[i].path==LegacyGravityPath&&File.Exists(ScenePath))previous[i].path=ScenePath;
                if(previous.Length>0)EditorSceneManager.RestoreSceneManagerSetup(previous);
                throw;
            }
        }
        static SaboteurGate SaboteurBarrier(string name,float x,int hits)
        {
            var root=New(name,world);root.transform.position=new Vector2(x,.775f);var solid=root.AddComponent<BoxCollider2D>();solid.size=new Vector2(.26f,1.55f);solid.sharedMaterial=PhysicsMaterial();
            var boards=new GameObject[8];
            for(int i=0;i<boards.Length;i++)
            {var sr=Quad("Wood plank "+i,root.transform,new Vector2(x,.09f+i*.195f),new Vector2(.42f,.14f),i%2==0?new Color32(173,105,58,255):new Color32(215,155,83,255),6);sr.transform.rotation=Quaternion.Euler(0,0,i%2==0?7:-7);boards[i]=sr.gameObject;}
            var hardware=New("Locks and keyholes",root.transform);var locks=new SpriteRenderer[hits];
            for(int i=0;i<hits;i++)
            {
                float y=.6f+i*.38f;Quad("Lock dark outline "+i,hardware.transform,new Vector2(x,y),new Vector2(.20f,.22f),new Color32(72,46,62,255),7);
                locks[i]=Quad("Gold lock "+i,hardware.transform,new Vector2(x,y),new Vector2(.14f,.16f),Gold,8);
                Quad("Keyhole "+i,hardware.transform,new Vector2(x,y),new Vector2(.025f,.065f),new Color32(66,42,57,255),9);
            }
            var debris=New("Broken timber - no collision",root.transform);
            for(int i=0;i<5;i++){var sr=Quad("Splinter "+i,debris.transform,new Vector2(x+(i-2)*.12f,.035f+i%2*.02f),new Vector2(.22f,.05f),new Color32(196,135,77,255),5);sr.transform.rotation=Quaternion.Euler(0,0,i*31);}
            debris.SetActive(false);var gate=root.AddComponent<SaboteurGate>();gate.Configure(solid,boards,debris,locks,hardware,hits);return gate;
        }
        static SaboteurAmbush SaboteurSection(string name,Vector2 zone,Vector2 limits,SaboteurGate gate,int combo,float track,float locked,bool retaliate)
        {
            var root=New(name,world).transform;var controller=root.gameObject.AddComponent<SaboteurAmbush>();float x=(zone.x+zone.y)*.5f;
            var anchor=New("Villain stand",root).transform;anchor.position=new Vector2(x,2.46f);
            Block("Villain balcony",root,new Vector2(x,2.12f),new Vector2(1.25f,.15f));
            Quad("Balcony bracket",root,new Vector2(x,2.03f),new Vector2(.08f,.22f),Metal,3);
            var head=New("Hammer - solid top can bait a jump",root);head.transform.position=new Vector2(x,3.1f);
            var body=head.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.gravityScale=0;body.interpolation=RigidbodyInterpolation2D.Interpolate;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            var solid=head.AddComponent<BoxCollider2D>();solid.size=new Vector2(.78f,.36f);solid.sharedMaterial=PhysicsMaterial();solid.enabled=false;
            Quad("Wood handle",head.transform,new Vector2(x,3.55f),new Vector2(.065f,.78f),new Color32(174,106,63,255),6);
            Quad("Dark outline",head.transform,new Vector2(x,3.1f),new Vector2(.84f,.42f),new Color32(39,39,59,255),7);
            var art=Quad("Hammer metal",head.transform,new Vector2(x,3.1f),new Vector2(.76f,.34f),new Color32(154,157,177,255),8);
            for(int i=0;i<3;i++){var stripe=Quad("Warning stripe "+i,head.transform,new Vector2(x-.24f+i*.24f,3.1f),new Vector2(.07f,.29f),Gold,9);stripe.transform.rotation=Quaternion.Euler(0,0,-25);}
            var hurt=New("Hammer damage sensor",head.transform);var damage=hurt.AddComponent<BoxCollider2D>();damage.isTrigger=true;damage.size=new Vector2(.82f,.39f);damage.enabled=false;hurt.AddComponent<GameplayHazard>();
            var lift=New("Lift warning - upward chevrons",head.transform);float y=3.63f;
            for(int i=0;i<2;i++)
            {var left=Quad("Up chevron left "+i,lift.transform,new Vector2(x-.055f,y+i*.12f),new Vector2(.035f,.15f),Gold,10);left.transform.rotation=Quaternion.Euler(0,0,-42);var right=Quad("Up chevron right "+i,lift.transform,new Vector2(x+.055f,y+i*.12f),new Vector2(.035f,.15f),Gold,10);right.transform.rotation=Quaternion.Euler(0,0,42);}
            lift.SetActive(false);
            var marker=New("Aim marker - yellow tracks, red locks",root);marker.transform.position=new Vector2(x,.025f);
            var light=Quad("Danger footprint",marker.transform,new Vector2(x,.025f),new Vector2(.9f,.035f),new Color(1,.78f,.15f,.7f),8);
            Quad("Crosshair vertical",marker.transform,new Vector2(x,.13f),new Vector2(.025f,.23f),new Color32(255,92,80,255),8);
            Quad("Crosshair horizontal",marker.transform,new Vector2(x,.13f),new Vector2(.25f,.025f),new Color32(255,92,80,255),8);
            Quad("Faint strike lane",marker.transform,new Vector2(x,1.4f),new Vector2(.78f,2.7f),new Color(1,.2f,.15f,.055f),2);marker.SetActive(false);
            Chapter3Projectile rebound=null;GameObject waveCue=null;
            if(retaliate)
            {
                var projectile=New("Authored retaliation shot",root);projectile.transform.position=new Vector2(x,.13f);
                var rb=projectile.AddComponent<Rigidbody2D>();rb.bodyType=RigidbodyType2D.Kinematic;rb.gravityScale=0;rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;rb.useFullKinematicContacts=true;
                var circle=projectile.AddComponent<CircleCollider2D>();circle.isTrigger=true;circle.radius=.045f;
                Quad("Rebound spark",projectile.transform,projectile.transform.position,new Vector2(.2f,.08f),new Color32(255,224,100,255),12);rebound=projectile.AddComponent<Chapter3Projectile>();projectile.SetActive(false);
                waveCue=Quad("Final retaliation warning",root,new Vector2(x,.13f),new Vector2(4.6f,.025f),new Color(1,.3f,.1f,.6f),8).gameObject;waveCue.SetActive(false);
            }
            controller.Configure(player,gate,body,solid,damage,art,marker,light,lift,anchor,zone,limits,combo,track,locked,rebound,waveCue);SaboteurAudioSetup.Attach(controller,player);return controller;
        }
        static void CreateSaboteurActor(SaboteurAmbush[] ambushes)
        {
            var sets=AssetDatabase.FindAssets("t:CharacterAnimations",new[]{"Assets/_Project/Animation/Characters"}).Select(g=>AssetDatabase.LoadAssetAtPath<CharacterAnimations>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            var look=sets.FirstOrDefault(s=>s.characterId=="ninja-frog")??sets.First(s=>s.characterId=="pink-man");
            var sr=Sprite("The saboteur - one villain moves between balconies",world,ambushes[0].BossAnchor.position,look.idle[0],12);sr.transform.localScale=Vector3.one*1.65f;
            var animator=sr.gameObject.AddComponent<SpriteAnimation>();animator.Play(look.idle,true,12);
            sr.gameObject.AddComponent<SaboteurDirector>().Configure(player,ambushes,animator,sr,look.idle,look.run,look.hit);
        }
        static void SaboteurExit(GameplayLevel level,SaboteurGate[] gates)
        {
            float x=32;var root=New("Exit - all three gates must be broken",world);root.transform.position=new Vector2(x,.42f);
            var trigger=root.AddComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=new Vector2(.52f,.84f);
            Quad("Exit post left",root.transform,new Vector2(x-.3f,.5f),new Vector2(.1f,1),Metal,5);Quad("Exit post right",root.transform,new Vector2(x+.3f,.5f),new Vector2(.1f,1),Metal,5);Quad("Exit lintel",root.transform,new Vector2(x,1.05f),new Vector2(.74f,.13f),Gold,6);
            var lights=new SpriteRenderer[gates.Length];for(int i=0;i<lights.Length;i++)lights[i]=Quad("Lock status "+i,root.transform,new Vector2(x-.18f+i*.18f,1.05f),new Vector2(.10f,.07f),new Color(1,.28f,.2f,1),7);
            root.AddComponent<SaboteurGoal>().Configure(level,gates,lights);
        }
        static void CheckSaboteurRules()
        {
            var plan=new SaboteurStrikePlan();plan.Track(4,new Vector2(1,10));plan.Commit();plan.Track(8,new Vector2(1,10));Require(Mathf.Approximately(plan.X,4),"committed hammer must not chase a dodge");
            plan.Reset();plan.Track(99,new Vector2(1,10));Require(Mathf.Approximately(plan.X,10),"aim stays inside the arena");plan.Track(-10,new Vector2(1,10));Require(Mathf.Approximately(plan.X,1),"left aim bound");
            Require(Mathf.Approximately(SaboteurAim.LandingX(new Vector2(5,.14f),Vector2.zero,12.753f,.14f,.7f),5),"stationary target");
            float right=SaboteurAim.LandingX(new Vector2(5,.8f),new Vector2(1.8f,2),12.753f,.14f,.7f);
            float left=SaboteurAim.LandingX(new Vector2(5,.8f),new Vector2(-1.8f,2),12.753f,.14f,.7f);Require(right>5&&left<5&&Mathf.Abs(right+left-10)<.001f,"landing prediction mirrors both directions");
            Require(!float.IsNaN(SaboteurAim.LandingX(Vector2.zero,Vector2.one,0,.14f,.7f)),"zero gravity prediction stays finite");
            var settings=EnsureSettings();float g=Mathf.Abs(Physics2D.gravity.y)*settings.GravityScale;
            Require(g>0&&settings.Acceleration>0,"positive gravity and braking");
            float apex=settings.JumpSpeed*settings.JumpSpeed/(2*g),distance=2*settings.JumpSpeed/g*settings.MoveSpeed;
            Require(distance>.85f,"floor gaps are jumpable");Require(apex+.24f<1.55f,"locks cannot be jumped over");
            Require(!settings.AutoRun&&!settings.AllowWallJump&&!settings.AllowDoubleJump,"manual single-jump movement is required for this lock puzzle");
            float available=.34f+.14f,timeToSpeed=settings.MoveSpeed/settings.Acceleration;
            float dodge=settings.MoveSpeed*(available-timeToSpeed*.5f);
            Require(dodge>.52f,"a committed stationary slam must leave enough movement distance to dodge");
        }
        static void ValidateSaboteurScene(Scene current)
        {
            Require(Components<PlayerController>(current).Length==1&&Components<ChapterRun>(current).Length==1&&Components<GameplayLevel>(current).Length==1,"one player, shared UI and level");
            Require(Components<SaboteurAmbush>(current).Length==3&&Components<SaboteurGate>(current).Length==3&&Components<SaboteurDirector>(current).Length==1,"three ambushes and one saboteur");
            Require(Components<SaboteurGoal>(current).Length==1&&Components<GravityLevelGoal>(current).Length==0,"gated exit");
            Require(Components<GravityBerry>(current).Length==0&&Components<DelayedShadow>(current).Length==0&&Components<GravityFeedback>(current).Length==0,"new Level 1 contains no old gravity or tutorial mechanics");
            Require(Components<FruitPickup>(current).Length==8,"eight optional fruit");
            Require(!Components<UnityEngine.UI.Text>(current).Any(t=>t.GetComponentInParent<ChapterRun>()==null),"no world tutorial text");
            foreach(var a in Components<SaboteurAmbush>(current))
            {
                var data=new SerializedObject(a);foreach(string field in new[]{"player","gate","hammer","solid","damage","hammerArt","targetLight","marker","liftCue","bossAnchor"})Require(data.FindProperty(field).objectReferenceValue!=null,"ambush reference "+field);
                Require(a.CommittedSeconds>=.34f&&a.FollowCommittedSeconds>=.3f,"warning remains visible before a committed slam");
                var head=(BoxCollider2D)data.FindProperty("solid").objectReferenceValue;var damage=(BoxCollider2D)data.FindProperty("damage").objectReferenceValue;
                Require(!head.enabled&&!damage.enabled&&damage.isTrigger,"hammer starts harmless above the route");
                Require(!((GameObject)data.FindProperty("marker").objectReferenceValue).activeSelf,"target marker starts hidden");
            }
            var gates=Components<SaboteurGate>(current);Require(gates.Sum(g=>g.HitsRequired)==5,"five deliberate gate hits across three arenas");
            foreach(var gate in gates)
            {
                var data=new SerializedObject(gate);Require(gate.Blocker!=null&&gate.Blocker.enabled&&gate.Blocker.size.y>1.5f,"locked gate collision");
                Require(data.FindProperty("intactBoards").arraySize==8&&data.FindProperty("locks").arraySize==gate.HitsRequired,"authored damage stages");
            }
            foreach(var root in current.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0,"missing script "+t.name);
        }
        static void SaboteurOverview()
        {
            var previous=RenderTexture.active;var target=new RenderTexture(3200,640,24);var position=camera.transform.position;float size=camera.orthographicSize;
            ulong mask=EditorSceneManager.GetSceneCullingMask(scene),camMask=camera.overrideSceneCullingMask;ulong isolated=EditorSceneManager.CalculateAvailableSceneCullingMask();EditorSceneManager.SetSceneCullingMask(scene,isolated);camera.overrideSceneCullingMask=isolated;
            try
            {
                camera.scene=scene;camera.targetTexture=target;camera.transform.position=new Vector3(Length*.5f,1.25f,-10);camera.orthographicSize=3.4f;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
                var image=new Texture2D(3200,640,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,3200,640),0,0);image.Apply();File.WriteAllBytes("Logs/Chapter3Saboteur/Overview.png",image.EncodeToPNG());Object.DestroyImmediate(image);
            }
            finally{EditorSceneManager.SetSceneCullingMask(scene,mask);camera.overrideSceneCullingMask=camMask;RenderTexture.active=previous;camera.targetTexture=null;camera.transform.position=position;camera.orthographicSize=size;target.Release();Object.DestroyImmediate(target);}
        }
    }
    [InitializeOnLoad]
    static class SaboteurLevelImport
    {
        const string Request="Logs/Chapter3Saboteur/Create.command";
        static double nextPoll;static bool busy;
        static SaboteurLevelImport(){EditorApplication.delayCall+=Run;EditorApplication.update+=Poll;}
        static void Poll()
        {
            if(busy||EditorApplication.timeSinceStartup<nextPoll)return;nextPoll=EditorApplication.timeSinceStartup+1;
            if(File.Exists(Request)&&!EditorApplication.isCompiling&&!EditorApplication.isUpdating&&!EditorApplication.isPlayingOrWillChangePlaymode)Run();
        }
        static void Run()
        {
            if(busy||!File.Exists(Request))return;
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=Run;return;}
            busy=true;
            try{GravityLevelBuilder.CreateSaboteurLevel();File.Delete(Request);}
            catch(Exception e)
            {
                File.WriteAllText("Logs/Chapter3Saboteur/Build.result","FAIL: "+e);
                // Keep one error receipt; do not rebuild or log repeatedly while a scene needs saving.
                if(File.Exists(Request)){File.Copy(Request,"Logs/Chapter3Saboteur/Create.failed",true);File.Delete(Request);}Debug.LogException(e);
            }
            finally{busy=false;}
        }
    }
}
