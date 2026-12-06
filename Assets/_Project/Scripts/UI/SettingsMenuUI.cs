using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SettingsMenuUI : MonoBehaviour
{
    [Serializable]
    private class RebindRow
    {
        [SerializeField] private BindableAction action;
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text label;

        public BindableAction Action => action;
        public Button Button => button;
        public TMP_Text Label => label;
    }

    public static bool IsOpen { get; private set; }

    [SerializeField] private GameObject panel;

    [Header("Audio")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("Display")]
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Toggle vsyncToggle;

    [Header("Interface")]
    [SerializeField] private Toggle showTimerToggle;
    [SerializeField] private Toggle showFlowMeterToggle;

    [Header("Controls")]
    [SerializeField] private RebindRow[] rebinds;
    [SerializeField] private string waitingText = "Press a key...";

    [Header("Buttons")]
    [SerializeField] private Button resetButton;
    [SerializeField] private Button backButton;

    private static KeyCode[] keyboardKeys;

    private Action onClosed;
    private RebindRow waitingRow;
    private int waitStartFrame;
    private GameObject reselectNextFrame;
    private bool wired;

    private GameObject Panel => panel != null ? panel : gameObject;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => IsOpen = false;

    private void Awake()
    {
        Wire();
    }

    private void Wire()
    {
        if (wired)
        {
            return;
        }
        wired = true;

        if (masterSlider != null)
        {
            masterSlider.onValueChanged.AddListener(v => GameSettings.MasterVolume = v);
        }
        if (musicSlider != null)
        {
            musicSlider.onValueChanged.AddListener(v => GameSettings.MusicVolume = v);
        }
        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.AddListener(v => GameSettings.SfxVolume = v);
        }
        if (fullscreenToggle != null)
        {
            fullscreenToggle.onValueChanged.AddListener(v => GameSettings.Fullscreen = v);
        }
        if (vsyncToggle != null)
        {
            vsyncToggle.onValueChanged.AddListener(v => GameSettings.VSync = v);
        }
        if (showTimerToggle != null)
        {
            showTimerToggle.onValueChanged.AddListener(v => GameSettings.ShowTimer = v);
        }
        if (showFlowMeterToggle != null)
        {
            showFlowMeterToggle.onValueChanged.AddListener(v => GameSettings.ShowFlowMeter = v);
        }
        if (resetButton != null)
        {
            resetButton.onClick.AddListener(ResetToDefaults);
        }
        if (backButton != null)
        {
            backButton.onClick.AddListener(Close);
        }

        if (rebinds != null)
        {
            foreach (RebindRow row in rebinds)
            {
                if (row.Button != null)
                {
                    row.Button.onClick.AddListener(() => StartRebind(row));
                }
            }
        }
    }

    public void Open(Action closedCallback = null)
    {
        Wire();
        onClosed = closedCallback;
        IsOpen = true;
        Panel.SetActive(true);
        Refresh();
        Select(masterSlider != null ? masterSlider.gameObject : backButton != null ? backButton.gameObject : null);
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }
        CancelRebind();
        GameSettings.Save();
        IsOpen = false;
        Panel.SetActive(false);

        Action callback = onClosed;
        onClosed = null;
        callback?.Invoke();
    }

    private void OnDisable()
    {
        if (IsOpen && !Panel.activeInHierarchy)
        {
            IsOpen = false;
        }
    }

    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }

        if (reselectNextFrame != null)
        {
            Select(reselectNextFrame);
            reselectNextFrame = null;
        }

        if (waitingRow != null)
        {
            ListenForKey();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1))
        {
            Close();
        }
    }

    private void Refresh()
    {
        if (masterSlider != null)
        {
            masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        }
        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        }
        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        }
        if (fullscreenToggle != null)
        {
            fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
        }
        if (vsyncToggle != null)
        {
            vsyncToggle.SetIsOnWithoutNotify(GameSettings.VSync);
        }
        if (showTimerToggle != null)
        {
            showTimerToggle.SetIsOnWithoutNotify(GameSettings.ShowTimer);
        }
        if (showFlowMeterToggle != null)
        {
            showFlowMeterToggle.SetIsOnWithoutNotify(GameSettings.ShowFlowMeter);
        }

        if (rebinds == null)
        {
            return;
        }
        foreach (RebindRow row in rebinds)
        {
            if (row.Label != null)
            {
                row.Label.text = KeyName(GameSettings.GetKey(row.Action));
            }
        }
    }

    private void ResetToDefaults()
    {
        CancelRebind();
        GameSettings.ResetToDefaults();
        Refresh();
    }

    private void StartRebind(RebindRow row)
    {
        CancelRebind();
        waitingRow = row;
        waitStartFrame = Time.frameCount;
        if (row.Label != null)
        {
            row.Label.text = waitingText;
        }

        // Stop Space/Enter from clicking the button again while we listen
        Select(null);
    }

    private void CancelRebind()
    {
        if (waitingRow == null)
        {
            return;
        }
        RebindRow row = waitingRow;
        waitingRow = null;
        Refresh();
        reselectNextFrame = row.Button != null ? row.Button.gameObject : null;
    }

    private void ListenForKey()
    {
        // Skip the opening frame so its key isn't captured as the new binding.
        if (Time.frameCount == waitStartFrame)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CancelRebind();
            return;
        }

        foreach (KeyCode key in KeyboardKeys())
        {
            if (!Input.GetKeyDown(key))
            {
                continue;
            }
            GameSettings.SetKey(waitingRow.Action, key);
            CancelRebind();
            return;
        }
    }

    private static IEnumerable<KeyCode> KeyboardKeys()
    {
        if (keyboardKeys == null)
        {
            List<KeyCode> keys = new List<KeyCode>();
            foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
            {
                string name = key.ToString();
                if (key == KeyCode.None || key == KeyCode.Escape || name.StartsWith("Mouse") || name.StartsWith("Joystick"))
                {
                    continue;
                }
                keys.Add(key);
            }
            keyboardKeys = keys.ToArray();
        }
        return keyboardKeys;
    }

    private static string KeyName(KeyCode key)
    {
        switch (key)
        {
            case KeyCode.LeftShift: return "Left Shift";
            case KeyCode.RightShift: return "Right Shift";
            case KeyCode.LeftControl: return "Left Ctrl";
            case KeyCode.RightControl: return "Right Ctrl";
            case KeyCode.LeftAlt: return "Left Alt";
            case KeyCode.RightAlt: return "Right Alt";
            case KeyCode.Return: return "Enter";
            default: return key.ToString();
        }
    }

    private static void Select(GameObject target)
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(target);
        }
    }
}
