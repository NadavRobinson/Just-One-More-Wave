using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Central audio hub for music and sound effects.
/// Lives across scenes as a singleton so music keeps playing through scene loads
/// and any script can trigger SFX via AudioManager.Instance.
///
/// Volume is driven through an AudioMixer with three exposed parameters
/// (MasterVolume, MusicVolume, SFXVolume). Levels are saved to PlayerPrefs and
/// re-applied on start, so the Settings menu and the game stay in sync.
///
/// Everything degrades gracefully: if the mixer or a clip is missing, the
/// relevant call simply does nothing instead of throwing.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Mixer")]
    [Tooltip("AudioMixer with exposed float params: MasterVolume, MusicVolume, SFXVolume (in dB).")]
    [SerializeField] private AudioMixer mixer;

    [Header("Sources")]
    [Tooltip("Looping source for background music. Route its output to the Music mixer group.")]
    [SerializeField] private AudioSource musicSource;
    [Tooltip("One-shot source for sound effects. Route its output to the SFX mixer group.")]
    [SerializeField] private AudioSource sfxSource;

    [Header("Common Clips (optional)")]
    [SerializeField] private AudioClip uiClickClip;
    [SerializeField] private AudioClip menuMusicClip;
    [SerializeField] private AudioClip gameplayMusicClip;

    // Exposed AudioMixer parameter names. These must match the names exposed
    // on the mixer in the Unity editor exactly.
    public const string MasterParam = "MasterVolume";
    public const string MusicParam = "MusicVolume";
    public const string SFXParam = "SFXVolume";

    // PlayerPrefs keys. Values are stored linearly in the 0..1 range.
    public const string MasterPrefKey = "MasterVolumePreference";
    public const string MusicPrefKey = "MusicVolumePreference";
    public const string SFXPrefKey = "SFXVolumePreference";

    // Below this linear value we treat the channel as fully muted, because
    // Mathf.Log10(0) is negative infinity.
    private const float MinLinearVolume = 0.0001f;

    public AudioClip UIClickClip => uiClickClip;
    public AudioClip MenuMusicClip => menuMusicClip;
    public AudioClip GameplayMusicClip => gameplayMusicClip;

    private void Awake()
    {
        // Enforce a single persistent instance.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // When a mixer drives volume, the global AudioListener must stay fully
        // open — otherwise it acts as a second, hidden gain stage. A stale 0 saved
        // here by an earlier build would silence everything while mixer meters
        // still show signal, so we force it back to full.
        AudioListener.volume = 1f;

        // Apply saved volumes so the mixer matches the player's settings from the
        // very first frame, before any UI has a chance to push new values.
        ApplySavedVolumes();
    }

    /// <summary>Reads all three saved volumes from PlayerPrefs and pushes them to the mixer.</summary>
    public void ApplySavedVolumes()
    {
        SetMasterVolume(PlayerPrefs.GetFloat(MasterPrefKey, 1f), save: false);
        SetMusicVolume(PlayerPrefs.GetFloat(MusicPrefKey, 1f), save: false);
        SetSFXVolume(PlayerPrefs.GetFloat(SFXPrefKey, 1f), save: false);
    }

    /// <summary>Play a looping music track. Passing the same clip that is already
    /// playing is a no-op so we don't restart music on every scene load.</summary>
    public void PlayMusic(AudioClip clip)
    {
        if (musicSource == null || clip == null)
        {
            return;
        }

        if (musicSource.clip == clip && musicSource.isPlaying)
        {
            return;
        }

        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource != null)
        {
            musicSource.Stop();
        }
    }

    /// <summary>Play a one-shot sound effect.</summary>
    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (sfxSource == null || clip == null)
        {
            return;
        }

        sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
    }

    /// <summary>Convenience for the shared UI click sound.</summary>
    public void PlayUIClick()
    {
        PlaySFX(uiClickClip);
    }

    // --- Volume setters. Input is linear 0..1; the mixer works in dB. ---

    public void SetMasterVolume(float linear, bool save = true)
    {
        ApplyVolume(MasterParam, MasterPrefKey, linear, save);
    }

    public void SetMusicVolume(float linear, bool save = true)
    {
        ApplyVolume(MusicParam, MusicPrefKey, linear, save);
    }

    public void SetSFXVolume(float linear, bool save = true)
    {
        ApplyVolume(SFXParam, SFXPrefKey, linear, save);
    }

    private void ApplyVolume(string param, string prefKey, float linear, bool save)
    {
        linear = Mathf.Clamp01(linear);

        if (mixer != null)
        {
            // Convert linear 0..1 to decibels. -80 dB is the mixer's silence floor.
            float dB = linear <= MinLinearVolume ? -80f : Mathf.Log10(linear) * 20f;
            mixer.SetFloat(param, dB);
        }

        if (save)
        {
            PlayerPrefs.SetFloat(prefKey, linear);
            PlayerPrefs.Save();
        }
    }
}
