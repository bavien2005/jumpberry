using System;
using PixelAdventure.Gameplay;
using UnityEngine;
namespace PixelAdventure.Editor
{
    internal static class GravityLevelChecks
    {
        static void Check(bool value,string name){if(!value)throw new InvalidOperationException("Gravity logic: "+name);}
        public static void CheckPhysics()
        {
            // Edit Mode checks: no runtime-only CreateScene call and no simulation of the user's open scene.
            Check(GravityMotion.UpSign(false)==1&&GravityMotion.UpSign(true)==-1,"direction signs");
            Check(GravityMotion.IsSupport(1,0,false)&&!GravityMotion.IsSupport(-1,0,false),"floor support");
            Check(GravityMotion.IsSupport(-1,0,true)&&!GravityMotion.IsSupport(1,0,true),"ceiling support");
            Check(!GravityMotion.IsSupport(1,3,false)&&!GravityMotion.IsSupport(-1,-3,true),"no grounding during jump");
            Check(GravityMotion.ClampFall(-50,5.2f,false)==-5.2f&&GravityMotion.ClampFall(50,5.2f,true)==5.2f,"fall speed cap");
            Check(GravityMotion.ClampFall(4.8f,5.2f,false)==4.8f&&GravityMotion.ClampFall(-4.8f,5.2f,true)==-4.8f,"jump speed preserved");
            float gravity=Mathf.Abs(Physics2D.gravity.y)*1.3f;Check(gravity>1,"world gravity");
            float apex=4.8f*4.8f/(2*gravity);Check(apex>.8f&&apex<1.1f,"jump height");
            Check(apex+.14f+.22f>2.46f-1.6f,"final berry recovery");
            float y=0,v=0,time=0;
            while(y<2.32f&&time<3){v=Mathf.Min(v+gravity*.005f,5.2f);y+=v*.005f;time+=.005f;}
            float distance=1.8f*time;
            Check(3.91f+distance<5.6f&&9.01f+distance<10.7f&&14.71f+distance<17.2f&&19.91f+distance<21.45f,"landing margins");
        }
    }
}
