using PixelAdventure.Audio;
using PixelAdventure.Monetization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PixelAdventure.UI
{
    public sealed class HomeSettingsPanel : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button openButton, closeButton, closeIcon, policyButton;
        [SerializeField] private Slider music, effects;
        [SerializeField] private Text musicPercent, effectsPercent;
        private GameObject previousSelection;
        public void Configure(GameObject view, Button open, Button close, Button x, Button policy,
            Slider musicSlider, Slider effectsSlider, Text musicLabel, Text effectsLabel)
        {
            panel=view; openButton=open; closeButton=close; closeIcon=x; policyButton=policy;
            music=musicSlider; effects=effectsSlider; musicPercent=musicLabel; effectsPercent=effectsLabel;
        }
        private void Awake()
        {
            panel.SetActive(false);
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            closeIcon.onClick.AddListener(Close);
            policyButton.onClick.AddListener(OpenPolicy);
            music.onValueChanged.AddListener(SetMusic);
            effects.onValueChanged.AddListener(SetEffects);
        }
        public void Open()
        {
            var manager=AudioManager.Instance;
            music.SetValueWithoutNotify(manager!=null?manager.MusicVolume:PlayerPrefs.GetFloat(AudioManager.MusicVolumeKey,.45f));
            effects.SetValueWithoutNotify(manager!=null?manager.EffectsVolume:PlayerPrefs.GetFloat(AudioManager.EffectsVolumeKey,.65f));
            RefreshLabels();
            previousSelection=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
            panel.transform.SetAsLastSibling(); panel.SetActive(true);
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(closeIcon.gameObject);
        }
        public void Close()
        {
            panel.SetActive(false); PlayerPrefs.Save();
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(previousSelection!=null?previousSelection:openButton.gameObject);
        }
        private void SetMusic(float value)
        {
            if(AudioManager.Instance!=null)AudioManager.Instance.SetMusicVolume(value);
            else PlayerPrefs.SetFloat(AudioManager.MusicVolumeKey,Mathf.Clamp01(value));
            RefreshLabels();
        }
        private void SetEffects(float value)
        {
            if(AudioManager.Instance!=null)AudioManager.Instance.SetEffectsVolume(value);
            else PlayerPrefs.SetFloat(AudioManager.EffectsVolumeKey,Mathf.Clamp01(value));
            RefreshLabels();
        }
        private void RefreshLabels()
        {
            musicPercent.text=Mathf.RoundToInt(music.value*100)+"%";
            effectsPercent.text=Mathf.RoundToInt(effects.value*100)+"%";
        }
        private void OpenPolicy()
        {
            var settings=JumpberryAdsSettings.Load();
            string url=settings!=null?settings.privacyPolicyUrl:"https://bavien2005.github.io/jumpberry-privacy/";
            if(System.Uri.TryCreate(url,System.UriKind.Absolute,out var uri)&&uri.Scheme=="https")Application.OpenURL(url);
        }
        private void Update()
        {
            if(panel.activeSelf&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Close();
        }
        private void OnApplicationPause(bool paused){if(paused)PlayerPrefs.Save();}
        private void OnDisable(){if(panel!=null)panel.SetActive(false);PlayerPrefs.Save();}
        private void OnDestroy()
        {
            if(openButton!=null)openButton.onClick.RemoveListener(Open);
            if(closeButton!=null)closeButton.onClick.RemoveListener(Close);
            if(closeIcon!=null)closeIcon.onClick.RemoveListener(Close);
            if(policyButton!=null)policyButton.onClick.RemoveListener(OpenPolicy);
            if(music!=null)music.onValueChanged.RemoveListener(SetMusic);
            if(effects!=null)effects.onValueChanged.RemoveListener(SetEffects);
        }
    }
}
