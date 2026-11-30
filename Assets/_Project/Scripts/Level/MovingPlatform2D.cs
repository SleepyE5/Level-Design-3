using UnityEngine;

// Waypoints are offsets from the start position
[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform2D : MonoBehaviour, IResettable, IPlatformVelocity
{
    [Header("Path")]
    [SerializeField] private Vector2[] waypoints = { Vector2.zero, new Vector2(4f, 0f) };
    [Tooltip("Off = ping-pong back and forth. On = jump from the last waypoint back to the first.")]
    [SerializeField] private bool loop;

    [Header("Timing")]
    [Tooltip("Seconds for one full cycle (there and back when ping-ponging).")]
    [SerializeField] private float cycleDuration = 4f;
    [SerializeField, Range(0f, 1f)] private float phaseOffset;
    [SerializeField] private AnimationCurve segmentEasing = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    public Vector2 Velocity { get; private set; }

    private Rigidbody2D rb;
    private Vector2 origin;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        origin = rb.position;
    }

    private void FixedUpdate()
    {
        float t = CycleClock.Time;
        float dt = Time.fixedDeltaTime;
        Vector2 target = Evaluate(t);
        Velocity = (target - Evaluate(t - dt)) / dt;
        rb.MovePosition(target);
    }

    // Position on path at a given time
    public Vector2 Evaluate(float time)
    {
        int count = waypoints != null ? waypoints.Length : 0;
        if (count < 2 || cycleDuration <= 0f)
        {
            return origin + (count == 1 ? waypoints[0] : Vector2.zero);
        }

        float progress = Mathf.Repeat(time / cycleDuration + phaseOffset, 1f);
        int segments = loop ? count : count - 1;

        if (!loop)
        {
            // Fold the second half of the cycle back over the path for the return leg.
            progress *= 2f;
            if (progress > 1f)
            {
                progress = 2f - progress;
            }
        }

        float scaled = progress * segments;
        int index = Mathf.Min(Mathf.FloorToInt(scaled), segments - 1);
        float local = segmentEasing.Evaluate(scaled - index);

        Vector2 from = waypoints[index];
        Vector2 to = waypoints[(index + 1) % count];
        return origin + Vector2.LerpUnclamped(from, to, local);
    }

    public void ResetState()
    {
        Vector2 start = Evaluate(CycleClock.Time);
        rb.position = start;
        transform.position = start;
        Velocity = Vector2.zero;
    }

    private void OnDrawGizmos()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            return;
        }

        Vector2 basePos = Application.isPlaying ? origin : (Vector2)transform.position;
        Gizmos.color = new Color(0.25f, 1f, 0.6f);
        for (int i = 0; i < waypoints.Length; i++)
        {
            Vector2 point = basePos + waypoints[i];
            Gizmos.DrawWireSphere(point, 0.15f);
            if (i + 1 < waypoints.Length)
            {
                Gizmos.DrawLine(point, basePos + waypoints[i + 1]);
            }
            else if (loop && waypoints.Length > 2)
            {
                Gizmos.DrawLine(point, basePos + waypoints[0]);
            }
        }
    }
}
