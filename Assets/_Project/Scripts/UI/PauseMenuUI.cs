using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PauseMenuUI : MonoBehaviour
{
    public static bool IsPaused { get; private set; }
    public static event Action<bool> OnPauseChanged;

    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private SettingsMenuUI settingsMenu;

    [Header("Input")]
    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;
    [SerializeField] private KeyCode pauseButton = KeyCode.JoystickButton7;
    [SerializeField] private bool pauseAudio = true;

    private bool levelFinished;

    private void Awake()
    {
        if (resumeButton != null)
        {
            resumeButton.onClick.AddListener(Resume);
        }
        if (restartButton != null)
        {
            restartButton.onClick.AddListener(RestartLevel);
        }
        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        }
        if (settingsButton != null)
        {
            settingsButton.onClick.AddListener(OpenSettings);
        }

        IsPaused = false;
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    private void OnEnable() => LevelExit2D.OnLevelCompleted += HandleLevelCompleted;

    private void OnDisable()
    {
        LevelExit2D.OnLevelCompleted -= HandleLevelCompleted;

        // Don't leave the game frozen
        if (IsPaused)
        {
            SetPaused(false);
        }
    }

    private void Update()
    {
        if (SceneLoader.IsLoading || levelFinished || SettingsMenuUI.IsOpen)
        {
            return;
        }

        if (Input.GetKeyDown(pauseKey) || Input.GetKeyDown(pauseButton))
        {
            TogglePause();
        }
    }

    public void TogglePause() => SetPaused(!IsPaused);

    public void Pause() => SetPaused(true);

    public void Resume() => SetPaused(false);

    public void OpenSettings()
    {
        if (settingsMenu == null || !IsPaused)
        {
            return;
        }
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
        settingsMenu.Open(HandleSettingsClosed);
    }

    private void HandleSettingsClosed()
    {
        if (!IsPaused)
        {
            return;
        }
        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
        }
        if (settingsButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(settingsButton.gameObject);
        }
    }

    public void RestartLevel()
    {
        SetPaused(false);
        SceneLoader.ReloadCurrentScene();
    }

    public void ReturnToMainMenu()
    {
        SetPaused(false);
        SceneLoader.LoadMainMenu();
    }

    private void SetPaused(bool paused)
    {
        if (!paused && SettingsMenuUI.IsOpen && settingsMenu != null)
        {
            settingsMenu.Close();
        }

        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        if (pauseAudio)
        {
            AudioListener.pause = paused;
        }

        if (pausePanel != null)
        {
            pausePanel.SetActive(paused);
        }

        if (paused && resumeButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }

        OnPauseChanged?.Invoke(paused);
    }

    private void HandleLevelCompleted() => levelFinished = true;
}
