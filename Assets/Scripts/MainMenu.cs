using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main menu: Play / Settings / Quit. Settings are saved between sessions.
public class MainMenu : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider volumeSlider;     // music volume
    [SerializeField] private Slider soundSlider;      // sound effects volume
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Button continueButton;   // hidden when there is no saved game

    [Header("Scenes")]
    [SerializeField] private string gameSceneName = "Shop";

    private const string FullscreenKey = "fullscreen";

    private void Start()
    {
        settingsPanel.SetActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(SaveSystem.HasSave);

        // Load saved settings (fullscreen on by default); volumes are kept by the AudioManager
        bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
        Screen.fullScreen = fullscreen;
        AudioListener.volume = 1f;

        // Show saved values without triggering the change events
        fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
        if (AudioManager.Instance != null)
        {
            volumeSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            if (soundSlider != null) soundSlider.SetValueWithoutNotify(AudioManager.Instance.SoundVolume);
        }
    }

    // "New Game" button: forget the saved progress and start from day 1
    public void NewGame()
    {
        SaveSystem.ResetProgress();
        Play();
    }

    // "Continue" button
    public void Play()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    // Settings button
    public void OpenSettings()
    {
        settingsPanel.SetActive(true);
    }

    // Back button inside the settings panel
    public void CloseSettings()
    {
        PlayerPrefs.Save();
        settingsPanel.SetActive(false);
    }

    // Music slider -> On Value Changed -> Dynamic float -> SetVolume
    public void SetVolume(float value)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.MusicVolume = value;
    }

    // Sounds slider -> On Value Changed -> Dynamic float -> SetSoundVolume
    public void SetSoundVolume(float value)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SoundVolume = value;
    }

    // Toggle -> On Value Changed -> Dynamic bool -> SetFullscreen
    public void SetFullscreen(bool isOn)
    {
        Screen.fullScreen = isOn;
        PlayerPrefs.SetInt(FullscreenKey, isOn ? 1 : 0);
    }

    // Quit button
    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // stops Play mode in the editor
#else
        Application.Quit();
#endif
    }
}
