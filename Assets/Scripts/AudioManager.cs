using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Plays background music and sound effects. Lives across scenes (one instance only).
// Music and sound volumes are saved separately.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Clips")]
    [SerializeField] private AudioClip music;
    [SerializeField] private AudioClip click;
    [SerializeField] private AudioClip coin;
    [SerializeField] private AudioClip success;
    [SerializeField] private AudioClip error;

    [Header("Default volumes")]
    [SerializeField] private float startMusicVolume = 0.12f;   // music much quieter than effects
    [SerializeField] private float defaultSoundVolume = 1f;

    private const string MusicKey = "musicVolume2"; // new key: old saved (too loud) value is ignored
    private const string SoundKey = "soundVolume";

    private AudioSource musicSource;
    private AudioSource soundSource;

    public float MusicVolume
    {
        get => musicSource.volume;
        set
        {
            musicSource.volume = value;
            PlayerPrefs.SetFloat(MusicKey, value);
        }
    }

    public float SoundVolume
    {
        get => soundSource.volume;
        set
        {
            soundSource.volume = value;
            PlayerPrefs.SetFloat(SoundKey, value);
        }
    }

    private void Awake()
    {
        // every scene has an AudioManager; keep the first one so the music doesn't restart
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.clip = music;
        musicSource.loop = true;
        musicSource.volume = PlayerPrefs.GetFloat(MusicKey, startMusicVolume);
        if (music != null) musicSource.Play();

        soundSource = gameObject.AddComponent<AudioSource>();
        soundSource.volume = PlayerPrefs.GetFloat(SoundKey, defaultSoundVolume);

        SceneManager.sceneLoaded += OnSceneLoaded;
        AddClickSounds();
    }

    private void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AddClickSounds();
    }

    // Every button in the scene makes a click sound, no need to set it up by hand
    private void AddClickSounds()
    {
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            button.onClick.AddListener(PlayClick);
        }
    }

    public void PlayClick() => Play(click);
    public void PlayCoin() => Play(coin);
    public void PlaySuccess() => Play(success);
    public void PlayError() => Play(error);

    private void Play(AudioClip clip)
    {
        if (clip != null) soundSource.PlayOneShot(clip);
    }
}
