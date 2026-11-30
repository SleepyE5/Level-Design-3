using UnityEngine;
using UnityEngine.Events;

// Steps to its next waypoint when the player jumps or a beat plays
[RequireComponent(typeof(Rigidbody2D))]
public class ShiftingPlatform2D : MonoBehaviour, IResettable, IPlatformVelocity
{
    private enum ShiftTrigger { PlayerJump, Beat, Both }

    [Header("Path")]
    [Tooltip("Offsets from the start position.")]
    [SerializeField] private Vector2[] waypoints = { Vector2.zero, new Vector2(0f, 2f) };
    [Tooltip("Off = ping-pong back and forth. On = jump from the last waypoint back to the first.")]
    [SerializeField] private bool loop;

    [Header("Shift")]
    [SerializeField] private ShiftTrigger shiftOn = ShiftTrigger.PlayerJump;
    [SerializeField] private float shiftDuration = 0.35f;
    [SerializeField] private AnimationCurve shiftEasing = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Tooltip("Jumps or beats ignored between shifts. 0 = shift every time.")]
    [SerializeField] private int skipCount;
    [SerializeField] private PlayerController2D player;
    [SerializeField] private UnityEvent onShift;

    public Vector2 Velocity { get; private set; }

    private Rigidbody2D rb;
    private Vector2 origin;
    private Vector2 shiftFrom;
    private Vector2 shiftTo;
    private float shiftStartTime;
    private bool shifting;
    private int index;
    private int direction = 1;
    private int skipped;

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

    private void OnEnable()
    {
        if (player != null && shiftOn != ShiftTrigger.Beat)
        {
            player.OnJumped += HandleJumped;
        }
        if (shiftOn != ShiftTrigger.PlayerJump)
        {
            SymphonyConductor.OnBeat += HandleBeat;
        }
    }

    private void OnDisable()
    {
        if (player != null)
        {
            player.OnJumped -= HandleJumped;
        }
        SymphonyConductor.OnBeat -= HandleBeat;
    }

    private void HandleJumped() => RequestShift();

    private void HandleBeat(int note) => RequestShift();

    private void RequestShift()
    {
        if (skipped < skipCount)
        {
            skipped++;
            return;
        }
        skipped = 0;
        Shift();
    }

    public void Shift()
    {
        if (waypoints == null || waypoints.Length < 2)
        {
            return;
        }

        index = NextIndex();
        shiftFrom = rb.position;
        shiftTo = origin + waypoints[index];
        shiftStartTime = Time.time;
        shifting = true;
        onShift?.Invoke();
    }

    private int NextIndex()
    {
        if (loop)
        {
            return (index + 1) % waypoints.Length;
        }

        int next = index + direction;
        if (next < 0 || next >= waypoints.Length)
        {
            direction = -direction;
            next = index + direction;
        }
        return next;
    }

    private void FixedUpdate()
    {
        if (!shifting)
        {
            Velocity = Vector2.zero;
            return;
        }

        float t = shiftDuration > 0f ? Mathf.Clamp01((Time.time - shiftStartTime) / shiftDuration) : 1f;
        Vector2 target = Vector2.LerpUnclamped(shiftFrom, shiftTo, shiftEasing.Evaluate(t));
        Velocity = (target - rb.position) / Time.fixedDeltaTime;
        rb.MovePosition(target);

        if (t >= 1f)
        {
            shifting = false;
        }
    }

    public void ResetState()
    {
        index = 0;
        direction = 1;
        skipped = 0;
        shifting = false;
        Velocity = Vector2.zero;

        Vector2 start = origin + (waypoints != null && waypoints.Length > 0 ? waypoints[0] : Vector2.zero);
        rb.position = start;
        transform.position = start;
    }

    private void OnDrawGizmos()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            return;
        }

        Vector2 basePos = Application.isPlaying ? origin : (Vector2)transform.position;
        Gizmos.color = new Color(1f, 0.75f, 0.2f);
        for (int i = 0; i < waypoints.Length; i++)
        {
            Vector2 point = basePos + waypoints[i];
            Gizmos.DrawWireCube(point, new Vector3(0.3f, 0.3f, 0f));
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
