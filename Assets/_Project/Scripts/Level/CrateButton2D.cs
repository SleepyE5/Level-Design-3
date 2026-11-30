using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(BoxCollider2D))]
public class CrateButton2D : MonoBehaviour, IResettable
{
    [Tooltip("Maximum distance between a crate collider's bottom and the floor-level sensor base.")]
    [SerializeField, Min(0f)] private float heightTolerance = 0.06f;
    [SerializeField] private SpriteRenderer indicator;
    [SerializeField] private Color releasedColor = new Color(1f, 0.65f, 0.1f, 1f);
    [SerializeField] private Color pressedColor = new Color(0.25f, 1f, 0.3f, 1f);
    [SerializeField] private UnityEvent onPressed;
    [SerializeField] private UnityEvent onReleased;

    public bool IsPressed { get; private set; }

    private readonly List<Collider2D> overlaps = new List<Collider2D>();
    private BoxCollider2D sensor;
    private ContactFilter2D filter;

    private void Awake()
    {
        sensor = GetComponent<BoxCollider2D>();
        filter.NoFilter();
        filter.useTriggers = false;
        UpdateIndicator();
    }

    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnEnable()
    {
        if (CheckpointManager.Instance != null)
        {
            CheckpointManager.Instance.Register(this);
        }
    }

    private void Start()
    {
        if (CheckpointManager.Instance != null)
        {
            CheckpointManager.Instance.Register(this);
        }
    }

    private void FixedUpdate()
    {
        bool pressed = false;
        if (sensor != null && sensor.enabled && sensor.isTrigger)
        {
            overlaps.Clear();
            sensor.Overlap(filter, overlaps);
            Bounds buttonBounds = sensor.bounds;
            foreach (Collider2D candidate in overlaps)
            {
                if (candidate == null || !candidate.enabled || candidate.isTrigger)
                {
                    continue;
                }

                Rigidbody2D body = candidate.attachedRigidbody;
                if (body == null || !body.simulated)
                {
                    continue;
                }
                ParkourCrate2D crate = candidate.GetComponentInParent<ParkourCrate2D>();
                if (crate == null || !crate.isActiveAndEnabled || crate.IsBroken || crate.Mode != CrateMode.Pushable)
                {
                    continue;
                }

                Bounds crateBounds = candidate.bounds;
                float bottomDelta = crateBounds.min.y - buttonBounds.min.y;
                // A press counts only when a crate sits at floor height and overlaps horizontally.
                if (Mathf.Abs(bottomDelta) <= heightTolerance &&
                    crateBounds.max.x > buttonBounds.min.x &&
                    crateBounds.min.x < buttonBounds.max.x)
                {
                    pressed = true;
                    break;
                }
            }
        }

        SetPressed(pressed);
    }

    public void ResetState()
    {
        overlaps.Clear();
        SetPressed(false);
    }

    private void OnDisable()
    {
        overlaps.Clear();
        SetPressed(false);
    }

    private void OnDestroy()
    {
        if (CheckpointManager.Instance != null)
        {
            CheckpointManager.Instance.Unregister(this);
        }
    }

    private void SetPressed(bool pressed)
    {
        if (IsPressed == pressed)
        {
            return;
        }

        IsPressed = pressed;
        UpdateIndicator();
        if (pressed)
        {
            onPressed?.Invoke();
        }
        else
        {
            onReleased?.Invoke();
        }
    }

    private void UpdateIndicator()
    {
        if (indicator != null)
        {
            indicator.color = IsPressed ? pressedColor : releasedColor;
        }
    }
}
