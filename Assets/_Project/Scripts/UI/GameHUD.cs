using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameHUD : MonoBehaviour
{
    [SerializeField] private PlayerController2D player;

    [Header("Flow Meter")]
    [Tooltip("Image set to Image Type: Filled.")]
    [SerializeField] private Image flowFill;
    [SerializeField] private CanvasGroup flowGroup;
    [SerializeField] private Gradient flowColor = DefaultFlowGradient();
    [SerializeField] private float flowSmoothing = 10f;
    [SerializeField, Range(0f, 1f)] private float idleAlpha = 0.35f;
    [SerializeField, Range(0f, 1f)] private float activeAlpha = 0.9f;

    [Header("Timer")]
    [SerializeField] private TMP_Text timerText;

    [Header("Checkpoint Feedback")]
    [SerializeField] private TMP_Text checkpointText;
    [SerializeField] private CanvasGroup checkpointGroup;
    [SerializeField] private float checkpointHoldTime = 1.2f;
    [SerializeField] private float checkpointFadeTime = 0.4f;

    public float ElapsedTime { get; private set; }

    private bool timerRunning = true;
    private float displayedFlow;
    private float checkpointShownAt = float.NegativeInfinity;
    private int lastTimerCentiseconds = -1;
    private CheckpointManager checkpoints;

    private void Start()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController2D>();
        }

        checkpoints = CheckpointManager.Instance;
        if (checkpoints != null)
        {
            checkpoints.OnCheckpointActivated += HandleCheckpointActivated;
        }

        if (checkpointGroup != null)
        {
            checkpointGroup.alpha = 0f;
        }

        UpdateTimerText();
    }

    private void OnEnable() => LevelExit2D.OnLevelCompleted += HandleLevelCompleted;

    private void OnDisable() => LevelExit2D.OnLevelCompleted -= HandleLevelCompleted;

    private void OnDestroy()
    {
        if (checkpoints != null)
        {
            checkpoints.OnCheckpointActivated -= HandleCheckpointActivated;
        }
    }

    private void Update()
    {
        if (timerRunning)
        {
            ElapsedTime += Time.deltaTime;
        }

        UpdateTimerText();
        UpdateFlowMeter();
        UpdateCheckpointFade();
    }

    private void UpdateTimerText()
    {
        if (timerText == null)
        {
            return;
        }

        timerText.enabled = GameSettings.ShowTimer;

        int centiseconds = Mathf.FloorToInt(ElapsedTime * 100f);
        if (centiseconds == lastTimerCentiseconds)
        {
            return;
        }

        lastTimerCentiseconds = centiseconds;
        int minutes = centiseconds / 6000;
        int seconds = centiseconds / 100 % 60;
        timerText.text = $"{minutes:00}:{seconds:00}.{centiseconds % 100:00}";
    }

    private void UpdateFlowMeter()
    {
        if (player == null)
        {
            return;
        }

        // Use unscaled time so the meter still moves while paused.
        displayedFlow = Mathf.Lerp(displayedFlow, player.CurrentFlow, 1f - Mathf.Exp(-flowSmoothing * Time.unscaledDeltaTime));

        if (flowFill != null)
        {
            flowFill.fillAmount = displayedFlow;
            flowFill.color = flowColor.Evaluate(displayedFlow);
        }
        if (flowGroup != null)
        {
            flowGroup.alpha = GameSettings.ShowFlowMeter ? Mathf.Lerp(idleAlpha, activeAlpha, displayedFlow) : 0f;
        }
    }

    private void UpdateCheckpointFade()
    {
        if (checkpointGroup == null)
        {
            return;
        }

        float age = Time.unscaledTime - checkpointShownAt;
        checkpointGroup.alpha = age < checkpointHoldTime
            ? 1f
            : 1f - Mathf.Clamp01((age - checkpointHoldTime) / checkpointFadeTime);
    }

    private void HandleCheckpointActivated(Checkpoint2D checkpoint)
    {
        if (checkpointText != null)
        {
            checkpointText.text = checkpoint.DisplayName;
        }
        checkpointShownAt = Time.unscaledTime;
    }

    private void HandleLevelCompleted() => timerRunning = false;

    private static Gradient DefaultFlowGradient()
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.45f, 0.5f, 0.55f), 0f),
                new GradientColorKey(new Color(0.18f, 0.6f, 1f), 0.5f),
                new GradientColorKey(new Color(0.24f, 1f, 0.69f), 1f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return gradient;
    }
}
