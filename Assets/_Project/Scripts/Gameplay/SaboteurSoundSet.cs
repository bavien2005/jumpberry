using System;
using UnityEngine;
namespace PixelAdventure.Gameplay
{
    public enum SaboteurCue{Tracking,Locked,Drop,Impact,GateCrack,GateBreak,LiftWarning,Lift,ReboundWarning,ReboundShot}
    [CreateAssetMenu(menuName="Jumpberry/Saboteur Sound Set")]
    public sealed class SaboteurSoundSet : ScriptableObject
    {
        [Serializable]
        public sealed class Sound
        {
            public SaboteurCue cue;
            [Tooltip("Drag replacement WAV/AudioClips here. Several clips alternate on repeated strikes.")]
            public AudioClip[] clips;
            [Range(0,1)] public float volume=.65f;
            [Tooltip("Only mechanical/impact sounds vary slightly. Warning pitch stays fixed.")]
            [Range(0,.08f)] public float pitchVariation;
        }
        [SerializeField] private Sound[] sounds;
        public bool TryGet(SaboteurCue cue,out Sound sound)
        {
            if(sounds!=null)foreach(var item in sounds)if(item!=null&&item.cue==cue){sound=item;return true;}
            sound=null;return false;
        }
    }
}
