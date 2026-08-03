using UnityEngine;

/// <summary>
/// Place one of these in a scene to start the right background track when that
/// scene loads. Keeps scene-specific music choices out of the AudioManager.
///
/// Leave the clip empty to use one of the AudioManager's shared tracks based on
/// the selected role.
/// </summary>
[DefaultExecutionOrder(-900)]
public class MusicPlayer : MonoBehaviour
{
    private enum Track
    {
        Custom,
        MenuMusic,
        GameplayMusic
    }

    [Tooltip("Which track to play. Custom uses the clip below; the others use the AudioManager's shared clips.")]
    [SerializeField] private Track track = Track.MenuMusic;

    [Tooltip("Used only when Track is set to Custom.")]
    [SerializeField] private AudioClip customClip;

    private void Start()
    {
        if (AudioManager.Instance == null)
        {
            return;
        }

        AudioClip clip = ResolveClip();
        if (clip != null)
        {
            AudioManager.Instance.PlayMusic(clip);
        }
    }

    private AudioClip ResolveClip()
    {
        switch (track)
        {
            case Track.MenuMusic:
                return AudioManager.Instance.MenuMusicClip;
            case Track.GameplayMusic:
                return AudioManager.Instance.GameplayMusicClip;
            default:
                return customClip;
        }
    }
}
