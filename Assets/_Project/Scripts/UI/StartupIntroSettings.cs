using UnityEngine;

namespace PixelAdventure.UI
{
    [CreateAssetMenu(menuName="Jumpberry/Startup Intro Settings")]
    public sealed class StartupIntroSettings : ScriptableObject
    {
        [Header("Artwork")]
        public Sprite artwork;
        [Header("Intro music")]
        public AudioClip music;
        [Range(0,1)] public float musicGain=.9f;
        [Header("Timing")]
        [Range(.5f,6)] public float minimumSeconds=2.3f;
        [Range(.1f,1.5f)] public float fadeInSeconds=.55f;
        [Range(.1f,1.5f)] public float fadeOutSeconds=.35f;
        public string homeScene="Home";
    }
}
