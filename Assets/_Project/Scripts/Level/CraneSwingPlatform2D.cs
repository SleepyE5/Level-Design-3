using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class CraneSwingPlatform2D : MonoBehaviour, IResettable, IPlatformVelocity
{
    [Header("Swing")]
    [Tooltip("Distance from the platform's resting position to the crane pivot.")]
    [SerializeField, Min(0.1f)] private float ropeLength = 5f;
    [SerializeField, Range(0f, 80f)] private float swingAngle = 30f;
    [Tooltip("Seconds for a complete swing to both sides and back.")]
    [SerializeField, Min(0.1f)] private float cycleDuration = 4f;
    [SerializeField, Range(0f, 1f)] private float phaseOffset;

    [Header("Cable")]
    [Tooltip("Visual only; the top is fixed at the crane pivot.")]
    [SerializeField] private SpriteRenderer cable;
    [SerializeField, Min(0.01f)] private float cableWidth = 0.1f;
    [Tooltip("Cable attachment point relative to the platform.")]
    [SerializeField] private Vector2 cableAttachment = new Vector2(0f, 0.25f);
    [SerializeField] private SpriteRenderer pivotMarker;

    public Vector2 Velocity { get; private set; }
    public float RopeLength => Mathf.Max(0.1f, ropeLength);
    public Vector2 PivotPosition => (Application.isPlaying ? restPosition : (Vector2)transform.position) + Vector2.up * RopeLength;

    private Rigidbody2D rb;
    private Vector2 restPosition;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        restPosition = rb.position;
    }

    private void Start()
    {
        Vector2 start = Evaluate(CycleClock.Time);
        rb.position = start;
        transform.position = start;
        UpdateCable();
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector2 target = Evaluate(CycleClock.Time + dt);
        Velocity = (target - rb.position) / dt;
        rb.MovePosition(target);
    }

    public Vector2 Evaluate(float time)
    {
        float phase = time / Mathf.Max(0.1f, cycleDuration) + phaseOffset;
        float angle = Mathf.Sin(phase * 2f * Mathf.PI) * swingAngle * Mathf.Deg2Rad;
        return PivotPosition + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * RopeLength;
    }

    public void ResetState()
    {
        Vector2 start = Evaluate(CycleClock.Time);
        rb.position = start;
        transform.position = start;
        Velocity = Vector2.zero;
        UpdateCable();
    }

    private void LateUpdate() => UpdateCable();

    private void UpdateCable()
    {
        if (pivotMarker != null)
        {
            pivotMarker.transform.position = PivotPosition;
        }

        if (cable == null)
        {
            return;
        }

        Vector2 attachment = transform.TransformPoint(cableAttachment);
        Vector2 delta = PivotPosition - attachment;
        cable.transform.position = attachment + delta * 0.5f;
        cable.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90f);
        cable.size = new Vector2(cableWidth, delta.magnitude);
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 rest = Application.isPlaying ? restPosition : (Vector2)transform.position;
        float length = RopeLength;
        Vector2 pivot = rest + Vector2.up * length;
        Gizmos.color = new Color(1f, 0.75f, 0.2f);
        Gizmos.DrawWireSphere(pivot, 0.15f);
        Vector2 previous = pivot + new Vector2(-Mathf.Sin(swingAngle * Mathf.Deg2Rad), -Mathf.Cos(swingAngle * Mathf.Deg2Rad)) * length;
        Gizmos.DrawLine(pivot, previous);
        for (int i = 1; i <= 24; i++)
        {
            float angle = Mathf.Lerp(-swingAngle, swingAngle, i / 24f) * Mathf.Deg2Rad;
            Vector2 point = pivot + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * length;
            Gizmos.DrawLine(previous, point);
            previous = point;
        }
        Gizmos.DrawLine(pivot, previous);
    }
}
