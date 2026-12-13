using PixelAdventure.Audio;
using UnityEngine;
namespace PixelAdventure.Gameplay
{
    // Authored local voices keep trap warnings separate from UI and movement sounds.
    [DisallowMultipleComponent]
    public sealed class SaboteurAudio : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private SaboteurSoundSet soundSet;
        [SerializeField] private AudioSource warnings,mechanics,details;
        readonly int[] nextClip=new int[10];
        bool paused;float warningGain,mechanicalGain,detailGain;
        public SaboteurSoundSet SoundSet=>soundSet;
        public void Configure(PlayerController actor,SaboteurSoundSet bank,AudioSource signals,AudioSource impacts,AudioSource textures)
        {player=actor;soundSet=bank;warnings=signals;mechanics=impacts;details=textures;}
        public void Play(SaboteurCue cue)
        {
            if(!isActiveAndEnabled||player==null||!player.IsReady||Time.timeScale==0||AudioListener.pause||soundSet==null)return;
            if(!soundSet.TryGet(cue,out var sound)||sound.clips==null||sound.clips.Length==0)return;
            var clip=sound.clips[nextClip[(int)cue]++%sound.clips.Length];if(clip==null)return;
            var source=Voice(cue);if(source==null)return;
            if(source==warnings)warningGain=sound.volume;else if(source==mechanics)mechanicalGain=sound.volume;else detailGain=sound.volume;
            ApplyVolume();
            // Each phase replaces its own previous cue; an impact cuts the falling whoosh.
            source.Stop();source.clip=clip;source.pitch=1+(sound.pitchVariation>0?Random.Range(-sound.pitchVariation,sound.pitchVariation):0);
            source.volume=EffectsVolume()*Mathf.Clamp01(sound.volume);source.Play();
        }
        AudioSource Voice(SaboteurCue cue)
        {
            switch(cue)
            {
                case SaboteurCue.Tracking:case SaboteurCue.Locked:case SaboteurCue.LiftWarning:case SaboteurCue.ReboundWarning:return warnings;
                case SaboteurCue.GateCrack:case SaboteurCue.GateBreak:case SaboteurCue.ReboundShot:return details;
                default:return mechanics;
            }
        }
        float EffectsVolume()
        {
            var manager=AudioManager.Instance;
            return manager!=null?manager.MasterVolume*manager.EffectsVolume:Mathf.Clamp01(PlayerPrefs.GetFloat(AudioManager.EffectsVolumeKey,.65f));
        }
        void ApplyVolume()
        {
            float level=EffectsVolume();
            if(warnings!=null)warnings.volume=level*Mathf.Clamp01(warningGain);
            if(mechanics!=null)mechanics.volume=level*Mathf.Clamp01(mechanicalGain);
            if(details!=null)details.volume=level*Mathf.Clamp01(detailGain);
        }
        static void Suspend(AudioSource source,bool value){if(source==null)return;if(value)source.Pause();else source.UnPause();}
        void Update()
        {
            if(player==null){StopAll();return;}
            // Let the short impact/wood tail finish on death, while cancelling warnings.
            if(!player.IsAlive){if(warnings!=null)warnings.Stop();ApplyVolume();return;}
            if(!player.IsReady&&Time.timeScale>0){StopAll();return;}
            bool suspend=Time.timeScale==0||AudioListener.pause;
            if(suspend!=paused)
            {
                paused=suspend;
                Suspend(warnings,paused);Suspend(mechanics,paused);Suspend(details,paused);
            }
            ApplyVolume();
        }
        public void StopAll()
        {if(warnings!=null)warnings.Stop();if(mechanics!=null)mechanics.Stop();if(details!=null)details.Stop();paused=false;}
        void OnDisable()=>StopAll();
    }
}
