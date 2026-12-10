using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PixelAdventure.Editor
{
    public static partial class RunnerLevelBuilder
    {
        static Sprite ExpansionSprite(string name)
        {
            string path=ExpansionArt+"/"+name+".png";
            var existing=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(existing!=null)return existing;
            int w=name=="Golden sky"?384:name=="Glass jar"?32:64;
            int h=name=="Golden sky"?128:name=="Glass jar"?40:64;
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                Color32 c;
                if(name=="Golden sky")
                {
                    c=Color32.Lerp(new Color32(255,224,155,255),new Color32(245,164,82,255),y/(float)h);
                    float hill=17+9*Mathf.Sin(x*Mathf.PI*2/w)+5*Mathf.Sin(x*Mathf.PI*6/w);
                    if(y<hill)c=new Color32(109,151,119,255);
                    if(y<hill-8)c=new Color32(148,167,100,255);
                    if((x-88)*(x-88)+(y-56)*(y-56)<17*17)c=new Color32(255,237,168,255);
                    int cloud=x%115;if(y>=91&&y<=96&&cloud>16&&cloud<72)c=new Color32(255,235,192,255);
                    if(y>=96&&y<=102&&cloud>28&&cloud<56)c=new Color32(255,235,192,255);
                }
                else if(name=="Factory bricks")
                {
                    int row=y/16; int col=(x+(row%2)*16)%32;
                    c=y%16<2||col<2?new Color32(53,35,65,255):y%16==2?new Color32(128,69,91,255):new Color32((byte)(104+(row%3)*6),56,79,255);
                    if(y%16>12)c=new Color32(81,45,70,255);
                }
                else
                {
                    c=new Color32(0,0,0,0);
                    if(y>=3&&y<31&&x>=5&&x<27)
                    {
                        bool edge=x<7||x>24||y<5||y>28;
                        c=edge?new Color32(180,225,236,230):new Color32(136,195,211,50);
                        if(x==8&&y>7&&y<26)c=new Color32(236,255,255,200);
                    }
                    if(y>=31&&y<37&&x>=4&&x<28)c=y%3==0?new Color32(249,174,101,255):new Color32(154,75,53,255);
                    if(y>=8&&y<=17&&x>=12&&x<=21)c=new Color32(241,86,107,150);
                }
                pixels[y*w+x]=c;
            }
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false);texture.SetPixels32(pixels);texture.Apply();
            File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;
            importer.spritePixelsPerUnit=name=="Golden sky"?128/2.7f:64;
            importer.wrapMode=name=="Glass jar"?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
            importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static void WindScenery(Transform root)
        {
            var sky=Sprite("Golden sky - tiled pixel background",root,new Vector2(25,.45f),ExpansionSprite("Golden sky"),-70);
            sky.drawMode=SpriteDrawMode.Tiled;sky.size=new Vector2(65,2.7f);Parallax(sky.transform,.92f);
            var far=New("Wheat fields and distant mills",root).transform;Parallax(far,.64f);
            for(int i=0;i<20;i++)
            {
                var r=Prop("Distant orchard "+i,far,i%2==0?"TreeA":"TreeB",new Vector2(i*3-.5f,.03f),.85f,-45);
                r.color=new Color(.92f,.75f,.42f,.7f);
                if(i%2==0){var mill=Prop("Far windmill",far,"Windmill",new Vector2(i*3+1.1f,0),.75f,-43);mill.color=new Color(1,.83f,.59f,.85f);}
            }
            var wheat=New("Wheat and fences - editable props",root).transform;
            for(int i=0;i<125;i++)
            {
                float x=i*.43f-.4f;float h=.17f+(i%3)*.025f;
                Quad("Wheat stem "+i,wheat,new Vector2(x,h*.5f+.01f),new Vector2(.012f,h),new Color32(171,115,45,255),-17);
                var grain=QuadRenderer("Golden ear "+i,wheat,new Vector2(x+.015f,h),new Vector2(.04f,.07f),new Color32(236,180,63,255),-16);
                grain.transform.localRotation=Quaternion.Euler(0,0,-22);
            }
            foreach(float x in new[]{2f,9f,18f,27f,36f,47f})Prop("Orchard tree",root,"TreeA",new Vector2(x,0),1.15f,-28).color=new Color(1,.83f,.59f,.82f);
            foreach(float x in new[]{1f,9.5f,18f,27f,36f,47f})Prop("Farm fence",root,"Fence",new Vector2(x,0),.24f,-10);
        }
        static SpriteRenderer QuadRenderer(string name,Transform parent,Vector2 p,Vector2 size,Color color,int order)
        {var r=Sprite(name,parent,p,square,order);r.transform.localScale=new Vector3(size.x,size.y,1);r.color=color;return r;}
        static void FactoryScenery(Transform root)
        {
            var wall=Sprite("Repeating plum brick wall",root,new Vector2(25,.45f),ExpansionSprite("Factory bricks"),-70);
            wall.drawMode=SpriteDrawMode.Tiled;wall.size=new Vector2(65,2.7f);
            for(int i=0;i<18;i++)
            {
                float x=i*3f+.5f;
                Quad("Indigo night window "+i,root,new Vector2(x,.94f),new Vector2(1.05f,1.02f),new Color32(38,45,102,255),-60);
                foreach(float dx in new[]{-.55f,0,.55f})Quad("Window frame",root,new Vector2(x+dx,.94f),new Vector2(.045f,1.1f),new Color32(165,104,93,255),-59);
                foreach(float y in new[]{.4f,.92f,1.49f})Quad("Window crossbar",root,new Vector2(x,y),new Vector2(1.13f,.045f),new Color32(165,104,93,255),-58);
                Quad("Copper pipe",root,new Vector2(x+1.15f,.9f),new Vector2(.09f,1.1f),new Color32(169,91,67,255),-48);
                Quad("Pipe shine",root,new Vector2(x+1.13f,.9f),new Vector2(.018f,1.1f),new Color32(232,153,96,255),-47);
                Quad("Pipe elbow",root,new Vector2(x+.8f,1.39f),new Vector2(.75f,.09f),new Color32(169,91,67,255),-48);
                Vat(root,new Vector2(x+.65f,.04f));
                Lamp(root,new Vector2(x-.8f,1.18f),new Color32(255,191,87,255));
            }
            for(int i=0;i<80;i++)Quad("Floor panel bolt "+i,root,new Vector2(i*.65f,-.10f),new Vector2(.035f,.035f),new Color32(213,173,151,255),3);
        }
        static void Vat(Transform root,Vector2 p)
        {
            Quad("Vat dark outline",root,p+new Vector2(0,.43f),new Vector2(.72f,.84f),new Color32(74,42,66,255),-39);
            Quad("Copper vat body",root,p+new Vector2(0,.43f),new Vector2(.65f,.78f),new Color32(164,88,61,255),-38);
            Quad("Vat highlight",root,p+new Vector2(-.24f,.43f),new Vector2(.035f,.73f),new Color32(237,154,84,255),-37);
            Quad("Glass jam gauge",root,p+new Vector2(0,.4f),new Vector2(.45f,.3f),new Color32(79,36,64,255),-36);
            Quad("Jam in gauge",root,p+new Vector2(0,.36f),new Vector2(.4f,.19f),new Color32(226,46,94,255),-35);
            var berry=Sprite("Strawberry logo",root,p+new Vector2(0,.7f),Frames("Items/Fruits/Strawberry.png")[0],-34);berry.transform.localScale=Vector3.one*.55f;
            Quad("Top vat band",root,p+new Vector2(0,.82f),new Vector2(.78f,.05f),new Color32(227,153,91,255),-34);
            Quad("Bottom vat band",root,p+new Vector2(0,.05f),new Vector2(.78f,.05f),new Color32(227,153,91,255),-34);
        }
        static SpriteRenderer Lamp(Transform parent,Vector2 p,Color color)
        {
            Quad("Lamp frame",parent,p,new Vector2(.14f,.18f),new Color32(73,43,62,255),8);
            var r=QuadRenderer("Warning lamp",parent,p,new Vector2(.10f,.13f),color,9);
            Quad("Lamp bracket",parent,p+Vector2.down*.12f,new Vector2(.22f,.035f),new Color32(184,120,78,255),8);
            return r;
        }
        static void FactoryFrame(Transform root,float x,float width)
        {
            foreach(float side in new[]{x-.12f,x+width+.12f})
            {
                Quad("Machine pillar outline",root,new Vector2(side,.66f),new Vector2(.18f,1.32f),new Color32(61,41,63,255),-3);
                Quad("Cream machine pillar",root,new Vector2(side,.66f),new Vector2(.12f,1.3f),new Color32(213,177,137,255),-2);
            }
            Quad("Machine upper beam",root,new Vector2(x+width*.5f,1.33f),new Vector2(width+.42f,.16f),new Color32(180,136,120,255),-2);
        }
        static GameObject Jar(Transform root,Vector2 p)
        {
            var r=Sprite("Packed jam jar - failure presentation",root,p+Vector2.up*.23f,ExpansionSprite("Glass jar"),16);
            r.transform.localScale=Vector3.one*(.5f/r.sprite.bounds.size.y);
            var tag=WorldText("Jar label",r.transform,p+new Vector2(.45f,.3f),"HÀNG MẪU",.7f,26);
            return r.gameObject;
        }
    }
}
