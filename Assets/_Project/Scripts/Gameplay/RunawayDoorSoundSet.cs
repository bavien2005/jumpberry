using System;
using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public enum DoorCue{Step,Startle,Lever,CageWarning,CageFall,Caught,Miss,Drag,BridgeCreak,BridgeFall,Tease,Decoy,Bump,Unlock}
    [CreateAssetMenu(menuName="Jumpberry/Runaway Door Sounds")]
    public sealed class RunawayDoorSoundSet : ScriptableObject
    {
        [Serializable] public sealed class Sound
        {
            public DoorCue cue;public AudioClip[] clips;[Range(0,1)]public float volume=.6f;[Range(0,.08f)]public float pitchVariation;
        }
        [SerializeField] private Sound[] sounds;
        public bool TryGet(DoorCue cue,out Sound sound)
        {if(sounds!=null)foreach(var item in sounds)if(item!=null&&item.cue==cue){sound=item;return true;}sound=null;return false;}
    }
}
