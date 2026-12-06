using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string firstLevel = "Level1_Intro";
    [SerializeField] private string[] levelScenes = { "Level1_Intro", "Level2_Mid", "Level3_Finale" };

    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject levelSelectPanel;

    [Header("Main Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button levelSelectButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Settings")]
    [SerializeField] private SettingsMenuUI settingsMenu;

    [Header("Level Select")]
    [Tooltip("One button per entry in Level Scenes, same order.")]
    [SerializeField] private Button[] levelButtons;
    [SerializeField] private Button backButton;

    private void Awake()
    {
        if (startButton != null)
        {
            startButton.onClick.AddListener(StartGame);
        }
        if (levelSelectButton != null)
        {
            levelSelectButton.onClick.AddListener(OpenLevelSelect);
        }
        if (backButton != null)
        {
            backButton.onClick.AddListener(CloseLevelSelect);
        }
        if (settingsButton != null)
        {
            settingsButton.onClick.AddListener(OpenSettings);
        }
        if (quitButton != null)
        {
            quitButton.onClick.AddListener(SceneLoader.QuitGame);
#if UNITY_WEBGL
            quitButton.gameObject.SetActive(false);
#endif
        }

        for (int i = 0; i < levelButtons.Length; i++)
        {
            // Keep each callback tied to its own scene index.
            int index = i;
            if (levelButtons[i] != null)
            {
                levelButtons[i].onClick.AddListener(() => LoadLevel(index));
            }
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        CloseLevelSelect();
    }

    private void Update()
    {
        if (SettingsMenuUI.IsOpen)
        {
            return;
        }
        if (levelSelectPanel != null && levelSelectPanel.activeSelf && (Input.GetKeyDown(KeyCode.Escape) || GamepadInput.BackPressed))
        {
            CloseLevelSelect();
        }
    }

    public void StartGame() => SceneLoader.Load(firstLevel);

    public void LoadLevel(int index)
    {
        if (index >= 0 && index < levelScenes.Length)
        {
            SceneLoader.Load(levelScenes[index]);
        }
    }

    public void OpenLevelSelect()
    {
        ShowPanel(levelSelectPanel, levelButtons.Length > 0 ? levelButtons[0] : backButton);
    }

    public void CloseLevelSelect()
    {
        ShowPanel(mainPanel, startButton);
    }

    public void OpenSettings()
    {
        if (settingsMenu == null)
        {
            return;
        }
        ShowPanel(null, null);
        settingsMenu.Open(() => ShowPanel(mainPanel, settingsButton != null ? settingsButton : startButton));
    }

    private void ShowPanel(GameObject panel, Selectable firstSelected)
    {
        if (mainPanel != null)
        {
            mainPanel.SetActive(panel == mainPanel);
        }
        if (levelSelectPanel != null)
        {
            levelSelectPanel.SetActive(panel == levelSelectPanel);
        }

        if (firstSelected != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }
    }
}
