using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro; // For TextMeshPro Dropdowns

public class SettingsMenu : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Slider volumeSlider; // Master volume
    [SerializeField] private Slider musicSlider;  // Optional
    [SerializeField] private Slider sfxSlider;    // Optional
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Dropdown resolutionDropdown;

    private Resolution[] resolutions;

    private void Start()
    {
        // 1. Setup Resolutions
        resolutions = Screen.resolutions;
        
        if (resolutionDropdown != null)
        {
            resolutionDropdown.ClearOptions();

            List<string> options = new List<string>();
            int currentResolutionIndex = 0;

            for (int i = 0; i < resolutions.Length; i++)
            {
                string option = resolutions[i].width + " x " + resolutions[i].height + " @ " + resolutions[i].refreshRateRatio.value + "hz";
                options.Add(option);

                // Check if this is our current screen resolution
                if (resolutions[i].width == Screen.currentResolution.width &&
                    resolutions[i].height == Screen.currentResolution.height)
                {
                    currentResolutionIndex = i;
                }
            }

            resolutionDropdown.AddOptions(options);
            
            // Load saved resolution or default to current
            int savedResIndex = PlayerPrefs.GetInt("ResolutionPreference", currentResolutionIndex);
            resolutionDropdown.value = savedResIndex;
            resolutionDropdown.RefreshShownValue();
        }

        // 2. Load Saved Settings (Volume & Fullscreen)
        if (volumeSlider != null)
        {
            volumeSlider.value = PlayerPrefs.GetFloat(AudioManager.MasterPrefKey, 1f); // Default max volume
            SetVolume(volumeSlider.value);
        }

        if (musicSlider != null)
        {
            musicSlider.value = PlayerPrefs.GetFloat(AudioManager.MusicPrefKey, 1f);
            SetMusicVolume(musicSlider.value);
        }

        if (sfxSlider != null)
        {
            sfxSlider.value = PlayerPrefs.GetFloat(AudioManager.SFXPrefKey, 1f);
            SetSFXVolume(sfxSlider.value);
        }

        if (fullscreenToggle != null)
        {
            // PlayerPrefs doesn't support bools, so we use 1 for true and 0 for false
            bool isFullscreen = PlayerPrefs.GetInt("FullscreenPreference", 1) == 1; 
            fullscreenToggle.isOn = isFullscreen;
            SetFullscreen(isFullscreen);
        }
    }

    // Called when the Master Volume Slider is changed
    public void SetVolume(float volume)
    {
        if (AudioManager.Instance != null)
        {
            // Route through the mixer + PlayerPrefs.
            AudioManager.Instance.SetMasterVolume(volume);
        }
        else
        {
            // Fallback only when no AudioManager exists in the scene at all
            // (e.g. a standalone menu). Here the AudioListener is the only gain
            // stage, so driving it directly is correct.
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat(AudioManager.MasterPrefKey, volume);
            PlayerPrefs.Save();
        }
    }

    // Called when the Music Volume Slider is changed
    public void SetMusicVolume(float volume)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetMusicVolume(volume);
        }
    }

    // Called when the SFX Volume Slider is changed
    public void SetSFXVolume(float volume)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(volume);
        }
    }

    // Called when the Fullscreen Toggle is changed
    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;

        // Save the setting
        PlayerPrefs.SetInt("FullscreenPreference", isFullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }

    // Called when the Resolution Dropdown is changed
    public void SetResolution(int resolutionIndex)
    {
        Resolution resolution = resolutions[resolutionIndex];
        Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreen);

        // Save the setting
        PlayerPrefs.SetInt("ResolutionPreference", resolutionIndex);
        PlayerPrefs.Save();
    }
}
