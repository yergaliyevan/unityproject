using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// main menu: New Game, Continue, Settings, Quit
public class MainMenu : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider volumeSlider;     // music
    [SerializeField] private Slider soundSlider;      // sound effects
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Button continueButton;   // hidden if there is no save

    [Header("Scenes")]
    [SerializeField] private string gameSceneName = "Shop";

    private void Start()
    {
        continueButton.gameObject.SetActive(SaveSystem.HasSave());

        // load saved settings (fullscreen is on by default)
        bool fullscreen = PlayerPrefs.GetInt("fullscreen", 1) == 1;
        Screen.fullScreen = fullscreen;
        fullscreenToggle.isOn = fullscreen;

        if (AudioManager.Instance != null)
        {
            volumeSlider.value = AudioManager.Instance.GetMusicVolume();
            soundSlider.value = AudioManager.Instance.GetSoundVolume();
        }
    }

    // "New Game" button: delete the progress and start from day 1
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

    // "Settings" button
    public void OpenSettings()
    {
        settingsPanel.SetActive(true);
    }

    // "Back" button in the settings
    public void CloseSettings()
    {
        PlayerPrefs.Save();
        settingsPanel.SetActive(false);
    }

    // Music slider -> On Value Changed
    public void SetVolume(float value)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(value);
    }

    // Sounds slider -> On Value Changed
    public void SetSoundVolume(float value)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetSoundVolume(value);
    }

    // Fullscreen toggle -> On Value Changed
    public void SetFullscreen(bool isOn)
    {
        Screen.fullScreen = isOn;
        PlayerPrefs.SetInt("fullscreen", isOn ? 1 : 0);
    }

    // "Quit" button (works only in the build, not in the editor)
    public void Quit()
    {
        Debug.Log("Quit");
        Application.Quit();
    }
}
