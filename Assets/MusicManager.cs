using UnityEngine;
using UnityEngine.UI;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;

    [Header("Music Settings")]
    public AudioSource musicSource;
    

    public Button muteButton;        
    public Sprite muteIcon;          
    public Sprite unmuteIcon;        

    private bool isMuted = false;

    private void Awake()
    {
        // Singleton (only one MusicManager across scenes)
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Persist across scenes
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Start music
        if (musicSource != null && !musicSource.isPlaying)
        {
            musicSource.loop = true;
            musicSource.Play();
        }

        // Setup button
        if (muteButton != null)
        {
            muteButton.onClick.AddListener(ToggleMute);
            UpdateButtonIcon();
        }
    }

    public void ToggleMute()
    {
        isMuted = !isMuted;
        musicSource.mute = isMuted;
        UpdateButtonIcon();
    }

    private void UpdateButtonIcon()
    {
        if (muteButton != null)
        {
            Image btnImage = muteButton.GetComponent<Image>();
            if (btnImage != null)
            {
                btnImage.sprite = isMuted ? muteIcon : unmuteIcon;
            }
        }
    }
}