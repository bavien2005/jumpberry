using UnityEngine;

namespace PixelAdventure.UI
{
    [CreateAssetMenu(menuName = "Jumpberry/Jump Button Sound")]
    public sealed class JumpButtonSound : ScriptableObject
    {
        [Tooltip("Drag an AudioClip here to change the jump button sound for both gameplay prefabs. Leave empty to silence it.")]
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.8f;

        public AudioClip Clip => clip;
        public float Volume => Mathf.Clamp01(volume);
    }
}
