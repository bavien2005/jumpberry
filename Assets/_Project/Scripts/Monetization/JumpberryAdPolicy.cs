namespace PixelAdventure.Monetization
{
    internal static class JumpberryAdPolicy
    {
        internal static bool TransitionDue(bool enabled,int wins,int every,double elapsed,double cooldown)
            => enabled && wins >= System.Math.Max(1,every) && elapsed >= System.Math.Max(30,cooldown);
    }
}
