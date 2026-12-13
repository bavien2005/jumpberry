using PixelAdventure.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PixelAdventure.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class MenuButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerEnterHandler, IPointerExitHandler, ISubmitHandler
    {
        [SerializeField] private RectTransform artwork;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pressSound;
        [SerializeField] private AudioClip releaseSound;
        [SerializeField] private AudioClip lockedSound;
        [Tooltip("Audio Library names. Leave empty to use the individual clips above.")]
        [SerializeField] private string pressSoundName;
        [SerializeField] private string releaseSoundName;
        [SerializeField] private string lockedSoundName;
        [SerializeField] private bool locked;

        [Header("Jump button audio")]
        [Tooltip("Shared jump-button sound settings. When assigned, replaces both normal click sounds with one sound on press.")]
        [SerializeField] private JumpButtonSound jumpSound;

        public void SetJumpSound(JumpButtonSound settings) => jumpSound = settings;

        private Button button;
        private Vector2 restingPosition;
        private Vector3 restingScale;
        private Vector3 targetScale;
        private bool pressed;
        private bool hovered;
        private int activePointer = int.MinValue;

        public void Configure(RectTransform visual, AudioSource source, AudioClip down, AudioClip up, AudioClip denied)
        {
            artwork = visual;
            audioSource = source;
            pressSound = down;
            releaseSound = up;
            lockedSound = denied;
            pressSoundName = down != null ? down.name : string.Empty;
            releaseSoundName = up != null ? up.name : string.Empty;
            lockedSoundName = denied != null ? denied.name : string.Empty;
        }

        public void SetLocked(bool value) => locked = value;

        private void Awake()
        {
            button = GetComponent<Button>();
            restingPosition = artwork.anchoredPosition;
            restingScale = artwork.localScale;
            targetScale = restingScale;
            button.onClick.AddListener(PlayRelease);
        }

        private void OnEnable()
        {
            pressed = false;
            hovered = false;
            activePointer = int.MinValue;
        }

        private void Update()
        {
            artwork.localScale = Vector3.Lerp(artwork.localScale, targetScale,
                1f - Mathf.Exp(-30f * Time.unscaledDeltaTime));
            Vector2 destination = restingPosition + (pressed ? new Vector2(0, -3) : Vector2.zero);
            artwork.anchoredPosition = Vector2.Lerp(artwork.anchoredPosition, destination,
                1f - Mathf.Exp(-35f * Time.unscaledDeltaTime));
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !button.IsInteractable()
                || activePointer != int.MinValue)
                return;

            activePointer = eventData.pointerId;
            pressed = true;
            targetScale = restingScale * 0.94f;
            artwork.localScale = targetScale;
            artwork.anchoredPosition = restingPosition + new Vector2(0, -3);
            if (jumpSound != null)
                Play(string.Empty, jumpSound.Clip, jumpSound.Volume);
            else
                Play(pressSoundName, pressSound, 0.8f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointer)
                return;

            activePointer = int.MinValue;
            pressed = false;
            targetScale = restingScale * (hovered ? 1.015f : 1f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            if (!pressed)
                targetScale = restingScale * 1.015f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            pressed = false;
            activePointer = int.MinValue;
            targetScale = restingScale;
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (button.IsInteractable())
                targetScale = restingScale * 0.94f;
        }

        private void PlayRelease()
        {
            pressed = false;
            targetScale = restingScale;
            if (jumpSound == null)
                Play(locked ? lockedSoundName : releaseSoundName, locked ? lockedSound : releaseSound, 1);
        }

        private void Play(string soundName, AudioClip clip, float volume)
        {
            if (!isActiveAndEnabled) return;
            if (AudioManager.Instance != null && AudioManager.Instance.TryPlaySound(soundName, volume))
                return;
            if (audioSource != null && audioSource.isActiveAndEnabled && clip != null)
                audioSource.PlayOneShot(clip, volume);
        }

        private void OnDisable()
        {
            if (artwork == null)
                return;

            artwork.localScale = restingScale == Vector3.zero ? Vector3.one : restingScale;
            artwork.anchoredPosition = restingPosition;
            targetScale = artwork.localScale;
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(PlayRelease);
        }
    }
}
