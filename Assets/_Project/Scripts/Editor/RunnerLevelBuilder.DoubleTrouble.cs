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

namespace PixelAdventure.Editor
{
    public static partial class RunnerLevelBuilder
    {
        public const string DoubleSceneName = "Level 04 - Double Trouble";
        public const string DoubleScenePath = "Assets/_Project/Scenes/Levels/Chapter02/" + DoubleSceneName + ".unity";

        [MenuItem("Tools/Jumpberry/Chapter 2/Create Level 4 - Double Trouble")]
        public static void BuildDoubleTrouble()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
            if (EditorSceneManager.GetSceneManagerSetup().Any(s => SceneManager.GetSceneByPath(s.path).isDirty))
                throw new InvalidOperationException("Save edited scenes first; no edits were discarded.");
            if (File.Exists(DoubleScenePath)) { WireChapter(); Debug.Log("Kept existing editable Level 4: " + DoubleScenePath); return; }
            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Resources/Fonts & Materials/BeVietnamPro-ExtraBold.ttf");
            material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("9dfc825aed78fcd4ba02077103263b40"));
            tiles = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Tilemaps/Pixel Adventure Maps/Terrain Tiles.asset").OfType<Tile>().ToDictionary(t => t.name);
            props = AssetDatabase.LoadAllAssetsAtPath(Art + "/Orchard Props.png").OfType<Sprite>().ToDictionary(s => s.name);
            square = WhiteSquare();
            Scene original = SceneManager.GetActiveScene();
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var cam = New("Main Camera"); cam.tag = "MainCamera";
                camera = cam.AddComponent<Camera>(); cam.AddComponent<AudioListener>();
                camera.orthographic = true; camera.orthographicSize = 1.2f;
                camera.allowHDR = camera.allowMSAA = false; camera.backgroundColor = new Color32(177, 201, 218, 255);
                cam.transform.position = new Vector3(2.23f, .35f, -10);
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath), scene);
                actor.name = "Runner Player"; actor.transform.position = new Vector3(1.28f, .14f, 0);
                player = actor.GetComponent<PlayerController>();
                Set(cam.AddComponent<RunnerCamera>(), d => { Ref(d, "target", actor.transform); d.FindProperty("maximumX").floatValue = 37.5f; });
                var scenery = New("Simple blue backdrop - editable").transform;
                var blue = Frames("Background/Blue.png")[0];
                var backdrop = Sprite("Blue diamond background", scenery, new Vector2(24, .35f), blue, -100);
                backdrop.drawMode = SpriteDrawMode.Tiled; backdrop.size = new Vector2(62, 5);
                BuildExpansionGround(new[] { new Vector2Int(84, 94) }, false);
                var traps = New("Double troll chains - same sequence every attempt").transform;
                JumpThenSlide(traps, 0, "01");
                DoubleBridge(traps);
                ReturnSaw(traps);
                JumpThenSlide(traps, 24.8f, "04 - Final remix");
                var fruitRoot = New("Optional fruit - editable pickups").transform;
                var fruitPositions = new[] { new Vector2(3,.18f), new Vector2(4.4f,.18f),
                    new Vector2(6.65f,.65f),new Vector2(8.5f,.06f),new Vector2(10.5f,.18f),
                    new Vector2(12,.18f),new Vector2(13.8f,.6f),new Vector2(14.85f,.6f),
                    new Vector2(16.5f,.18f),new Vector2(18,.18f),new Vector2(20,.18f),
                    new Vector2(22.65f,.6f),new Vector2(23.9f,.6f),new Vector2(26.3f,.18f),
                    new Vector2(28.5f,.18f),new Vector2(31.5f,.65f),new Vector2(33.3f,.06f),
                    new Vector2(35,.18f),new Vector2(36.4f,.18f) };
                for (int i = 0; i < fruitPositions.Length; i++) Fruit(fruitRoot, fruitPositions[i], i);
                var ui = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HomeMenuBuilder.RunnerUiPath), scene);
                var run = ui.GetComponent<ChapterRun>(); var hud = ui.GetComponentInChildren<GameplayHud>(true);
                hud.stageLabel.text = "CHƯƠNG 2 · MÀN 4"; hud.fruitLabel.text = "0 / " + fruitPositions.Length;
                var level = New("Gameplay Level").AddComponent<GameplayLevel>(); level.Configure(player, run, fruitPositions.Length);
                Set(level, d => d.FindProperty("finishAtExit").boolValue = true);
                var course = New("Runner Course - 400m").AddComponent<RunnerCourse>();
                var start = New("Start - 0m", course.transform).transform; start.position = new Vector2(1.28f, 0);
                var finish = New("Finish - 400m", course.transform).transform; finish.position = new Vector2(37.28f, 0);
                Prop("Finish arch", finish, "FinishArch", new Vector2(37.28f, 0), 1, 4);
                WorldText("Finish joke", finish, new Vector2(37.28f, .95f), "HẾT THẬT RỒI!", 1.6f, 34);
                Set(course, d => { Ref(d,"level",level); Ref(d,"startPoint",start); Ref(d,"finishPoint",finish);
                    Ref(d,"distanceLabel",ui.GetComponentsInChildren<Text>(true).Single(t=>t.name=="Distance Label"));
                    Ref(d,"distanceFill",ui.GetComponentsInChildren<Image>(true).Single(t=>t.name=="Distance Fill")); });
                EditorSceneManager.SaveScene(scene, DoubleScenePath);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            }
            WireChapter(); AssetDatabase.SaveAssets();
            Debug.Log("Created Chapter 2 Level 4. No APK/AAB build. " + DoubleScenePath);
        }
        static void JumpThenSlide(Transform parent, float offset, string prefix)
        {
            var group = New(prefix + " - Jump then slide", parent).transform;
            var spikes = New("A - Floor spikes rise", group); spikes.transform.position = new Vector2(6.56f + offset, -.25f);
            var hit = spikes.AddComponent<BoxCollider2D>(); hit.size = new Vector2(.32f,.12f); hit.isTrigger = true;
            spikes.AddComponent<GameplayHazard>();
            for(int i=0;i<2;i++) Sprite("Spike "+i,spikes.transform,new Vector2(6.48f+offset+i*.16f,-.25f),Frames("Traps/Spikes/Idle.png")[0],6);
            MovingTroll(spikes,group,new Vector2(6.56f+offset,.06f),5.3f+offset,.2f,false,null,null,
                "Jump over the spikes; immediately slide under the next block after landing.");
            var block = SolidShape("B - Sliding gray block",group,new Vector2(10.6f+offset,.16f),new Vector2(1.12f,.2f),Color.white,true);
            block.GetComponent<BoxCollider2D>().offset = new Vector2(.56f,.1f);
            var danger = block.GetComponentInChildren<GameplayHazard>().GetComponent<BoxCollider2D>(); danger.offset = new Vector2(.56f,.1f);
            UnityEngine.Object.DestroyImmediate(block.transform.GetChild(0).gameObject);
            var art = Sprite("Gray block artwork",block.transform,new Vector2(11.16f+offset,.26f),Frames("Traps/Platforms/Grey Off.png")[0],7);
            art.transform.localScale = new Vector3(1.12f/art.sprite.bounds.size.x,.2f/art.sprite.bounds.size.y,1);
            var promise=WorldText("Promise",group,new Vector2(7.1f+offset,.98f),"XONG RỒI?",1.25f,34);
            var joke=WorldText("Second trap reaction",group,new Vector2(8.5f+offset,.98f),"CÒN NỮA!",1.25f,34); joke.SetActive(false);
            MovingTroll(block,group,new Vector2(8+offset,.16f),6.55f+offset,.55f,false,promise,joke,
                "Low block: underside 0.16, slide top 0.12. Its collider/art move together.");
        }
        static void DoubleBridge(Transform parent)
        {
            var group = New("02 - Jump, land, jump again",parent).transform;
            var planks = new List<Transform>(); var colliders = new List<Collider2D>();
            for(int i=0;i<3;i++)
            {
                var plank=SolidShape("A - Cracked plank "+(i+1),group,new Vector2(13.52f+i*.16f,-.04f),new Vector2(.16f,.08f),new Color32(146,98,67,255));
                Quad("Plank highlight",plank.transform,(Vector2)plank.transform.position+Vector2.up*.022f,new Vector2(.14f,.012f),new Color32(220,175,114,255),6);
                planks.Add(plank.transform);colliders.Add(plank.GetComponent<Collider2D>());
            }
            var line=New("Crack trigger - move to tune",group).transform;line.position=new Vector2(12.7f,0);
            var bridge=New("A - Collapsing floor",group).AddComponent<RunnerCollapsingBridge>();
            Set(bridge,d=> { Ref(d,"player",player);Ref(d,"triggerLine",line);d.FindProperty("warningSeconds").floatValue=.36f;
                var a=d.FindProperty("planks");a.arraySize=3;var b=d.FindProperty("surfaces");b.arraySize=3;
                for(int i=0;i<3;i++){a.GetArrayElementAtIndex(i).objectReferenceValue=planks[i];b.GetArrayElementAtIndex(i).objectReferenceValue=colliders[i];} });
            var landing=SolidShape("B - Fake safe landing - drops after contact",group,new Vector2(14.48f,-.04f),new Vector2(.48f,.08f),new Color32(150,111,80,255));
            Quad("Crack",landing.transform,new Vector2(14.48f,-.005f),new Vector2(.014f,.06f),new Color32(65,52,53,255),7);
            var body=landing.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.interpolation=RigidbodyInterpolation2D.Interpolate;
            var intact=WorldText("Landing promise",group,new Vector2(14.48f,.97f),"CHỖ NÀY CHẮC!",1.5f,32);
            var broken=WorldText("Landing reaction",group,new Vector2(14.48f,.97f),"À... KHÔNG!",1.5f,34);broken.SetActive(false);
            Set(landing.AddComponent<RunnerStepDrop>(),d=> {Ref(d,"player",player);Ref(d,"movingBody",body);Ref(d,"surface",landing.GetComponent<Collider2D>());
                Ref(d,"intactLabel",intact);Ref(d,"brokenLabel",broken);d.FindProperty("landingGraceSeconds").floatValue=.2f;});
        }
        static void ReturnSaw(Transform parent)
        {
            var group=New("03 - Saw outward then faster return",parent).transform;
            var saw=New("A then B - Returning saw",group);saw.transform.position=new Vector2(25.2f,.135f);
            var body=saw.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;
            var danger=saw.AddComponent<CircleCollider2D>();danger.radius=.135f;danger.isTrigger=true;saw.AddComponent<GameplayHazard>();
            var art=Sprite("Spinning blade",saw.transform,(Vector2)saw.transform.position,Frames("Traps/Saw/Off.png")[0],8);
            art.transform.localScale=Vector3.one*.31f/art.sprite.bounds.size.y;
            var line=New("Saw trigger line",group).transform;line.position=new Vector2(21,0);
            var end=New("Turnaround - left stop",group).transform;end.position=new Vector2(22,.135f);
            var retract=New("Retract below floor",group).transform;retract.position=new Vector2(25.2f,-.6f);
            var before=WorldText("Saw outward reaction",group,new Vector2(23,.98f),"NÉ ĐƯỢC RỒI!",1.6f,34);
            var after=WorldText("Saw return reaction",group,new Vector2(24.2f,.98f),"QUAY LẠI NÈ!",1.6f,34);after.SetActive(false);
            Set(saw.AddComponent<RunnerReturnSaw>(),d=> {Ref(d,"player",player);Ref(d,"movingBody",body);Ref(d,"danger",danger);
                Ref(d,"triggerLine",line);Ref(d,"turnaround",end);Ref(d,"retractPoint",retract);Ref(d,"blade",art.transform);
                Ref(d,"outwardLabel",before);Ref(d,"returnLabel",after);});
            for(float x=22;x<25.3f;x+=.16f)Quad("Saw floor rail",group,new Vector2(x,-.065f),new Vector2(.12f,.025f),new Color32(86,98,110,255),4);
        }
    }
}
