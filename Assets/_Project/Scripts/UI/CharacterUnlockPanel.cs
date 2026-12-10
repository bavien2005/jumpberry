using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PixelAdventure.Audio;

namespace PixelAdventure.UI
{
    [DisallowMultipleComponent]
    public sealed class CharacterUnlockPanel : MonoBehaviour
    {
        [Serializable]
        public sealed class Reward
        {
            [Min(0)] public int chapter;
            public string characterId;
            public string displayName;
            public Sprite previewSprite;
            public RuntimeAnimatorController idleController;
        }

        [Header("Chapter rewards")]
        [SerializeField] private Reward[] rewards;
        [Header("Editable UI references")]
        [SerializeField] private ChapterRun owner;
        [SerializeField] private Text chapterLabel;
        [SerializeField] private Text characterName;
        [SerializeField] private Image portrait;
        [SerializeField] private Animator portraitAnimator;
        [SerializeField] private Animator revealAnimator;
        [SerializeField] private Animator celebrationAnimator;
        [SerializeField] private Button continueButton;
        [Header("Timing and sound")]
        [SerializeField, Min(0)] private float enableContinueAfter = 0.55f;
        [SerializeField, Min(0)] private float leaveDelay = 0.08f;
        [SerializeField] private string unlockSound = "GemPickup";
        [SerializeField, Min(0)] private float soundDelay = 0.22f;
        [SerializeField, Range(0, 1)] private float soundVolume = 0.5f;

        private float openedAt;
        private bool soundPlayed;
        private bool leaving;

        public Button ContinueButton => continueButton;
        public string CurrentCharacterId { get; private set; }
        public bool IsVisible => gameObject.activeInHierarchy;

        public bool Show(int chapter)
        {
            Reward reward = Array.Find(rewards ?? Array.Empty<Reward>(), item => item.chapter == chapter);
            if (reward == null) return false;
            chapterLabel.text = $"PHẦN THƯỞNG CHƯƠNG {chapter + 1}";
            characterName.text = reward.displayName.ToUpperInvariant();
            CurrentCharacterId = reward.characterId;
            portrait.sprite = reward.previewSprite;
            portraitAnimator.runtimeAnimatorController = reward.idleController;
            gameObject.SetActive(true);
            openedAt = Time.unscaledTime;
            soundPlayed = leaving = false;
            continueButton.interactable = false;
            Restart(revealAnimator, "Reveal");
            Restart(portraitAnimator, "Idle");
            Restart(celebrationAnimator, "Burst");
            return true;
        }

        private static void Restart(Animator target, string state)
        {
            if (target == null || target.runtimeAnimatorController == null) return;
            target.Rebind();
            target.Play(state, 0, 0);
            target.Update(0);
        }

        private void Update()
        {
            if (leaving) return;
            float elapsed = Time.unscaledTime - openedAt;
            if (!soundPlayed && elapsed >= soundDelay)
            {
                soundPlayed = true;
                if (AudioManager.Instance != null)
                    AudioManager.Instance.TryPlaySound(unlockSound, soundVolume);
            }
            continueButton.interactable = elapsed >= enableContinueAfter;
            bool back = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            back |= Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
            if (back && continueButton.interactable)
                continueButton.onClick.Invoke();
        }

        public void Continue()
        {
            if (leaving || !continueButton.interactable) return;
            leaving = true;
            continueButton.interactable = false;
            StartCoroutine(Leave());
        }

        private IEnumerator Leave()
        {
            // Let the existing button release sound finish before unloading its scene.
            yield return new WaitForSecondsRealtime(leaveDelay);
            if (owner != null) owner.ReturnToMap();
            else Hide();
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
