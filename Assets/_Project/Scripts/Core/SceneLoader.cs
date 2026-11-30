using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Static scene loading, optional fade if an instance exists
public class SceneLoader : MonoBehaviour
{
    public const string DefaultMainMenuScene = "MainMenu";

    [SerializeField] private string mainMenuScene = DefaultMainMenuScene;
    [Tooltip("Optional full-screen CanvasGroup used to fade between scenes.")]
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private float fadeDuration = 0.25f;

    private static SceneLoader instance;

    public static bool IsLoading { get; private set; }
    public static string MainMenuScene => instance != null ? instance.mainMenuScene : DefaultMainMenuScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        instance = null;
        IsLoading = false;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
        {
            return;
        }

        // Reset pause state on every scene load
        Time.timeScale = 1f;
        AudioListener.pause = false;
        IsLoading = false;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        SetFade(0f);
    }

    public static void Load(string sceneName)
    {
        int buildIndex = FindBuildIndexByName(sceneName);
        if (buildIndex < 0)
        {
            Debug.LogError($"Scene '{sceneName}' is not in Build Settings.");
            return;
        }

        Load(buildIndex);
    }

    // Load by build index
    public static void Load(int buildIndex)
    {
        if (IsLoading)
        {
            return;
        }
        if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogError($"Build index {buildIndex} is not in Build Settings.");
            return;
        }

        IsLoading = true;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (instance != null && instance.fadeGroup != null)
        {
            instance.StartCoroutine(instance.FadeAndLoad(buildIndex));
        }
        else
        {
            SceneManager.LoadScene(buildIndex);
        }
    }

    public static void ReloadCurrentScene() => Load(SceneManager.GetActiveScene().buildIndex);

    public static void LoadMainMenu() => Load(MainMenuScene);

    // Next scene in build order, main menu after the last one
    public static void LoadNextLevel()
    {
        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next < SceneManager.sceneCountInBuildSettings)
        {
            Load(next);
        }
        else
        {
            LoadMainMenu();
        }
    }

    public static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static int FindBuildIndexByName(string sceneName)
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == sceneName)
            {
                return i;
            }
        }
        return -1;
    }

    // Fade out, load, fade in
    private IEnumerator FadeAndLoad(int buildIndex)
    {
        fadeGroup.blocksRaycasts = true;
        yield return Fade(0f, 1f);

        AsyncOperation op = SceneManager.LoadSceneAsync(buildIndex);
        while (!op.isDone)
            yield return null;

        yield return Fade(1f, 0f);
        fadeGroup.blocksRaycasts = false;
    }

    private IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < fadeDuration; t += Time.unscaledDeltaTime)
        {
            SetFade(Mathf.Lerp(from, to, t / fadeDuration));
            yield return null;
        }
        SetFade(to);
    }

    private void SetFade(float alpha)
    {
        if (fadeGroup == null)
        {
            return;
        }
        fadeGroup.alpha = alpha;
        fadeGroup.blocksRaycasts = alpha > 0.01f;
    }
}
