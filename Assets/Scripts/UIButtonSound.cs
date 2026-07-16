using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Drop this on any UI Button to play a click sound through the AudioManager
/// when the button is pressed. Avoids hand-wiring a sound call into every
/// button's OnClick list.
///
/// Leave the clip empty to use the AudioManager's shared UI click sound.
/// </summary>
[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour
{
    [Tooltip("Optional override. If empty, the AudioManager's shared UI click clip is used.")]
    [SerializeField] private AudioClip clickOverride;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(PlayClick);
    }

    private void PlayClick()
    {
        if (AudioManager.Instance == null)
        {
            return;
        }

        if (clickOverride != null)
        {
            AudioManager.Instance.PlaySFX(clickOverride);
        }
        else
        {
            AudioManager.Instance.PlayUIClick();
        }
    }
}
