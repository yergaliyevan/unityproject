using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main menu: Play / Settings / Quit. Settings are saved between sessions.
public class MainMenu : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Toggle fullscreenToggle;

    [Header("Scenes")]
    [SerializeField] private string gameSceneName = "Shop";

    private const string VolumeKey = "volume";
    private const string FullscreenKey = "fullscreen";

    private void Start()
    {
        // Load saved settings (defaults: full volume, fullscreen on)
        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, 1) == 1;

        AudioListener.volume = volume;   // master volume for the whole game
        Screen.fullScreen = fullscreen;

        // Show saved values without triggering the change events
        volumeSlider.SetValueWithoutNotify(volume);
        fullscreenToggle.SetIsOnWithoutNotify(fullscreen);

        settingsPanel.SetActive(false);
    }

    // Play button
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

    // Slider -> On Value Changed -> Dynamic float -> SetVolume
    public void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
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
