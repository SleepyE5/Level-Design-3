using System;
using System.Collections.Generic;
using UnityEngine;

public enum BindableAction
{
    Jump,
    Dash,
    Swing
}

// Player settings saved in PlayerPrefs
public static class GameSettings
{
    private const string MasterKey = "Settings_MasterVolume";
    private const string MusicKey = "Settings_MusicVolume";
    private const string SfxKey = "Settings_SfxVolume";
    private const string FullscreenKey = "Settings_Fullscreen";
    private const string VSyncKey = "Settings_VSync";
    private const string ShowTimerKey = "Settings_ShowTimer";
    private const string ShowFlowKey = "Settings_ShowFlowMeter";
    private const string BindingPrefix = "Settings_Key_";

    public static event Action OnChanged;

    private static readonly Dictionary<BindableAction, KeyCode> bindings = new Dictionary<BindableAction, KeyCode>();
    private static bool loaded;
    private static float masterVolume = 1f;
    private static float musicVolume = 1f;
    private static float sfxVolume = 1f;
    private static bool showTimer = true;
    private static bool showFlowMeter = true;

    public static float MasterVolume
    {
        get { Load(); return masterVolume; }
        set { Load(); masterVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MasterKey, masterVolume); Apply(); }
    }

    public static float MusicVolume
    {
        get { Load(); return musicVolume; }
        set { Load(); musicVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicKey, musicVolume); Apply(); }
    }

    public static float SfxVolume
    {
        get { Load(); return sfxVolume; }
        set { Load(); sfxVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(SfxKey, sfxVolume); Apply(); }
    }

    public static bool Fullscreen
    {
        get => Screen.fullScreen;
        set
        {
            Screen.fullScreen = value;
            PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
            OnChanged?.Invoke();
        }
    }

    public static bool VSync
    {
        get => QualitySettings.vSyncCount > 0;
        set
        {
            QualitySettings.vSyncCount = value ? 1 : 0;
            PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0);
            OnChanged?.Invoke();
        }
    }

    public static bool ShowTimer
    {
        get { Load(); return showTimer; }
        set { Load(); showTimer = value; PlayerPrefs.SetInt(ShowTimerKey, value ? 1 : 0); OnChanged?.Invoke(); }
    }

    public static bool ShowFlowMeter
    {
        get { Load(); return showFlowMeter; }
        set { Load(); showFlowMeter = value; PlayerPrefs.SetInt(ShowFlowKey, value ? 1 : 0); OnChanged?.Invoke(); }
    }

    public static KeyCode DefaultKey(BindableAction action)
    {
        switch (action)
        {
            case BindableAction.Jump: return KeyCode.Space;
            case BindableAction.Dash: return KeyCode.LeftShift;
            case BindableAction.Swing: return KeyCode.E;
            default: return KeyCode.None;
        }
    }

    // Returns the rebound key, or the fallback if the player never changed it
    public static KeyCode GetKey(BindableAction action, KeyCode fallback)
    {
        Load();
        return bindings.TryGetValue(action, out KeyCode key) ? key : fallback;
    }

    public static KeyCode GetKey(BindableAction action) => GetKey(action, DefaultKey(action));

    public static void SetKey(BindableAction action, KeyCode key)
    {
        Load();
        bindings[action] = key;
        PlayerPrefs.SetInt(BindingPrefix + action, (int)key);
        Apply();
    }

    public static void ResetToDefaults()
    {
        Load();
        foreach (BindableAction action in Enum.GetValues(typeof(BindableAction)))
            PlayerPrefs.DeleteKey(BindingPrefix + action);
        bindings.Clear();

        masterVolume = musicVolume = sfxVolume = 1f;
        PlayerPrefs.SetFloat(MasterKey, 1f);
        PlayerPrefs.SetFloat(MusicKey, 1f);
        PlayerPrefs.SetFloat(SfxKey, 1f);

        showTimer = showFlowMeter = true;
        PlayerPrefs.SetInt(ShowTimerKey, 1);
        PlayerPrefs.SetInt(ShowFlowKey, 1);
        QualitySettings.vSyncCount = 1;
        PlayerPrefs.SetInt(VSyncKey, 1);
        Apply();
    }

    public static void Save() => PlayerPrefs.Save();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        OnChanged = null;
        loaded = false;
        bindings.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyOnStartup()
    {
        Load();
        if (PlayerPrefs.HasKey(FullscreenKey))
        {
            Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey) == 1;
        }
        if (PlayerPrefs.HasKey(VSyncKey))
        {
            QualitySettings.vSyncCount = PlayerPrefs.GetInt(VSyncKey) == 1 ? 1 : 0;
        }
        AudioListener.volume = masterVolume;
    }

    private static void Load()
    {
        if (loaded)
        {
            return;
        }
        loaded = true;

        masterVolume = PlayerPrefs.GetFloat(MasterKey, 1f);
        musicVolume = PlayerPrefs.GetFloat(MusicKey, 1f);
        sfxVolume = PlayerPrefs.GetFloat(SfxKey, 1f);
        showTimer = PlayerPrefs.GetInt(ShowTimerKey, 1) == 1;
        showFlowMeter = PlayerPrefs.GetInt(ShowFlowKey, 1) == 1;

        foreach (BindableAction action in Enum.GetValues(typeof(BindableAction)))
        {
            string key = BindingPrefix + action;
            if (PlayerPrefs.HasKey(key))
            {
                bindings[action] = (KeyCode)PlayerPrefs.GetInt(key);
            }
        }
    }

    private static void Apply()
    {
        AudioListener.volume = masterVolume;
        OnChanged?.Invoke();
    }
}
