using UnityEngine;
using UnityEngine.Events;

// Plays a note when the player lands on it
[RequireComponent(typeof(Collider2D))]
public class BeatPlatform2D : MonoBehaviour
{
    [Header("Sound")]
    [Tooltip("Step in the conductor's scale. 0 = root, 5 = root an octave up with the default scale.")]
    [SerializeField] private int note;
    [Tooltip("Optional clip to play instead of the conductor's note.")]
    [SerializeField] private AudioClip clipOverride;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [SerializeField] private float retriggerCooldown = 0.15f;

    [Header("Pulse")]
    [Tooltip("Child that squashes on each beat. Keep colliders off it.")]
    [SerializeField] private Transform pulseTarget;
    [SerializeField] private Vector2 pulseScale = new Vector2(1.06f, 0.85f);
    [SerializeField] private float pulseReturnSpeed = 12f;

    [SerializeField] private PlayerController2D player;
    [SerializeField] private UnityEvent onBeat;

    private Collider2D col;
    private Bloomable2D bloomable;
    private Vector3 baseScale = Vector3.one;
    private float lastBeatTime = float.NegativeInfinity;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        bloomable = GetComponent<Bloomable2D>();
        if (pulseTarget != null)
        {
            baseScale = pulseTarget.localScale;
        }
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController2D>();
        }
    }

    private void OnEnable()
    {
        if (player != null)
        {
            player.OnLanded += HandleLanded;
        }
    }

    private void OnDisable()
    {
        if (player != null)
        {
            player.OnLanded -= HandleLanded;
        }
    }

    private void HandleLanded()
    {
        if (player.GroundCollider == col)
        {
            PlayBeat();
        }
    }

    public void PlayBeat()
    {
        if (Time.time - lastBeatTime < retriggerCooldown)
        {
            return;
        }

        lastBeatTime = Time.time;
        SymphonyConductor.Instance.PlayNote(note, clipOverride, volume);

        if (pulseTarget != null)
        {
            pulseTarget.localScale = new Vector3(baseScale.x * pulseScale.x, baseScale.y * pulseScale.y, baseScale.z);
        }
        if (bloomable != null)
        {
            bloomable.Bloom();
        }

        onBeat?.Invoke();
    }

    private void LateUpdate()
    {
        if (pulseTarget != null)
        {
            pulseTarget.localScale = Vector3.Lerp(pulseTarget.localScale, baseScale, 1f - Mathf.Exp(-pulseReturnSpeed * Time.deltaTime));
        }
    }
}
