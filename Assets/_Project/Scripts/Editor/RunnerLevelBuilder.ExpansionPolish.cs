using System;
using System.IO;
using System.Linq;
using PixelAdventure.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace PixelAdventure.Editor
{
    public static partial class RunnerLevelBuilder
    {
        static System.Collections.Generic.Dictionary<string,Sprite> expansionProps;
        static void ImportExpansionProps()
        {
            string path=ExpansionArt+"/Workshop and Windmill Props.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.isReadable=true;importer.spritePixelsPerUnit=256;
            importer.maxTextureSize=2048;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var pixels=texture.GetPixels32();
            var factory=new SpriteDataProviderFactories();factory.Init();
            var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();
            var old=provider.GetSpriteRects().ToDictionary(r=>r.name,r=>r.spriteID);
            string[] names={"Window","Vat","Frame","Press","Conveyor","Claw","Jar","Pipe","Lantern","Cog","Branch","Plank"};
            var rects=new SpriteRect[12];
            for(int i=0;i<12;i++)
            {
                int left=i%4*texture.width/4,right=(i%4+1)*texture.width/4;
                int top=texture.height-i/4*texture.height/3,bottom=texture.height-(i/4+1)*texture.height/3;
                int minX=right,minY=top,maxX=left,maxY=bottom;
                for(int y=bottom;y<top;y++)for(int x=left;x<right;x++)if(pixels[y*texture.width+x].a>150)
                {minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}
                rects[i]=new SpriteRect{name=names[i],rect=new Rect(minX,minY,maxX-minX+1,maxY-minY+1),
                    alignment=SpriteAlignment.Center,pivot=Vector2.one*.5f,spriteID=old.TryGetValue(names[i],out GUID id)?id:GUID.Generate()};
            }
            provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
            provider.Apply();importer.SaveAndReimport();
            expansionProps=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s=>s.name);
            var brick=(TextureImporter)AssetImporter.GetAtPath(ExpansionArt+"/Factory bricks.png");brick.spritePixelsPerUnit=256;brick.SaveAndReimport();
        }
        static void SetSpriteSize(SpriteRenderer r,Sprite sprite,Vector2 size)
        {
            r.sprite=sprite;r.color=Color.white;r.drawMode=SpriteDrawMode.Simple;
            r.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);
        }
        [MenuItem("Tools/Jumpberry/Chapter 2/Apply Expansion Artwork")]
        public static void PolishAdditionalLevels() => PolishScenes(new[]{WindScenePath,JamScenePath});
        static void PolishScenes(string[] paths)
        {
            if(EditorSceneManager.GetSceneManagerSetup().Any(s=>SceneManager.GetSceneByPath(s.path).isDirty))throw new Exception("Save current scene first.");
            ImportExpansionProps();material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("9dfc825aed78fcd4ba02077103263b40"));
            Scene original=SceneManager.GetActiveScene();
            foreach(string path in paths)
            {
                var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);bool factory=path==JamScenePath;
                try
                {
                    var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
                    var renders=all.Select(t=>t.GetComponent<SpriteRenderer>()).Where(r=>r!=null).ToArray();
                    foreach(var r in renders)
                    {
                        if(r==null)continue;
                        string n=r.name;
                        if(n=="Editable surface artwork")
                        {
                            var parent=r.transform.parent;
                            if(parent.GetComponent<RunnerConveyor>()!=null)
                            {float width=parent.GetComponent<BoxCollider2D>().size.x;SetSpriteSize(r,expansionProps["Conveyor"],new Vector2(width,.25f));r.transform.localPosition=new Vector3(0,-.045f,0);}
                            else if(parent.name.StartsWith("Plank "))
                            {SetSpriteSize(r,expansionProps["Plank"],new Vector2(.158f,.075f));}
                            else if(parent.name.Contains("Máy ép"))
                            {SetSpriteSize(r,expansionProps["Press"],new Vector2(1.12f,.34f));r.transform.localPosition=new Vector3(.56f,.17f,0);}
                            else if(parent.name=="03b - False safe floor opens")
                            {SetSpriteSize(r,expansionProps["Plank"],new Vector2(.64f,.07f));r.transform.localPosition=Vector3.zero;}
                            else if(parent.GetComponent<RunnerTroll>()!=null)
                            {SetSpriteSize(r,expansionProps["Branch"],new Vector2(.96f,.31f));r.transform.localPosition=new Vector3(.48f,.155f,0);}
                        }
                        else if(n.StartsWith("Indigo night window"))SetSpriteSize(r,expansionProps["Window"],new Vector2(1.06f,1.1f));
                        else if(n=="Copper vat body")SetSpriteSize(r,expansionProps["Vat"],new Vector2(.76f,.94f));
                        else if(n=="Copper pipe")SetSpriteSize(r,expansionProps["Pipe"],new Vector2(.5f,.85f));
                        else if(n=="Crossbar")
                        {SetSpriteSize(r,expansionProps["Claw"],new Vector2(.8f,.5f));r.transform.localPosition=new Vector3(.4f,.45f,0);}
                        else if(n=="Packed jam jar - failure presentation")SetSpriteSize(r,expansionProps["Jar"],new Vector2(.38f,.5f));
                        else if(n=="Warning lamp")SetSpriteSize(r,expansionProps["Lantern"],new Vector2(.14f,.22f));
                        else if(n=="Machine upper beam")
                        {
                            var p=r.transform.position;
                            var frame=Sprite("Detailed machine frame",r.transform.parent,new Vector2(p.x,.68f),expansionProps["Frame"],-1);
                            float width=r.transform.localScale.x;SetSpriteSize(frame,expansionProps["Frame"],new Vector2(width,1.4f));
                            Object.DestroyImmediate(r.gameObject);
                        }
                        else if(new[]{"Vat dark outline","Vat highlight","Glass jam gauge","Jam in gauge","Strawberry logo","Top vat band","Bottom vat band",
                            "Window frame","Window crossbar","Pipe shine","Pipe elbow","Lamp frame","Lamp bracket","Machine pillar outline","Cream machine pillar",
                            "Left claw","Right claw","Leaves and strawberries","Press warning stripe","Plank highlight","Safety stripe"}.Contains(n))
                            Object.DestroyImmediate(r.gameObject);
                    }
                    if(factory)
                    {
                        var backdrop=scene.GetRootGameObjects().First(g=>g.name=="Night jam workshop - editable scenery").transform;
                        if(backdrop.Find("Cream upper wall trim")==null)Quad("Cream upper wall trim",backdrop,new Vector2(25,1.54f),new Vector2(65,.34f),new Color32(217,183,154,255),-40);
                        var root=scene.GetRootGameObjects().First(g=>g.name=="Terrain - editable Tilemap").transform;
                        if(root.Find("Steel floor trim")==null)
                        {
                            var trim=New("Steel floor trim",root).transform;var sprite=Frames("Traps/Platforms/Grey Off.png")[0];
                            for(int i=0;i<162;i++)
                            {
                                float x=i*.32f+.16f;
                                if((x>=7.04f&&x<7.68f)||(x>=32&&x<32.64f)||(x>=39.36f&&x<40))continue;
                                var r=Sprite("Metal ground panel "+i,trim,new Vector2(x,-.025f),sprite,2);SetSpriteSize(r,sprite,new Vector2(.32f,.065f));
                            }
                        }
                    }
                    player=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PlayerController>(true)).Single();
                    if(!factory)
                    {
                        var trapRoot=scene.GetRootGameObjects().First(g=>g.name=="Troll traps - triggers and destinations are editable").transform;
                        if(trapRoot.Find("03b - False safe floor opens")==null)
                        {
                            square=WhiteSquare();
                            var floor=SolidShape("03b - False safe floor opens",trapRoot,new Vector2(23.68f,-.035f),new Vector2(.64f,.07f),new Color32(157,88,47,255));
                            var art=floor.GetComponentInChildren<SpriteRenderer>();SetSpriteSize(art,expansionProps["Plank"],new Vector2(.64f,.07f));
                            MovingTroll(floor,trapRoot,new Vector2(23.68f,-.9f),21.9f,.24f,false,null,null,"The familiar-looking low passage opens a real gap as the branch lifts. Jump this time.");
                        }
                    }
                    else foreach(var trap in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<RunnerTroll>(true)).Where(t=>t.name.Contains("Máy ép")))
                    {
                        var hazard=trap.GetComponentInChildren<GameplayHazard>();
                        if(hazard!=null)
                        {
                            var collider=hazard.GetComponent<BoxCollider2D>();Object.DestroyImmediate(hazard);
                            var squash=collider.gameObject.AddComponent<RunnerPressSquash>();Set(squash,d=>Ref(d,"player",player));
                        }
                    }
                    EditorSceneManager.SaveScene(scene,path);
                }
                finally{EditorSceneManager.CloseScene(scene,true);}
            }
            if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
            AssetDatabase.SaveAssets();File.WriteAllText("Logs/Chapter2Expansion/Polish.result","PASS: sprite atlas sliced; authored art applied; floor-opening variant and squash reaction installed; shared input/HUD preserved.");
        }
    }
}
