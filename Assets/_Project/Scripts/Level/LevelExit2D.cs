using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider2D))]
public class LevelExit2D : MonoBehaviour
{
    public static event Action OnLevelCompleted;

    [Tooltip("Leave empty to load the next scene in Build Settings.")]
    [SerializeField] private string nextSceneOverride;
    [Tooltip("Tick on Level3_Finale so it always returns to the main menu.")]
    [SerializeField] private bool isFinalLevel;
    [SerializeField] private float loadDelay = 0.75f;
    [SerializeField] private bool freezePlayer = true;
    [SerializeField] private AudioClip completeSound;
    [SerializeField] private UnityEvent onLevelComplete;

    private bool triggered;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered || other.attachedRigidbody == null || !other.attachedRigidbody.TryGetComponent(out PlayerController2D player))
        {
            return;
        }

        triggered = true;
        if (freezePlayer)
        {
            player.InputEnabled = false;
        }

        AudioManager.PlaySfx(completeSound);
        OnLevelCompleted?.Invoke();
        onLevelComplete?.Invoke();
        StartCoroutine(LoadNextAfterDelay());
    }

    private IEnumerator LoadNextAfterDelay()
    {
        yield return new WaitForSecondsRealtime(loadDelay);

        if (isFinalLevel)
        {
            SceneLoader.LoadMainMenu();
        }
        else if (!string.IsNullOrEmpty(nextSceneOverride))
        {
            SceneLoader.Load(nextSceneOverride);
        }
        else
        {
            SceneLoader.LoadNextLevel();
        }
    }
}
