using UnityEngine;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Slider volumeSlider; // Master volume
    [SerializeField] private Slider musicSlider;  // Optional
    [SerializeField] private Slider sfxSlider;    // Optional
    [SerializeField] private Toggle fullscreenToggle;

    private void OnEnable()
    {
        RefreshControls();
    }

    private void RefreshControls()
    {
        float masterVolume = PlayerPrefs.GetFloat(AudioManager.MasterPrefKey, 1f);
        float musicVolume = PlayerPrefs.GetFloat(AudioManager.MusicPrefKey, 1f);
        float sfxVolume = PlayerPrefs.GetFloat(AudioManager.SFXPrefKey, 1f);

        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(masterVolume);
        }

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(musicVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(sfxVolume);
        }

        if (AudioManager.Instance != null)
        {
            // Refreshing the panel must mirror the saved values, not create new
            // ones or become the first place where those values take effect.
            AudioManager.Instance.ApplySavedVolumes();
        }
        else
        {
            AudioListener.volume = masterVolume;
        }

        if (fullscreenToggle != null)
        {
            bool isFullscreen = PlayerPrefs.GetInt("FullscreenPreference", 1) == 1;
            fullscreenToggle.SetIsOnWithoutNotify(isFullscreen);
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
            AudioListener.volume = SaveVolumePreference(AudioManager.MasterPrefKey, volume);
        }
    }

    // Called when the Music Volume Slider is changed
    public void SetMusicVolume(float volume)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetMusicVolume(volume);
        }
        else
        {
            SaveVolumePreference(AudioManager.MusicPrefKey, volume);
        }
    }

    // Called when the SFX Volume Slider is changed
    public void SetSFXVolume(float volume)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(volume);
        }
        else
        {
            SaveVolumePreference(AudioManager.SFXPrefKey, volume);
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

    private static float SaveVolumePreference(string key, float volume)
    {
        float clampedVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(key, clampedVolume);
        PlayerPrefs.Save();
        return clampedVolume;
    }
}
