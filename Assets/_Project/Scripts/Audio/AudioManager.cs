using System;
using System.Collections.Generic;
using UnityEngine;

namespace PixelAdventure.Audio
{
    [DisallowMultipleComponent]
    public sealed class AudioManager : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("Unique name used by PlayMusic or PlaySound, such as HomeMusic or Heal.")]
            public string name;
            public AudioClip clip;
        }

        [Header("Audio Library")]
        [SerializeField] private List<Entry> sounds = new List<Entry>();
        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource effectsSource;
        [Header("Scene Music")]
        [Tooltip("Music name to play when this scene starts. Leave empty for a quiet scene.")]
        [SerializeField] private string playMusicOnStart;
        [Header("Volume")]
        [SerializeField, Range(0, 1)] private float masterVolume = 1;
        [SerializeField, Range(0, 1)] private float musicVolume = 0.45f;
        [SerializeField, Range(0, 1)] private float effectsVolume = 0.65f;

        private readonly Dictionary<string, AudioClip> lookup = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        private bool lookupDirty = true;
        private bool volumeDirty = true;

        public const string MusicVolumeKey = "Jumpberry.Audio.MusicVolume";
        public const string EffectsVolumeKey = "Jumpberry.Audio.EffectsVolume";
        public static AudioManager Instance { get; private set; }
        public AudioSource MusicSource => musicSource;
        public AudioSource EffectsSource => effectsSource;
        public string InitialMusic => playMusicOnStart;
        public string CurrentMusic { get; private set; }
        public string LastPlayedSound { get; private set; }
        public float MasterVolume => masterVolume;
        public float MusicVolume => musicVolume;
        public float EffectsVolume => effectsVolume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => Instance = null;

        private void OnEnable()
        {
            if (Instance != null && Instance != this)
            {
                enabled = false;
                return;
            }
            Instance = this;
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, musicVolume));
            effectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsVolumeKey, effectsVolume));
            RebuildLookup();
            ApplyVolumes();
        }

        private void Start()
        {
            if (!string.IsNullOrWhiteSpace(playMusicOnStart))
                PlayMusic(playMusicOnStart);
        }

        private void Update()
        {
            if (lookupDirty) RebuildLookup();
            if (volumeDirty) ApplyVolumes();
        }

        public bool TryGetClip(string name, out AudioClip clip)
        {
            clip = null;
            if (string.IsNullOrWhiteSpace(name)) return false;
            if (lookupDirty) RebuildLookup();
            return lookup.TryGetValue(name.Trim(), out clip) && clip != null;
        }

        public bool PlayMusic(string name, bool restart = false)
        {
            if (!isActiveAndEnabled || musicSource == null) return false;
            if (!TryGetClip(name, out AudioClip clip))
            {
                Debug.LogWarning("Music name is missing from the Audio Library: " + name, this);
                return false;
            }
            if (!restart && musicSource.clip == clip && musicSource.isPlaying)
                return true;
            musicSource.Stop();
            musicSource.clip = clip;
            musicSource.loop = true;
            CurrentMusic = name.Trim();
            ApplyVolumes();
            musicSource.Play();
            return true;
        }

        public void StopMusic()
        {
            if (musicSource != null) musicSource.Stop();
            CurrentMusic = null;
        }

        public void PauseMusic()
        {
            if (musicSource != null) musicSource.Pause();
        }

        public void ResumeMusic()
        {
            if (musicSource != null) musicSource.UnPause();
        }

        public bool PlaySound(string name, float volume = 1)
        {
            if (TryPlaySound(name, volume)) return true;
            Debug.LogWarning("Sound name is missing from the Audio Library, or its source is inactive: " + name, this);
            return false;
        }

        public bool TryPlaySound(string name, float volume = 1)
        {
            if (!isActiveAndEnabled || effectsSource == null || !effectsSource.isActiveAndEnabled
                || !TryGetClip(name, out AudioClip clip)) return false;
            if (volumeDirty) ApplyVolumes();
            effectsSource.PlayOneShot(clip, Mathf.Clamp01(volume));
            LastPlayedSound = name.Trim();
            return true;
        }

        public void SetMasterVolume(float value) { masterVolume = Mathf.Clamp01(value); ApplyVolumes(); }
        public void SetMusicVolume(float value) { musicVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume); ApplyVolumes(); }
        public void SetEffectsVolume(float value) { effectsVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(EffectsVolumeKey, effectsVolume); ApplyVolumes(); }

        private void ApplyVolumes()
        {
            if (musicSource != null) musicSource.volume = masterVolume * musicVolume;
            if (effectsSource != null) effectsSource.volume = masterVolume * effectsVolume;
            volumeDirty = false;
        }

        private void RebuildLookup()
        {
            lookup.Clear();
            foreach (Entry entry in sounds)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.name)) continue;
                string key = entry.name.Trim();
                if (lookup.ContainsKey(key))
                {
                    Debug.LogWarning("Duplicate Audio Library name: " + key, this);
                    continue;
                }
                lookup.Add(key, entry.clip);
            }
            lookupDirty = false;
        }

        private void OnValidate()
        {
            masterVolume = Mathf.Clamp01(masterVolume);
            musicVolume = Mathf.Clamp01(musicVolume);
            effectsVolume = Mathf.Clamp01(effectsVolume);
            lookupDirty = volumeDirty = true;
        }

        private void OnDisable()
        {
            if (musicSource != null) musicSource.Stop();
            if (effectsSource != null) effectsSource.Stop();
            if (Instance == this) Instance = null;
        }
    }
}
