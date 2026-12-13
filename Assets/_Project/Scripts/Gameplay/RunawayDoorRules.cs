using System;
using UnityEngine;
namespace PixelAdventure.Gameplay
{
    [Flags] public enum DoorPuzzleFlags{None=0,Shutter=1,Bait=2,Herded=4,Caught=8,Docked=16}
    public enum DoorPuzzleAction{CloseShutter,ReleaseBait,DropCage,DecoyBell}
    public static class RunawayDoorRules
    {
        public const DoorPuzzleFlags Armed=DoorPuzzleFlags.Shutter|DoorPuzzleFlags.Bait|DoorPuzzleFlags.Herded;
        public static bool Has(DoorPuzzleFlags flags,DoorPuzzleFlags required)=>(flags&required)==required;
        public static bool CanCapture(DoorPuzzleFlags flags,float doorX,float cageX,float tolerance)
            =>Has(flags,Armed)&&!Has(flags,DoorPuzzleFlags.Caught)&&Mathf.Abs(doorX-cageX)<=tolerance;
    }
}
