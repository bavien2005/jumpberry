using System;
using System.Linq;
using PixelAdventure.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PixelAdventure.Editor
{
    public static partial class TrollLevelBuilder
    {
        [MenuItem("Tools/Jumpberry/Review Chapter 1 Trap Fairness")]
        public static void ReviewFairness()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Review outside Play Mode.");
            Scene original=SceneManager.GetActiveScene();
            foreach(string file in new[]{"Level 03 - Green","Level 04 - Pink","Level 05 - Blue","Level 06 - Purple"})
            {
                string path=Levels+file+".unity";Scene scene=SceneManager.GetSceneByPath(path);
                bool loaded=scene.IsValid()&&scene.isLoaded;
                if(!loaded)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                try
                {
                    foreach(var trap in Find<TrollTrap>(scene))
                    {
                        var data=new SerializedObject(trap);
                        bool disappear=data.FindProperty("action").enumValueIndex==1;
                        bool launcher=data.FindProperty("launchVelocity").vector2Value!=Vector2.zero;
                        float minimum=disappear?0.25f:launcher?(data.FindProperty("launchVelocity").vector2Value.y>1?0.35f:0.45f):0.2f;
                        if(!disappear&&!launcher)data.FindProperty("returnToStart").boolValue=true;
                        data.FindProperty("delay").floatValue=Mathf.Max(minimum,data.FindProperty("delay").floatValue);
                        data.ApplyModifiedPropertiesWithoutUndo();
                    }
                    if(file.Contains("03"))FairGreen(scene);
                    if(file.Contains("04"))
                    {
                        var actor=Find<PlayerController>(scene).Single();spriteMaterial=actor.GetComponent<SpriteRenderer>().sharedMaterial;
                        if(Vector2.Distance(actor.transform.position,new Vector2(1.76f,-0.83f))<0.02f)actor.transform.position=new Vector3(1.2f,-0.86f,0);
                        Transform route=Root(scene,"Fairness Routes")?.transform;
                        if(route==null)route=new GameObject("Fairness Routes").transform;
                        OneWayPlatform(route,"Upper right - approach ledge",new Vector2(3.65f,-0.84f),0.32f);
                        if(route.Find("Lower pendulum - retreat clearance")==null)
                        {
                            var ball=Find<GameplayHazard>(scene).Single(h=>h.transform.position.x>3.7f&&h.transform.position.x<4&&h.transform.position.y< -2);
                            ball.transform.parent.position+=Vector3.up*0.24f;
                            Child("Lower pendulum - retreat clearance",route);
                        }
                    }
                    if(file.Contains("06"))FairPurple(scene);
                    EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                }
                finally{if(!loaded)EditorSceneManager.CloseScene(scene,true);}
            }
            if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Tools/Jumpberry/Fix Level 3 Bottom Fruit Access")]
        public static void FixGreenBottomFruitAccess()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Fix outside Play Mode.");
            string path=Levels+"Level 03 - Green.unity";
            Scene original=SceneManager.GetActiveScene();Scene scene=SceneManager.GetSceneByPath(path);
            bool loaded=scene.IsValid()&&scene.isLoaded;
            if(!loaded)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try
            {
                if(PlaceGreenBottomFruit(scene))
                {
                    EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                }
            }
            finally{if(!loaded)EditorSceneManager.CloseScene(scene,true);}
            if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
        }
        private static bool PlaceGreenBottomFruit(Scene scene)
        {
            var fruit=Find<FruitPickup>(scene).SingleOrDefault(f=>new SerializedObject(f).FindProperty("canFall").boolValue);
            if(fruit==null||Vector2.Distance(fruit.transform.position,new Vector2(0.42f,-2.17f))>0.03f)return false;
            Undo.RecordObject(fruit.transform,"Move bottom fruit onto the first platform");
            fruit.transform.position=new Vector3(0.55f,-1.91f,fruit.transform.position.z);
            if(SceneManager.GetActiveScene()==scene)Selection.activeGameObject=fruit.gameObject;
            return true;
        }
        private static void FairGreen(Scene scene)
        {
            PlaceGreenBottomFruit(scene);
            var player=Find<PlayerController>(scene).Single();spriteMaterial=player.GetComponent<SpriteRenderer>().sharedMaterial;
            Camera camera=Find<Camera>(scene).Single();
            Transform root=Root(scene,"Fairness Routes")?.transform;
            if(root==null)root=new GameObject("Fairness Routes").transform;
            var originalHeads=Find<GameplayHazard>(scene).Where(h=>h.transform.parent!=null&&h.transform.parent.name=="Traps").ToArray();
            var charge=originalHeads.Single(h=>h.transform.position.x>1.7f&&h.transform.position.x<1.9f&&h.transform.position.y< -2);
            var left=originalHeads.Single(h=>h.transform.position.x<0.5f);
            if(root.Find("Opening charge - Activation zone")==null)
            {
                var data=new SerializedObject(charge);
                charge.name="Rock Head - opening charge";
                charge.transform.localScale=Vector3.one*0.8f;
                charge.transform.position=new Vector3(1.77f,-2.232f,0);
                GameObject endpoint=(GameObject)data.FindProperty("position").GetArrayElementAtIndex(0).objectReferenceValue;
                endpoint.transform.SetParent(root,true);endpoint.name="Opening charge - End";
                endpoint.transform.position=new Vector3(3.81f,-2.232f,0);
                data.FindProperty("canFall").boolValue=false;data.FindProperty("moveSpeed").floatValue=1.25f;
                data.FindProperty("waitForPlayerReady").boolValue=true;data.FindProperty("movementDelay").floatValue=0.65f;
                var warning=Reaction(root,new Vector2(2.2f,-1.95f),camera);warning.name="Opening charge - Warning";
                data.FindProperty("movementWarning").objectReferenceValue=warning;data.ApplyModifiedPropertiesWithoutUndo();
                GameObject zone=Child("Opening charge - Activation zone",root);zone.transform.position=new Vector3(3,-2.14f,0);
                var box=zone.AddComponent<BoxCollider2D>();box.isTrigger=true;box.size=new Vector2(0.6f,0.44f);
                var trigger=zone.AddComponent<HazardActivationZone>();Set(trigger,s=>Ref(s,"hazard",charge));
                var leftData=new SerializedObject(left);leftData.FindProperty("waitForPlayerReady").boolValue=true;
                leftData.FindProperty("movementDelay").floatValue=0.75f;
                var leftWarning=Reaction(root,new Vector2(0.39f,-0.65f),camera);leftWarning.name="Left falling head - Warning";
                leftData.FindProperty("movementWarning").objectReferenceValue=leftWarning;leftData.ApplyModifiedPropertiesWithoutUndo();
            }
            if(root.Find("Opening jump - ceiling clearance")==null)
            {
                foreach(var map in Find<UnityEngine.Tilemaps.Tilemap>(scene).Where(m=>m.name=="Terrain"||m.name=="Terrain (8px Offset)"))
                {
                    for(int x=17;x<=23;x++)
                    {
                        var cell=new Vector3Int(x,-10,0);float worldX=map.GetCellCenterWorld(cell).x;
                        if(worldX>=2.8f&&worldX<=3.6f)map.SetTile(cell,null);
                    }
                    foreach(var collider in map.GetComponents<UnityEngine.Tilemaps.TilemapCollider2D>())collider.ProcessTilemapChanges();
                }
                Child("Opening jump - ceiling clearance",root).transform.position=new Vector3(3.2f,-1.56f,0);
            }
            if(root.Find("Opening jump - hanging block clearance")==null)
            {
                var brick=Find<UnityEngine.Tilemaps.Tilemap>(scene).Single(m=>m.name=="Blocks and Brick");
                brick.SetTile(new Vector3Int(20,-11,0),null);
                foreach(var collider in brick.GetComponents<UnityEngine.Tilemaps.TilemapCollider2D>())collider.ProcessTilemapChanges();
                Child("Opening jump - hanging block clearance",root).transform.position=new Vector3(3.35f,-1.88f,0);
            }
            var retreat=Find<TrollTrap>(scene).Single(t=>t.name.StartsWith("01 -"));
            Set(retreat,data=>data.FindProperty("returnToStart").boolValue=true);
            OneWayPlatform(root,"Upper gap - crossing ledge",new Vector2(1.91f,-0.6f),0.48f);
            // Broad one-way ledges make the fruit column climbable with ordinary single jumps.
            // Bait the fruit-linked falling head and step back before starting this climb.
            for(int i=0;i<6;i++)
            {
                string name="Left climb - "+(i+1).ToString("00");if(root.Find(name)!=null)continue;
                OneWayPlatform(root,name,new Vector2(0.39f,-2.04f+i*0.32f),0.48f);
            }
        }
        private static void OneWayPlatform(Transform root,string name,Vector2 top,float width)
        {
            if(root.Find(name)!=null)return;
            GameObject go=Child(name,root);go.transform.position=top+Vector2.down*0.04f;
            go.transform.localScale=new Vector3(width/0.32f,1,1);
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=Frames("Traps/Platforms/Grey Off.png").Single();sr.sharedMaterial=spriteMaterial;sr.sortingOrder=3;
            go.AddComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Static;
            var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(0.32f,0.04f);box.offset=new Vector2(0,0.02f);box.usedByEffector=true;
            var effector=go.AddComponent<PlatformEffector2D>();effector.useOneWay=true;effector.surfaceArc=180;effector.useOneWayGrouping=true;
        }
        private static void FairPurple(Scene scene)
        {
            var floor=Find<TrollTrap>(scene).Single(t=>t.name.StartsWith("02 -"));
            var floorData=new SerializedObject(floor);var impulse=floorData.FindProperty("launchVelocity");
            if(Vector2.Distance(impulse.vector2Value,new Vector2(-0.5f,4.2f))<0.01f)
            {impulse.vector2Value=new Vector2(-0.5f,5.6f);floorData.ApplyModifiedPropertiesWithoutUndo();}
            var pendulum=Root(scene,"Troll Traps").transform.Find("Final fruit pendulum");
            if(pendulum.Find("Reviewed final ball clearance")!=null)
            {
                if(pendulum.Find("Final ball - visible safe lane")==null)
                {
                    pendulum.position=new Vector3(4.4f,2.884f,0);
                    var launcher=Find<TrollTrap>(scene).Single(t=>t.name.StartsWith("02 -"));
                    Set(launcher,data=>data.FindProperty("launchVelocity").vector2Value=new Vector2(-0.5f,5.6f));
                    Child("Final ball - visible safe lane",pendulum);
                }
                if(pendulum.Find("Final ball - short jump lane")==null)
                {
                    pendulum.position=new Vector3(4.4f,2.884f,0);Child("Final ball - short jump lane",pendulum);
                    Root(scene,"Troll Traps").transform.Find("Pusher pendulum").position+=Vector3.up*0.16f;
                }
                return;
            }
            pendulum.position=new Vector3(4.4f,2.884f,0);
            foreach(Transform t in pendulum)
            {
                if(t.name=="Spiked Ball")t.localPosition=Vector3.down*0.14f;
                else if(t.name=="Chain")t.gameObject.SetActive(t.localPosition.y> -0.1f);
            }
            var finalLauncher=Find<TrollTrap>(scene).Single(t=>t.name.StartsWith("02 -"));
            Set(finalLauncher,data=>data.FindProperty("launchVelocity").vector2Value=new Vector2(-0.5f,5.6f));
            Child("Final ball - visible safe lane",pendulum);
            Child("Reviewed final ball clearance",pendulum);
            Child("Final ball - short jump lane",pendulum);
            Root(scene,"Troll Traps").transform.Find("Pusher pendulum").position+=Vector3.up*0.16f;
            var terrain=Find<UnityEngine.Tilemaps.Tilemap>(scene).Single(m=>m.name=="Terrain - paint here");
            for(int x=26;x<=28;x++)terrain.SetTile(new Vector3Int(x,16,0),null);
            foreach(var collider in terrain.GetComponents<UnityEngine.Tilemaps.TilemapCollider2D>())collider.ProcessTilemapChanges();
        }
    }
}
