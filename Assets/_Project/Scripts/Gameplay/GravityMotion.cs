using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public static class GravityMotion
    {
        public static float UpSign(bool inverted)=>inverted?-1f:1f;
        public static bool IsSupport(float normalY,float velocityY,bool inverted)
        {float sign=UpSign(inverted);return normalY*sign>.65f&&velocityY*sign<=.1f;}
        public static float ClampFall(float velocityY,float maximum,bool inverted)
        {float sign=UpSign(inverted);return Mathf.Max(velocityY*sign,-maximum)*sign;}
    }
}
