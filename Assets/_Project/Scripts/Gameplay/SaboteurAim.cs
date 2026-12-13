using UnityEngine;
namespace PixelAdventure.Gameplay
{
    // A committed target cannot follow the player's subsequent dodge.
    public sealed class SaboteurStrikePlan
    {
        public float X{get;private set;}
        public bool Committed{get;private set;}
        public void Reset(){Committed=false;}
        public void Track(float x,Vector2 limits){if(!Committed)X=Mathf.Clamp(x,limits.x,limits.y);}
        public void Commit(){Committed=true;}
    }
    public static class SaboteurAim
    {
        public static float LandingX(Vector2 position,Vector2 velocity,float gravity,float standingY,float maximumLead)
        {
            float g=Mathf.Max(.01f,Mathf.Abs(gravity));
            float height=Mathf.Max(0,position.y-standingY);
            float time=(velocity.y+Mathf.Sqrt(velocity.y*velocity.y+2*g*height))/g;
            return position.x+velocity.x*Mathf.Clamp(time,.18f,Mathf.Max(.18f,maximumLead));
        }
    }
}
