using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// plays music and sounds; it is in the MainMenu scene and stays when the scene changes
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;   // background music, Loop on
    [SerializeField] private AudioSource soundSource;   // short sounds

    [Header("Sounds")]
    [SerializeField] private AudioClip click;
    [SerializeField] private AudioClip coin;
    [SerializeField] private AudioClip success;
    [SerializeField] private AudioClip error;

    [Header("Volume at the first start")]
    [SerializeField] private float startMusicVolume = 0.12f;   // music is quieter than sounds
    [SerializeField] private float defaultSoundVolume = 1f;

    private void Awake()
    {
        // only one AudioManager, so the music doesn't start again in every scene
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // saved volume from the settings
        musicSource.volume = PlayerPrefs.GetFloat("musicVolume", startMusicVolume);
        soundSource.volume = PlayerPrefs.GetFloat("soundVolume", defaultSoundVolume);
        musicSource.Play();

        AddClickSounds();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AddClickSounds();
    }

    // every button in the scene plays the click sound
    private void AddClickSounds()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include);
        foreach (Button button in buttons)
        {
            button.onClick.RemoveListener(PlayClick);   // so it is not added twice
            button.onClick.AddListener(PlayClick);
        }
    }

    public float GetMusicVolume()
    {
        return musicSource.volume;
    }

    public float GetSoundVolume()
    {
        return soundSource.volume;
    }

    public void SetMusicVolume(float value)
    {
        musicSource.volume = value;
        PlayerPrefs.SetFloat("musicVolume", value);
    }

    public void SetSoundVolume(float value)
    {
        soundSource.volume = value;
        PlayerPrefs.SetFloat("soundVolume", value);
    }

    public void PlayClick()
    {
        soundSource.PlayOneShot(click);
    }

    public void PlayCoin()
    {
        soundSource.PlayOneShot(coin);
    }

    public void PlaySuccess()
    {
        soundSource.PlayOneShot(success);
    }

    public void PlayError()
    {
        soundSource.PlayOneShot(error);
    }
}
