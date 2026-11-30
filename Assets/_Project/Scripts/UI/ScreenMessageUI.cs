using System.Collections;
using TMPro;
using UnityEngine;

public class ScreenMessageUI : MonoBehaviour
{
    public static ScreenMessageUI Instance { get; private set; }

    [Header("Message")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private CanvasGroup messageGroup;
    [SerializeField] private float defaultDuration = 3f;
    [SerializeField] private float fadeTime = 0.25f;

    [Header("Prompt")]
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private CanvasGroup promptGroup;

    private Coroutine messageRoutine;
    private Object promptOwner;

    private void Awake()
    {
        Instance = this;
        if (messageGroup != null)
        {
            messageGroup.alpha = 0f;
        }
        if (promptGroup != null)
        {
            promptGroup.alpha = 0f;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public static void ShowMessage(string text, float duration = -1f)
    {
        if (Instance != null)
        {
            Instance.Show(new[] { text }, duration);
        }
        else
        {
            Debug.LogWarning("No ScreenMessageUI in the scene for: " + text);
        }
    }

    public void Show(string[] lines, float secondsPerLine = -1f)
    {
        if (lines == null || lines.Length == 0 || messageText == null)
        {
            return;
        }
        if (messageRoutine != null)
        {
            StopCoroutine(messageRoutine);
        }
        messageRoutine = StartCoroutine(PlayLines(lines, secondsPerLine > 0f ? secondsPerLine : defaultDuration));
    }

    public void HideMessage()
    {
        if (messageRoutine != null)
        {
            StopCoroutine(messageRoutine);
        }
        messageRoutine = StartCoroutine(Fade(messageGroup, 0f));
    }

    // The owner stops one trigger hiding another trigger's prompt
    public void ShowPrompt(string text, Object owner)
    {
        if (promptText == null)
        {
            return;
        }
        promptOwner = owner;
        promptText.text = text;
        if (promptGroup != null)
        {
            promptGroup.alpha = 1f;
        }
    }

    public void HidePrompt(Object owner)
    {
        if (owner != promptOwner)
        {
            return;
        }
        promptOwner = null;
        if (promptGroup != null)
        {
            promptGroup.alpha = 0f;
        }
    }

    private IEnumerator PlayLines(string[] lines, float secondsPerLine)
    {
        foreach (string line in lines)
        {
            if (messageGroup != null && messageGroup.alpha > 0f)
            {
                yield return Fade(messageGroup, 0f);
            }
            messageText.text = line;
            yield return Fade(messageGroup, 1f);
            yield return new WaitForSeconds(secondsPerLine);
        }
        yield return Fade(messageGroup, 0f);
        messageRoutine = null;
    }

    private IEnumerator Fade(CanvasGroup group, float target)
    {
        if (group == null)
        {
            yield break;
        }
        while (!Mathf.Approximately(group.alpha, target))
        {
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.deltaTime / Mathf.Max(0.01f, fadeTime));
            yield return null;
        }
    }
}
