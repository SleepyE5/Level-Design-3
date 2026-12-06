using UnityEngine;
using UnityEngine.Events;

// Rises while the player rides it and sinks back when they leave
[RequireComponent(typeof(Rigidbody2D))]
public class Lift2D : MonoBehaviour, IResettable, IPlatformVelocity
{
    [Header("Travel")]
    [Tooltip("Offset from the start position to the top stop.")]
    [SerializeField] private Vector2 travel = new Vector2(0f, 6f);
    [SerializeField] private float riseSpeed = 3f;
    [SerializeField] private float returnSpeed = 2f;
    [SerializeField] private AnimationCurve speedEasing = AnimationCurve.EaseInOut(0f, 0.3f, 1f, 1f);
    [SerializeField, Range(0.01f, 1f)] private float minSpeedScale = 0.2f;

    [Header("Riding")]
    [Tooltip("Seconds standing on it before it starts to rise.")]
    [SerializeField] private float startDelay = 0.2f;
    [Tooltip("Seconds after the player leaves before it heads back down.")]
    [SerializeField] private float returnDelay = 1f;

    [Header("Automatic")]
    [Tooltip("On: rises and falls by itself like a broken elevator, ignoring the player.")]
    [SerializeField] private bool automatic;
    [SerializeField] private float automaticPause = 1f;

    [SerializeField] private PlayerController2D player;
    [SerializeField] private UnityEvent onReachedTop;
    [SerializeField] private UnityEvent onReachedBottom;

    public Vector2 Velocity { get; private set; }

    private Rigidbody2D rb;
    private Vector2 origin;
    private float progress;
    private float rideStartTime = -1f;
    private float lastRideTime = float.NegativeInfinity;
    private int autoDirection = 1;
    private float pauseUntil;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        origin = rb.position;

        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController2D>();
        }
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        int direction = automatic ? AutomaticDirection() : RiderDirection();

        float distance = travel.magnitude;
        float before = progress;
        if (direction != 0 && distance > 0f)
        {
            // Keep a floor under the easing so a curve that starts at 0 can't leave the lift stuck
            float ease = Mathf.Max(minSpeedScale, speedEasing.Evaluate(direction > 0 ? progress : 1f - progress));
            float speed = (direction > 0 ? riseSpeed : returnSpeed) * ease;
            progress = Mathf.Clamp01(progress + direction * speed * dt / distance);
        }

        Vector2 target = origin + travel * progress;
        Velocity = (target - rb.position) / dt;
        rb.MovePosition(target);

        if (before < 1f && progress >= 1f)
        {
            ReachedEnd(true);
        }
        else if (before > 0f && progress <= 0f)
        {
            ReachedEnd(false);
        }
    }

    private int RiderDirection()
    {
        bool riding = player != null && player.GroundCollider != null && player.GroundCollider.attachedRigidbody == rb;
        if (riding)
        {
            lastRideTime = Time.time;
            if (rideStartTime < 0f)
            {
                rideStartTime = Time.time;
            }
            return Time.time - rideStartTime >= startDelay ? 1 : 0;
        }

        rideStartTime = -1f;
        return Time.time - lastRideTime >= returnDelay ? -1 : 0;
    }

    private int AutomaticDirection() => Time.time < pauseUntil ? 0 : autoDirection;

    private void ReachedEnd(bool top)
    {
        if (automatic)
        {
            autoDirection = top ? -1 : 1;
            pauseUntil = Time.time + automaticPause;
        }

        if (top)
        {
            onReachedTop?.Invoke();
        }
        else
        {
            onReachedBottom?.Invoke();
        }
    }

    public void ResetState()
    {
        progress = 0f;
        autoDirection = 1;
        pauseUntil = 0f;
        rideStartTime = -1f;
        lastRideTime = float.NegativeInfinity;
        Velocity = Vector2.zero;
        rb.position = origin;
        transform.position = origin;
    }

    private void OnDrawGizmos()
    {
        Vector2 basePos = Application.isPlaying ? origin : (Vector2)transform.position;
        Gizmos.color = new Color(1f, 0.85f, 0.3f);
        Gizmos.DrawLine(basePos, basePos + travel);
        Gizmos.DrawWireCube(basePos + travel, new Vector3(0.4f, 0.4f, 0f));
    }
}
