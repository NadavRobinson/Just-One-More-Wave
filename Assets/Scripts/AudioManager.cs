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
[DefaultExecutionOrder(-1000)]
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

    [Header("Music")]
    [Tooltip("Seconds to crossfade between music tracks.")]
    [SerializeField] private float musicFadeDuration = 1f;

    private Coroutine musicFadeRoutine;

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

    private void Start()
    {
        if (Instance != this)
        {
            return;
        }

        // Exposed AudioMixer values are not guaranteed to accept changes during
        // Awake. Apply them again at the start of the first frame. The early
        // execution order ensures this happens before MusicPlayer starts a track.
        ApplySavedVolumes();
    }

    /// <summary>Reads all three saved volumes from PlayerPrefs and pushes them to the mixer.</summary>
    public void ApplySavedVolumes()
    {
        SetMasterVolume(PlayerPrefs.GetFloat(MasterPrefKey, 1f), save: false);
        SetMusicVolume(PlayerPrefs.GetFloat(MusicPrefKey, 1f), save: false);
        SetSFXVolume(PlayerPrefs.GetFloat(SFXPrefKey, 1f), save: false);
    }

    /// <summary>Play a looping music track, crossfading from whatever is currently
    /// playing. Passing the same clip that is already playing is a no-op so we
    /// don't restart music on every scene load.</summary>
    public void PlayMusic(AudioClip clip)
    {
        if (musicSource == null || clip == null)
        {
            return;
        }

        // Already playing this track at (near) full volume: nothing to do. But if
        // it was ducked to silence (e.g. by a scene-change fade-out), fade it back
        // in rather than leaving it muted.
        if (musicSource.clip == clip && musicSource.isPlaying)
        {
            if (musicSource.volume < 0.99f)
            {
                if (musicFadeRoutine != null)
                {
                    StopCoroutine(musicFadeRoutine);
                }
                musicFadeRoutine = StartCoroutine(FadeMusicIn());
            }
            return;
        }

        // Fade out the old track, swap, fade the new one in. Restart cleanly if a
        // previous fade is still running.
        if (musicFadeRoutine != null)
        {
            StopCoroutine(musicFadeRoutine);
        }
        musicFadeRoutine = StartCoroutine(CrossfadeMusic(clip));
    }

    private System.Collections.IEnumerator CrossfadeMusic(AudioClip nextClip)
    {
        // Fade out the current track (only if something is actually playing).
        if (musicSource.isPlaying)
        {
            yield return FadeMusicVolume(musicSource.volume, 0f);
        }

        musicSource.clip = nextClip;
        musicSource.loop = true;
        musicSource.volume = 0f;
        musicSource.Play();

        // Fade the new track up to full source volume. The mixer's MusicVolume
        // param still governs the user-facing level, so this stays at 1.
        yield return FadeMusicVolume(0f, 1f);

        musicFadeRoutine = null;
    }

    private System.Collections.IEnumerator FadeMusicIn()
    {
        yield return FadeMusicVolume(musicSource.volume, 1f);
        musicFadeRoutine = null;
    }

    private System.Collections.IEnumerator FadeMusicVolume(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < musicFadeDuration)
        {
            // Unscaled so the fade still runs while the game is paused (timeScale 0).
            elapsed += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(from, to, elapsed / musicFadeDuration);
            yield return null;
        }

        musicSource.volume = to;
    }

    public void StopMusic()
    {
        if (musicSource != null)
        {
            if (musicFadeRoutine != null)
            {
                StopCoroutine(musicFadeRoutine);
                musicFadeRoutine = null;
            }
            musicSource.Stop();
        }
    }

    /// <summary>Fade the current music down to silence over the given time, without
    /// swapping tracks. Used to sync the music with a screen fade-to-black before a
    /// scene change; the next scene's MusicPlayer then fades its track back in.</summary>
    public void FadeOutMusic(float duration)
    {
        if (musicSource == null || !musicSource.isPlaying)
        {
            return;
        }

        if (musicFadeRoutine != null)
        {
            StopCoroutine(musicFadeRoutine);
        }
        musicFadeRoutine = StartCoroutine(FadeOutRoutine(duration));
    }

    private System.Collections.IEnumerator FadeOutRoutine(float duration)
    {
        float from = musicSource.volume;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(from, 0f, elapsed / duration);
            yield return null;
        }

        musicSource.volume = 0f;
        musicFadeRoutine = null;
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

    /// <summary>
    /// Plays a one-shot through the SFX mixer group at a custom playback speed.
    /// A temporary source keeps its pitch independent from other simultaneous SFX.
    /// </summary>
    public void PlaySFXWithPitch(AudioClip clip, float pitch, float volumeScale = 1f)
    {
        if (sfxSource == null || clip == null)
        {
            return;
        }

        float safePitch = Mathf.Clamp(pitch, 0.1f, 3f);
        if (Mathf.Approximately(safePitch, 1f))
        {
            PlaySFX(clip, volumeScale);
            return;
        }

        GameObject sourceObject = new GameObject("Pitched SFX - " + clip.name);
        sourceObject.transform.SetParent(transform, false);

        AudioSource pitchedSource = sourceObject.AddComponent<AudioSource>();
        pitchedSource.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;
        pitchedSource.volume = sfxSource.volume * Mathf.Clamp01(volumeScale);
        pitchedSource.mute = sfxSource.mute;
        pitchedSource.spatialBlend = sfxSource.spatialBlend;
        pitchedSource.ignoreListenerPause = sfxSource.ignoreListenerPause;
        pitchedSource.ignoreListenerVolume = sfxSource.ignoreListenerVolume;
        pitchedSource.playOnAwake = false;
        pitchedSource.loop = false;
        pitchedSource.pitch = safePitch;
        pitchedSource.clip = clip;
        pitchedSource.Play();

        float playbackDuration = (clip.length / safePitch) + 0.1f;
        StartCoroutine(DestroyTemporarySfxSource(sourceObject, playbackDuration));
    }

    private System.Collections.IEnumerator DestroyTemporarySfxSource(GameObject sourceObject, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (sourceObject != null)
        {
            Destroy(sourceObject);
        }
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
