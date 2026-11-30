using UnityEngine;
using UnityEngine.SceneManagement;

// Shared timer for hazards and platforms (pauses with timeScale)
public static class CycleClock
{
    private static float startTime;

    public static float Time => UnityEngine.Time.time - startTime;

    public static void Restart()
    {
        startTime = UnityEngine.Time.time;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        startTime = 0f;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
        {
            Restart();
        }
    }
}
