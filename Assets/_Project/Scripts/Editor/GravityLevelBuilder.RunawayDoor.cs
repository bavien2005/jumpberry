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
        public const string RunawayName="Level 02 - Catch That Exit";
        public const string RunawayPath=ExpansionFolder+RunawayName+".unity";
        const string OldHeistPath=ExpansionFolder+"Level 02 - Strawberry Heist.unity";
        const string DoorAudioFolder="Assets/_Project/Audio/RunawayDoor/";
        const string DoorBankPath=DoorAudioFolder+"RunawayDoorSounds.asset";
        const float DoorLength=34.56f;
        [MenuItem("Tools/Jumpberry/Chapter 3/Set Up Level 2 - Catch That Exit")]
        public static void CreateRunawayDoorLevel()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first.");
            PreserveOpenDoorScenes();
            Directory.CreateDirectory("Logs/Chapter3Runaway");
            if(File.Exists(RunawayPath)&&File.ReadAllText(RunawayPath).Contains("::PixelAdventure.Gameplay.RunawayDoorPuzzle"))
            {CheckExistingRunaway();WireRunaway();EditorSceneManager.OpenScene(RunawayPath);File.WriteAllText("Logs/Chapter3Runaway/Build.result","PASS: existing Runaway Door scene preserved, checked and wired.");return;}
            string old=File.Exists(RunawayPath)?RunawayPath:OldHeistPath;string guid=AssetDatabase.AssetPathToGUID(old);var previous=EditorSceneManager.GetSceneManagerSetup();
            string backup="Logs/Chapter3Runaway/Backup-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");Directory.CreateDirectory(backup);
            if(File.Exists(old)){File.Copy(old,backup+"/"+Path.GetFileName(old));if(File.Exists(old+".meta"))File.Copy(old+".meta",backup+"/"+Path.GetFileName(old)+".meta");}
            try
            {
                EnsureRunawaySoundSet();AssetDatabase.SaveAssets();CheckRunawayRules();
                material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("9dfc825aed78fcd4ba02077103263b40"));font=AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Resources/Fonts & Materials/BeVietnamPro-ExtraBold.ttf");
                tiles=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Tilemaps/Pixel Adventure Maps/Terrain Tiles.asset").OfType<Tile>().ToDictionary(t=>t.name);square=Square();var actorPrefab=EnsurePlayer(EnsureSettings());
                scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                if(old==OldHeistPath&&File.Exists(old)){string error=AssetDatabase.MoveAsset(old,RunawayPath);if(!string.IsNullOrEmpty(error))throw new IOException(error);}
                world=New("Level 2 - Catch That Exit - authored v1").transform;
                var cam=New("Main Camera");cam.tag="MainCamera";camera=cam.AddComponent<Camera>();cam.AddComponent<AudioListener>();camera.orthographic=true;camera.orthographicSize=2.35f;camera.transform.position=new Vector3(4.1f,1.4f,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(47,81,101,255);camera.allowHDR=false;camera.allowMSAA=false;
                var actor=(GameObject)PrefabUtility.InstantiatePrefab(actorPrefab,scene);actor.name="Player";actor.transform.position=new Vector2(1.2f,.14f);player=actor.GetComponent<PlayerController>();
                var follow=cam.AddComponent<RunnerCamera>();Set(follow,d=>{Ref(d,"target",actor.transform);d.FindProperty("minimumX").floatValue=4.1f;d.FindProperty("maximumX").floatValue=DoorLength-4.1f;d.FindProperty("cameraY").floatValue=1.4f;d.FindProperty("lookAhead").floatValue=.45f;});
                MixedScenery(DoorLength,1);var sky=world.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(x=>x.name=="Evening orchard");if(sky!=null)sky.color=new Color(.78f,.84f,.82f,1);
                var terrain=New("Paintable banks - open sky",world).transform;MixedSurface(terrain,"West bank",0,7.1f,false);MixedSurface(terrain,"Main bank",8.2f,26.85f,false);MixedSurface(terrain,"East bank",27.85f,DoorLength,false);Pit(7.1f,8.2f);Pit(26.85f,27.85f);
                foreach(float x in new[]{-.08f,DoorLength+.08f}){var wall=New("Boundary",terrain).AddComponent<BoxCollider2D>();wall.transform.position=new Vector2(x,1.5f);wall.size=new Vector2(.16f,3);wall.sharedMaterial=PhysicsMaterial();}
                Bridge(world,"Bait lever step 1",10.15f,11.05f,.4f);Bridge(world,"Bait lever step 2",11.35f,12.25f,.85f);Bridge(world,"Bait lever perch",12.45f,13.85f,1.3f);
                Bridge(world,"Bypass step 1",17.5f,18.4f,.45f);Bridge(world,"Bypass step 2",18.6f,19.5f,1);Bridge(world,"Bypass step 3",19.7f,20.8f,1.3f);Bridge(world,"Overpass west",20.2f,22.65f,1.3f);Bridge(world,"Overpass east - cross above the door",23.75f,31.5f,1.3f);
                SpikeBed(world,"Short spike bait before bypass",15.15f,15.52f,false);SpikeBed(world,"Greedy shortcut on the return",20.9f,21.23f,false);
                var ui=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(UI),scene);var run=ui.GetComponent<ChapterRun>();Set(run,d=>d.FindProperty("previewChapterIndex").intValue=2);
                var hud=ui.GetComponentInChildren<GameplayHud>(true);hud.stageLabel.text="CHƯƠNG 3 · MÀN 2";
                var level=New("Gameplay Level").AddComponent<GameplayLevel>();Set(level,d=>d.FindProperty("finishAtExit").boolValue=true);var puzzle=level.gameObject.AddComponent<RunawayDoorPuzzle>();
                var sounds=New("Door puzzle audio - editable sources",world).AddComponent<RunawayDoorAudio>();sounds.Configure(player,EnsureRunawaySoundSet(),DoorSource(sounds.transform,"Footsteps and cage wheels",76),DoorSource(sounds.transform,"Warnings and reactions",40),DoorSource(sounds.transform,"Bridges cage and levers",48));
                var door=DoorArtwork(out var visual,out var feet,out var grin,out var scared,out var surprise,out var eyes);door.gameObject.AddComponent<RunawayDoorExit>().Configure(puzzle);
                var cage=DoorCage(out var cageFeet,out var lights);var cue=Quad("Cage landing shadow",world,new Vector2(23.2f,.03f),new Vector2(1.05f,.035f),new Color(1,.3f,.16f,.25f),8);cue.enabled=false;
                var shutter=New("Far escape shutter - lever closes this",world);shutter.transform.position=new Vector2(30.7f,.4f);var stop=shutter.AddComponent<BoxCollider2D>();stop.size=new Vector2(.24f,.8f);stop.sharedMaterial=PhysicsMaterial();
                Quad("Shutter metal",shutter.transform,new Vector2(30.7f,.4f),new Vector2(.22f,.8f),Metal,7);for(int i=0;i<4;i++)Quad("Shutter stripe "+i,shutter.transform,new Vector2(30.7f,.1f+i*.2f),new Vector2(.27f,.06f),new Color32(100,227,255,255),8);shutter.SetActive(false);
                var bait=Sprite("Strawberry bait released by the upper lever",world,new Vector2(23.2f,.25f),Frames("Items/Fruits/Strawberry.png").First(),9).gameObject;bait.SetActive(false);
                var dust=new SpriteRenderer[7];for(int i=0;i<dust.Length;i++){dust[i]=Quad("Authored dust puff "+i,world,Vector2.zero,new Vector2(.05f,.05f),Gold,13);dust[i].enabled=false;}
                puzzle.Configure(player,level,door,visual,feet,cageFeet,grin,scared,surprise,eyes,dust,lights,cage,cue,shutter,bait,sounds);
                DoorSwitch(puzzle,DoorPuzzleAction.DecoyBell,"Tempting big gold button",new Vector2(10,.0f),true);
                DoorSwitch(puzzle,DoorPuzzleAction.ReleaseBait,"Upper strawberry release lever",new Vector2(13.3f,1.3f),false);
                DoorSwitch(puzzle,DoorPuzzleAction.CloseShutter,"Upper escape shutter lever",new Vector2(28.8f,1.3f),false);
                DoorSwitch(puzzle,DoorPuzzleAction.DropCage,"Remote cage pressure plate",new Vector2(25.2f,0),true);
                WireDoor(new Vector2(13.3f,1.55f),new Vector2(23.2f,1.15f),2.95f,new Color32(238,163,84,255));WireDoor(new Vector2(28.8f,1.5f),new Vector2(30.7f,.75f),3.15f,new Color32(94,211,237,255));WireDoor(new Vector2(25.2f,.13f),new Vector2(23.2f,2.5f),3.0f,new Color32(219,108,126,255));
                DoorHinge(puzzle,sounds,"01 - Chase bridge folds away",7.1f,8.2f,new Vector2(6.35f,7.1f),false);DoorHinge(puzzle,sounds,"02 - The cage gets the last laugh",26.85f,27.85f,new Vector2(26.1f,26.85f),true);
                DoorTunnel(32.8f);DoorTunnel(29.4f);Quad("Underground escape pipe",world,new Vector2(31.1f,-.28f),new Vector2(3.4f,.08f),new Color32(151,108,73,255),3);
                Vector2[] fruit={new Vector2(3,.25f),new Vector2(7.65f,.8f),new Vector2(13.4f,1.58f),new Vector2(15.3f,.85f),new Vector2(21.3f,1.55f),new Vector2(26,.25f),new Vector2(31.1f,1.55f)};AddFruit(world,fruit);level.Configure(player,run,fruit.Length);hud.fruitLabel.text="0 / "+fruit.Length;
                Physics2D.SyncTransforms();ValidateRunawayDoorScene(scene);if(!EditorSceneManager.SaveScene(scene,RunawayPath))throw new IOException("Could not save Level 2.");
                if(!string.IsNullOrEmpty(guid)&&AssetDatabase.AssetPathToGUID(RunawayPath)!=guid)throw new InvalidOperationException("Scene GUID changed.");
                RunawayOverview();WireRunaway();AssetDatabase.SaveAssets();CheckExistingRunaway();
                File.WriteAllText("Logs/Chapter3Runaway/Build.result","PASS: Level 2 replaced with fleeing exit, two latching puzzle levers, upper bypass, timed reusable cage, decoy bell, two recovering hinge traps, final cage escape, 15 new audio clips, authored effects and no instruction text. Original scene backed up and GUID preserved. No Play Mode or Android build. Full manual playthrough remains.");EditorSceneManager.OpenScene(RunawayPath);
            }
            catch
            {for(int i=0;i<previous.Length;i++)if(previous[i].path==OldHeistPath&&File.Exists(RunawayPath))previous[i].path=RunawayPath;if(previous.Length>0)EditorSceneManager.RestoreSceneManagerSetup(previous);throw;}
        }
        static Rigidbody2D DoorArtwork(out Transform visual,out Transform[] feet,out GameObject grin,out GameObject scared,out GameObject surprise,out SpriteRenderer[] eyes)
        {
            Vector2 p=new Vector2(4.8f,.4f);var root=New("The fleeing exit - real goal stays locked until caught",world);root.transform.position=p;
            var body=root.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.gravityScale=0;body.interpolation=RigidbodyInterpolation2D.Interpolate;body.useFullKinematicContacts=true;
            var box=root.AddComponent<BoxCollider2D>();box.isTrigger=true;box.size=new Vector2(.6f,.8f);
            visual=New("Editable door artwork",root.transform).transform;
            Quad("Door frame shadow",visual,p,new Vector2(.65f,.84f),new Color32(67,47,66,255),8);Quad("Door gold frame",visual,p,new Vector2(.59f,.78f),new Color32(243,195,92,255),9);Quad("Door wooden panel",visual,p,new Vector2(.47f,.66f),new Color32(173,106,58,255),10);
            for(int i=0;i<3;i++)Quad("Wood seam "+i,visual,p+new Vector2((i-1)*.13f,0),new Vector2(.018f,.65f),new Color32(125,76,48,255),11);
            Quad("Door knob",visual,p+new Vector2(.18f,-.06f),new Vector2(.075f,.075f),Gold,13);
            eyes=new SpriteRenderer[2];for(int i=0;i<2;i++)
            {float x=p.x+(i==0?-.115f:.09f);eyes[i]=Quad("Eye white "+i,visual,new Vector2(x,.55f),new Vector2(.145f,.13f),Color.white,12);Quad("Eye pupil "+i,visual,new Vector2(x+.015f,.54f),new Vector2(.045f,.065f),new Color32(42,33,52,255),13);}
            grin=New("Smug grin",visual);Quad("Smile shadow",grin.transform,p+new Vector2(-.03f,-.17f),new Vector2(.24f,.075f),new Color32(59,37,51,255),12);Quad("Cheeky teeth",grin.transform,p+new Vector2(-.03f,-.15f),new Vector2(.2f,.035f),new Color32(255,248,220,255),13);
            scared=New("Caught - shocked mouth",visual);Quad("Open mouth",scared.transform,p+new Vector2(-.02f,-.15f),new Vector2(.12f,.16f),new Color32(61,37,53,255),13);scared.SetActive(false);
            surprise=New("Surprise icon - geometry only",visual);Quad("Alert stroke",surprise.transform,p+new Vector2(.18f,.62f),new Vector2(.04f,.15f),Gold,14);Quad("Alert dot",surprise.transform,p+new Vector2(.18f,.50f),new Vector2(.04f,.04f),Gold,14);surprise.SetActive(false);
            feet=new Transform[2];for(int i=0;i<2;i++){var foot=New("Door leg "+i,visual).transform;foot.position=new Vector2(p.x+(i==0?-.17f:.17f),.045f);Quad("Shoe",foot,foot.position,new Vector2(.18f,.075f),new Color32(86,54,48,255),12);feet[i]=foot;}
            return body;
        }
        static Transform DoorCage(out Transform[] feet,out SpriteRenderer[] lamps)
        {
            var cage=New("Capture cage - drops misses resets and runs",world).transform;cage.position=new Vector2(23.2f,2.5f);
            for(int i=0;i<5;i++)Quad("Cage bar "+i,cage,new Vector2(22.76f+i*.22f,3.06f),new Vector2(.045f,1.04f),new Color32(129,139,157,255),15);
            Quad("Cage roof",cage,new Vector2(23.2f,3.6f),new Vector2(1.05f,.12f),new Color32(86,98,124,255),16);Quad("Cage base",cage,new Vector2(23.2f,2.55f),new Vector2(1.05f,.10f),new Color32(86,98,124,255),16);
            Quad("Cage rope",world,new Vector2(23.2f,3.6f),new Vector2(.035f,.60f),new Color32(162,123,79,255),2);
            lamps=new SpriteRenderer[2];for(int i=0;i<2;i++)lamps[i]=Quad("Circuit status "+i,cage,new Vector2(23.03f+i*.34f,3.6f),new Vector2(.12f,.065f),new Color(1,.25f,.15f,1),17);
            feet=new Transform[2];for(int i=0;i<2;i++){feet[i]=New("Secret cage leg "+i,cage).transform;feet[i].position=new Vector2(23.2f+(i==0?-.32f:.32f),2.5f);Quad("Cage shoe",feet[i],feet[i].position,new Vector2(.23f,.075f),new Color32(114,68,53,255),17);feet[i].gameObject.SetActive(false);}
            return cage;
        }
        static void DoorSwitch(RunawayDoorPuzzle puzzle,DoorPuzzleAction action,string name,Vector2 p,bool button)
        {
            var root=New(name,world);root.transform.position=p;var box=root.AddComponent<BoxCollider2D>();box.isTrigger=true;box.size=new Vector2(button?.5f:.34f,.35f);box.offset=new Vector2(0,.16f);
            Quad("Switch base",root.transform,p+Vector2.up*.025f,new Vector2(button?.62f:.38f,.05f),Metal,5);
            var cap=Quad("Movable cap",root.transform,p+Vector2.up*.075f,new Vector2(button?.48f:.28f,.07f),action==DoorPuzzleAction.CloseShutter?new Color32(104,225,255,255):Gold,6);
            if(!button){var lever=Quad("Lever handle",root.transform,p+new Vector2(0,.21f),new Vector2(.05f,.24f),new Color32(201,162,108,255),6);lever.transform.rotation=Quaternion.Euler(0,0,-25);}
            var lamp=Quad("Switch light",root.transform,p+new Vector2(.25f,.16f),new Vector2(.07f,.07f),Gold,7);
            if(action==DoorPuzzleAction.ReleaseBait)Sprite("Berry symbol",root.transform,p+new Vector2(-.3f,.25f),Frames("Items/Fruits/Strawberry.png").First(),7);
            if(action==DoorPuzzleAction.DecoyBell){Quad("Tempting button glint",root.transform,p+new Vector2(-.08f,.105f),new Vector2(.10f,.02f),Color.white,7);}
            root.AddComponent<DoorPuzzleSwitch>().Configure(puzzle,action,cap.transform,lamp);
        }
        static void WireDoor(Vector2 from,Vector2 to,float overhead,Color color)
        {
            var root=New("Visible circuit wire - no instruction text",world).transform;
            Quad("Cable rise",root,new Vector2(from.x,(from.y+overhead)*.5f),new Vector2(.018f,overhead-from.y),color,1);Quad("Cable across",root,new Vector2((from.x+to.x)*.5f,overhead),new Vector2(Mathf.Abs(from.x-to.x),.018f),color,1);Quad("Cable descent",root,new Vector2(to.x,(to.y+overhead)*.5f),new Vector2(.018f,overhead-to.y),color,1);
        }
        static void DoorHinge(RunawayDoorPuzzle puzzle,RunawayDoorAudio audio,string name,float left,float right,Vector2 zone,bool finale)
        {
            var root=New(name,world);root.transform.position=new Vector2(left,0);var body=root.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.gravityScale=0;body.interpolation=RigidbodyInterpolation2D.Interpolate;
            var go=New("Hinged board - solid top",root.transform);var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(right-left,.10f);box.offset=new Vector2((right-left)*.5f,-.05f);box.sharedMaterial=PhysicsMaterial();
            Quad("Wood board",go.transform,new Vector2((left+right)*.5f,-.05f),new Vector2(right-left,.10f),new Color32(184,124,67,255),4);var cue=Quad("Crack flash",go.transform,new Vector2((left+right)*.5f,.01f),new Vector2(right-left-.1f,.02f),new Color32(255,200,68,255),5);cue.enabled=false;
            root.AddComponent<DoorTrapBridge>().Configure(player,puzzle,audio,body,cue,zone,finale);
        }
        static void DoorTunnel(float x)
        {
            var root=New("Escape burrow - comes back out the other hole",world).transform;Quad("Burrow frame",root,new Vector2(x,.35f),new Vector2(.62f,.7f),new Color32(137,91,54,255),3);Quad("Burrow dark entrance",root,new Vector2(x,.3f),new Vector2(.44f,.6f),new Color32(50,49,59,255),4);
        }
        static AudioSource DoorSource(Transform parent,string name,int priority)
        {
            var go=New(name,parent);var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=false;source.spatialBlend=0;source.dopplerLevel=0;source.reverbZoneMix=0;source.priority=priority;source.ignoreListenerPause=false;source.volume=0;return source;
        }
        static RunawayDoorSoundSet EnsureRunawaySoundSet()
        {
            var existing=AssetDatabase.LoadAssetAtPath<RunawayDoorSoundSet>(DoorBankPath);if(existing!=null)return existing;
            string[][] names={new[]{"Door_Step_1","Door_Step_2"},new[]{"Door_Startle"},new[]{"Lever_Latch"},new[]{"Cage_Warning"},new[]{"Cage_Fall"},new[]{"Door_Caught"},new[]{"Cage_Miss"},new[]{"Cage_Drag"},new[]{"Bridge_Creak"},new[]{"Bridge_Fall"},new[]{"Door_Tease"},new[]{"Decoy_Bell"},new[]{"Door_Bump"},new[]{"Door_Unlock"}};
            float[] gains={.22f,.45f,.64f,.50f,.80f,.72f,.50f,.32f,.55f,.68f,.44f,.52f,.48f,.62f};
            var bank=ScriptableObject.CreateInstance<RunawayDoorSoundSet>();
            try
            {
                AssetDatabase.ImportAsset(DoorAudioFolder.TrimEnd('/'),ImportAssetOptions.ForceSynchronousImport);var data=new SerializedObject(bank);var list=data.FindProperty("sounds");list.arraySize=names.Length;
                for(int i=0;i<names.Length;i++)
                {
                    var entry=list.GetArrayElementAtIndex(i);entry.FindPropertyRelative("cue").enumValueIndex=i;entry.FindPropertyRelative("volume").floatValue=gains[i];entry.FindPropertyRelative("pitchVariation").floatValue=i==0||i==7?.025f:0;var clips=entry.FindPropertyRelative("clips");clips.arraySize=names[i].Length;
                    for(int j=0;j<names[i].Length;j++)
                    {
                        string path=DoorAudioFolder+names[i][j]+".wav";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=AssetImporter.GetAtPath(path) as AudioImporter;if(importer==null)throw new IOException("Missing sound "+path);
                        importer.forceToMono=true;importer.loadInBackground=false;var d=new SerializedObject(importer);var normalize=d.FindProperty("m_Normalize");if(normalize!=null){normalize.boolValue=false;d.ApplyModifiedPropertiesWithoutUndo();}
                        var settings=importer.defaultSampleSettings;settings.preloadAudioData=true;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;importer.defaultSampleSettings=settings;importer.SaveAndReimport();clips.GetArrayElementAtIndex(j).objectReferenceValue=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    }
                }
                data.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.CreateAsset(bank,DoorBankPath);AssetDatabase.SaveAssets();return bank;
            }
            catch{Object.DestroyImmediate(bank);throw;}
        }
        static void PreserveOpenDoorScenes()
        {
            // The user already requested saving before setup. Preserve every regular open scene,
            // including an untitled scene, rather than abandoning the setup or discarding edits.
            string backup="Logs/Chapter3Runaway/OpenScenes-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            for(int i=0;i<SceneManager.sceneCount;i++)
            {
                var current=SceneManager.GetSceneAt(i);if(!current.isLoaded||EditorSceneManager.IsPreviewScene(current)||!current.isDirty)continue;
                Directory.CreateDirectory(backup);
                if(!string.IsNullOrEmpty(current.path)&&File.Exists(current.path))File.Copy(current.path,backup+"/"+i+"-"+Path.GetFileName(current.path),false);
                string path=current.path;
                if(string.IsNullOrEmpty(path)||!path.StartsWith("Assets/",StringComparison.Ordinal))
                {
                    const string saved="Assets/_Project/Scenes/Saved Before Level 2";Folder(saved);
                    path=AssetDatabase.GenerateUniqueAssetPath(saved+"/Saved Scene "+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity");
                }
                if(!EditorSceneManager.SaveScene(current,path))throw new IOException("Could not preserve edited scene: "+current.name);
            }
        }
        static void WireRunaway()
        {
            EditorBuildSettings.scenes=EditorBuildSettings.scenes.Select(s=>s.path==OldHeistPath?new EditorBuildSettingsScene(RunawayPath,s.enabled):s).ToArray();WireMixedLevels();
        }
        static void CheckRunawayRules()
        {
            for(int i=0;i<32;i++)
            {
                var flags=(DoorPuzzleFlags)i;bool allowed=(i&7)==7&&(i&8)==0;
                Require(RunawayDoorRules.CanCapture(flags,23.2f,23.2f,.46f)==allowed,"capture requires both circuits and herding; caught door cannot be captured twice");
                Require(!RunawayDoorRules.CanCapture(flags,24,23.2f,.46f),"empty cage cannot win");
            }
            var settings=EnsureSettings();float g=Mathf.Abs(Physics2D.gravity.y)*settings.GravityScale;Require(g>0,"world gravity");
            float jump=settings.JumpSpeed*settings.JumpSpeed/(2*g),distance=2*settings.JumpSpeed/g*settings.MoveSpeed;
            Require(jump>.85f&&distance>1.20f,"upper route, hinge gaps and the closed shutter remain jumpable");Require(!settings.AutoRun,"puzzle needs left/right movement");Require(1.3f+jump+.24f<2.5f,"a full bypass jump stays below the raised cage");
            Require(25.2f-23.2f>1.65f,"remote plate must not scare the baited door away");Require(23.75f-22.65f>.98f,"cage can fall through the upper-route opening");
        }
        static void ValidateRunawayDoorScene(Scene current)
        {
            Require(Components<PlayerController>(current).Length==1&&Components<ChapterRun>(current).Length==1&&Components<GameplayLevel>(current).Length==1,"one player, shared UI and gameplay level");
            Require(Components<RunawayDoorPuzzle>(current).Length==1&&Components<RunawayDoorExit>(current).Length==1&&Components<DoorPuzzleSwitch>(current).Length==4,"one fleeing goal and four distinct switches");
            Require(Components<DoorTrapBridge>(current).Length==2&&Components<RunawayDoorAudio>(current).Length==1,"two recovering bridge traps and one sound controller");
            Require(Components<Chapter3Heist>(current).Length==0&&Components<GravityBerry>(current).Length==0&&Components<GravityFeedback>(current).Length==0,"old heist/gravity content removed from Level 2");
            Require(!Components<UnityEngine.UI.Text>(current).Any(t=>t.GetComponentInParent<ChapterRun>()==null),"no world instruction text");
            Require(Components<FruitPickup>(current).Length==7,"seven optional fruit");
            var puzzle=Components<RunawayDoorPuzzle>(current).Single();var data=new SerializedObject(puzzle);
            foreach(string key in new[]{"player","level","door","doorVisual","grin","scared","surprise","cage","cageWarning","shutter","bait","audio"})Require(data.FindProperty(key).objectReferenceValue!=null,"puzzle reference "+key);
            foreach(string key in new[]{"feet","cageFeet","eyes","dust","circuitLights"}){var a=data.FindProperty(key);Require(a.arraySize>0,"effect array "+key);for(int i=0;i<a.arraySize;i++)Require(a.GetArrayElementAtIndex(i).objectReferenceValue!=null,"effect slot "+key);}
            var switches=Components<DoorPuzzleSwitch>(current);Require(switches.Select(s=>new SerializedObject(s).FindProperty("action").enumValueIndex).Distinct().Count()==4,"four different actions");
            foreach(var button in switches){var d=new SerializedObject(button);foreach(string key in new[]{"puzzle","cap","lamp"})Require(d.FindProperty(key).objectReferenceValue!=null,"switch reference "+key);}
            var audio=Components<RunawayDoorAudio>(current).Single();Require(audio.SoundSet!=null,"door sound set");foreach(DoorCue cue in Enum.GetValues(typeof(DoorCue)))Require(audio.SoundSet.TryGet(cue,out var sound)&&sound.clips!=null&&sound.clips.Length>0&&sound.clips.All(c=>c!=null),"door sound "+cue);
            var audioData=new SerializedObject(audio);foreach(string key in new[]{"player","movement","signals","mechanisms"})Require(audioData.FindProperty(key).objectReferenceValue!=null,"sound source "+key);
            foreach(var root in current.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0,"missing script "+t.name);
        }
        [MenuItem("Tools/Jumpberry/Chapter 3/Check Runaway Door Without Playing")]
        public static void CheckExistingRunaway()
        {
            CheckRunawayRules();var current=SceneManager.GetSceneByPath(RunawayPath);bool open=current.IsValid()&&current.isLoaded;if(!open)current=EditorSceneManager.OpenScene(RunawayPath,OpenSceneMode.Additive);
            try{ValidateRunawayDoorScene(current);}finally{if(!open)EditorSceneManager.CloseScene(current,true);}
            Directory.CreateDirectory("Logs/Chapter3Runaway");File.WriteAllText("Logs/Chapter3Runaway/Checks.result","PASS: all 32 puzzle flag combinations, capture window, remote plate spacing, jump clearances, shared UI, circuits, 14 audio cues / 15 clips, authored references and missing-script checks. These are Edit Mode/rule checks; live playthrough remains.");
        }
        static void RunawayOverview()
        {
            var previous=RenderTexture.active;var target=new RenderTexture(3200,700,24);var position=camera.transform.position;float size=camera.orthographicSize;
            ulong mask=EditorSceneManager.GetSceneCullingMask(scene),camMask=camera.overrideSceneCullingMask;ulong isolated=EditorSceneManager.CalculateAvailableSceneCullingMask();EditorSceneManager.SetSceneCullingMask(scene,isolated);camera.overrideSceneCullingMask=isolated;
            try
            {
                camera.scene=scene;camera.targetTexture=target;camera.transform.position=new Vector3(DoorLength*.5f,1.35f,-10);camera.orthographicSize=3.85f;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
                var texture=new Texture2D(3200,700,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,3200,700),0,0);texture.Apply();File.WriteAllBytes("Logs/Chapter3Runaway/Overview.png",texture.EncodeToPNG());Object.DestroyImmediate(texture);
            }
            finally{EditorSceneManager.SetSceneCullingMask(scene,mask);camera.overrideSceneCullingMask=camMask;RenderTexture.active=previous;camera.targetTexture=null;camera.transform.position=position;camera.orthographicSize=size;target.Release();Object.DestroyImmediate(target);}
        }
    }
    [InitializeOnLoad]
    static class RunawayDoorLevelImport
    {
        const string Request="Logs/Chapter3Runaway/Create.command";static bool busy;static double nextPoll;
        static RunawayDoorLevelImport(){EditorApplication.delayCall+=Poll;EditorApplication.update+=Poll;}
        static void Poll()
        {
            if(busy||!File.Exists(Request)||EditorApplication.timeSinceStartup<nextPoll)return;nextPoll=EditorApplication.timeSinceStartup+1;
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
            busy=true;
            try{GravityLevelBuilder.CreateRunawayDoorLevel();File.Delete(Request);}
            catch(Exception e){File.WriteAllText("Logs/Chapter3Runaway/Build.result","FAIL: "+e);if(File.Exists(Request)){File.Copy(Request,"Logs/Chapter3Runaway/Create.failed",true);File.Delete(Request);}Debug.LogException(e);}
            finally{busy=false;}
        }
    }
}
