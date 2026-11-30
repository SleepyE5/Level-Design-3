using UnityEngine;
using UnityEngine.Events;

// On/off hazard synced to CycleClock
public class TimedHazard2D : MonoBehaviour
{
    [Header("Cycle")]
    [SerializeField] private float cycleDuration = 2f;
    [Tooltip("Portion of the cycle the hazard is dangerous.")]
    [SerializeField, Range(0f, 1f)] private float activeFraction = 0.5f;
    [SerializeField, Range(0f, 1f)] private float phaseOffset;
    [Tooltip("Seconds before turning on that the warning visual shows.")]
    [SerializeField] private float warningTime = 0.35f;

    [Header("References")]
    [Tooltip("Trigger collider that kills while active. Defaults to the collider on this object.")]
    [SerializeField] private Collider2D hazardCollider;
    [SerializeField] private GameObject activeVisual;
    [SerializeField] private GameObject warningVisual;
    [SerializeField] private GameObject inactiveVisual;

    [Header("Events")]
    [SerializeField] private UnityEvent onActivated;
    [SerializeField] private UnityEvent onDeactivated;

    public bool IsActive { get; private set; }

    private bool initialized;

    private void Awake()
    {
        if (hazardCollider == null)
        {
            hazardCollider = GetComponent<Collider2D>();
        }
    }

    private void Update()
    {
        float progress = Mathf.Repeat(CycleClock.Time / Mathf.Max(0.01f, cycleDuration) + phaseOffset, 1f);
        bool active = progress < activeFraction;
        // Start the warning in the cycle's final warning window.
        bool warning = !active && progress >= 1f - warningTime / Mathf.Max(0.01f, cycleDuration);

        if (active != IsActive || !initialized)
        {
            SetActive(active);
        }

        if (warningVisual != null && warningVisual.activeSelf != warning)
        {
            warningVisual.SetActive(warning);
        }
    }

    private void SetActive(bool active)
    {
        IsActive = active;
        initialized = true;

        if (hazardCollider != null)
        {
            hazardCollider.enabled = active;
        }
        if (activeVisual != null)
        {
            activeVisual.SetActive(active);
        }
        if (inactiveVisual != null)
        {
            inactiveVisual.SetActive(!active);
        }

        if (active)
        {
            onActivated?.Invoke();
        }
        else
        {
            onDeactivated?.Invoke();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsActive)
        {
            KillZone2D.TryKill(other);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (IsActive)
        {
            KillZone2D.TryKill(collision.collider);
        }
    }
}
