using PixelAdventure.Audio;
using UnityEngine;
namespace PixelAdventure.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class RunawayDoorAudio : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private RunawayDoorSoundSet soundSet;
        [SerializeField] private AudioSource movement,signals,mechanisms;
        readonly int[] counters=new int[14];float moveGain,signalGain,mechanicalGain;bool paused;
        public RunawayDoorSoundSet SoundSet=>soundSet;
        public void Configure(PlayerController actor,RunawayDoorSoundSet bank,AudioSource feet,AudioSource cues,AudioSource machinery)
        {player=actor;soundSet=bank;movement=feet;signals=cues;mechanisms=machinery;}
        public void Play(DoorCue cue)
        {
            if(!isActiveAndEnabled||player==null||!player.IsReady||Time.timeScale==0||AudioListener.pause||soundSet==null)return;
            if(!soundSet.TryGet(cue,out var sound)||sound.clips==null||sound.clips.Length==0)return;
            var clip=sound.clips[counters[(int)cue]++%sound.clips.Length];if(clip==null)return;
            var source=cue==DoorCue.Step||cue==DoorCue.Drag?movement:cue==DoorCue.CageFall||cue==DoorCue.BridgeFall||cue==DoorCue.BridgeCreak||cue==DoorCue.Lever||cue==DoorCue.Bump?mechanisms:signals;
            if(source==movement)moveGain=sound.volume;else if(source==signals)signalGain=sound.volume;else mechanicalGain=sound.volume;
            Mix();source.Stop();source.clip=clip;source.pitch=1+Random.Range(-sound.pitchVariation,sound.pitchVariation);source.Play();
        }
        void Mix()
        {
            var manager=AudioManager.Instance;float level=manager!=null?manager.MasterVolume*manager.EffectsVolume:Mathf.Clamp01(PlayerPrefs.GetFloat(AudioManager.EffectsVolumeKey,.65f));
            if(movement!=null)movement.volume=level*Mathf.Clamp01(moveGain);if(signals!=null)signals.volume=level*Mathf.Clamp01(signalGain);if(mechanisms!=null)mechanisms.volume=level*Mathf.Clamp01(mechanicalGain);
        }
        void Update()
        {
            if(player==null||!player.IsAlive||(!player.IsReady&&Time.timeScale>0)){StopAll();return;}
            bool suspend=Time.timeScale==0||AudioListener.pause;
            if(suspend!=paused){paused=suspend;Pause(movement,paused);Pause(signals,paused);Pause(mechanisms,paused);}Mix();
        }
        static void Pause(AudioSource source,bool suspend){if(source==null)return;if(suspend)source.Pause();else source.UnPause();}
        void StopAll(){if(movement!=null)movement.Stop();if(signals!=null)signals.Stop();if(mechanisms!=null)mechanisms.Stop();paused=false;}
        void OnDisable()=>StopAll();
    }
}
