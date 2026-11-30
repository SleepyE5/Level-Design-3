using System;
using System.Collections.Generic;
using UnityEngine;

// Hold the swing key near a vine anchor to swing, let go to fling off
[RequireComponent(typeof(PlayerController2D))]
public class VineSwing2D : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private KeyCode swingKey = KeyCode.E;
    [SerializeField] private KeyCode swingButton = KeyCode.JoystickButton5;
    [SerializeField] private float grabBufferTime = 0.15f;

    [Header("Swing")]
    [SerializeField] private float minLength = 1.5f;
    [SerializeField] private float maxLength = 6f;
    [SerializeField] private float pumpAcceleration = 14f;
    [SerializeField] private float maxSwingSpeed = 16f;
    [SerializeField] private float releaseBoost = 1.15f;
    [SerializeField] private float releaseLift = 3f;
    [SerializeField] private Vector2 handOffset = new Vector2(0f, 0.8f);

    [Header("Vine Collision")]
    [Tooltip("Solid layers the vine wraps around.")]
    [SerializeField] private LayerMask obstacleLayers = (1 << 6) | (1 << 7);
    [SerializeField, Min(0.01f)] private float cornerClearance = 0.05f;

    [Header("Vine Visual")]
    [SerializeField] private SpriteRenderer vineRenderer;
    [SerializeField] private float vineWidth = 0.12f;

    public event Action<bool> OnSwingStateChanged;

    public bool IsSwinging => anchor != null;

    private PlayerController2D player;
    private Rigidbody2D rb;
    private DistanceJoint2D joint;
    private VineAnchor2D anchor;
    private float lastPressTime = float.NegativeInfinity;
    private bool held;
    private float ropeLength;
    private readonly List<WrapPoint> wrapPoints = new List<WrapPoint>();
    private readonly List<Collider2D> obstacles = new List<Collider2D>();
    private readonly List<RaycastHit2D> rayHits = new List<RaycastHit2D>();
    private readonly List<WrapPoint> candidates = new List<WrapPoint>();
    private readonly List<SpriteRenderer> vineSegments = new List<SpriteRenderer>();

    private struct WrapPoint
    {
        public Collider2D collider;
        public Vector2 localPosition;

        public Vector2 Position => collider.transform.TransformPoint(localPosition);
    }

    private void Awake()
    {
        player = GetComponent<PlayerController2D>();
        rb = GetComponent<Rigidbody2D>();

        joint = gameObject.AddComponent<DistanceJoint2D>();
        joint.enabled = false;
        joint.autoConfigureDistance = false;
        joint.autoConfigureConnectedAnchor = false;
        joint.maxDistanceOnly = true;
        joint.enableCollision = true;

        if (vineRenderer != null)
        {
            vineRenderer.enabled = false;
        }
    }

    private void OnEnable() => player.OnRespawned += HandleRespawned;

    private void OnDisable()
    {
        player.OnRespawned -= HandleRespawned;
        Release(false);
    }

    private void HandleRespawned() => Release(false);

    private void Update()
    {
        bool unlocked = player.Profile != null && player.Profile.AllowVineSwing;
        if (!unlocked || !player.InputEnabled || Time.timeScale <= 0f)
        {
            held = false;
            if (IsSwinging && !unlocked)
            {
                Release(false);
            }
            return;
        }

        KeyCode swing = GameSettings.GetKey(BindableAction.Swing, swingKey);
        held = Input.GetKey(swing) || Input.GetKey(swingButton);
        if (Input.GetKeyDown(swing) || Input.GetKeyDown(swingButton))
        {
            lastPressTime = Time.time;
        }

        if (IsSwinging && !held)
        {
            Release(true);
        }
    }

    private void FixedUpdate()
    {
        if (player.IsSwinging && anchor == null)
        {
            Release(false);
            return;
        }

        if (!IsSwinging)
        {
            if (held && Time.time - lastPressTime <= grabBufferTime && !player.IsGrounded)
            {
                TryGrab();
            }
            return;
        }

        if (player.IsGrounded)
        {
            Release(false);
            return;
        }

        if (!UpdateRopePath())
        {
            Release(false);
            return;
        }

        Pump(Time.fixedDeltaTime);
    }

    private Vector2 HandPosition => rb.position + handOffset;

    private void TryGrab()
    {
        VineAnchor2D best = null;
        float bestDistance = float.MaxValue;
        Vector2 hand = HandPosition;

        foreach (VineAnchor2D candidate in VineAnchor2D.Active)
        {
            if (candidate.Position.y <= hand.y)
            {
                continue;
            }
            float distance = Vector2.Distance(hand, candidate.Position);
            if (distance <= Mathf.Min(candidate.Range, maxLength) && distance < bestDistance
                && SegmentClear(candidate.Position, hand))
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        if (best == null)
        {
            return;
        }

        anchor = best;
        lastPressTime = float.NegativeInfinity;
        joint.anchor = handOffset;
        joint.connectedBody = null;
        joint.connectedAnchor = anchor.Position;
        ropeLength = Mathf.Clamp(bestDistance, minLength, maxLength);
        wrapPoints.Clear();
        joint.distance = ropeLength;
        joint.enabled = true;

        player.SetSwinging(true);
        anchor.NotifyGrabbed();
        OnSwingStateChanged?.Invoke(true);
    }

    // Push along the swing to build speed
    private void Pump(float dt)
    {
        Vector2 toAnchor = CurrentPivot - HandPosition;
        Vector2 tangent = new Vector2(toAnchor.y, -toAnchor.x).normalized;

        float input = player.MoveInput.x;
        if (Mathf.Abs(input) > 0.25f)
        {
            rb.linearVelocity += tangent * (Mathf.Sign(input) * pumpAcceleration * dt);
        }

        if (rb.linearVelocity.magnitude > maxSwingSpeed)
        {
            rb.linearVelocity = rb.linearVelocity.normalized * maxSwingSpeed;
        }
    }

    private void Release(bool fling)
    {
        if (!player.IsSwinging && anchor == null)
        {
            return;
        }

        joint.enabled = false;
        anchor = null;
        wrapPoints.Clear();
        if (vineRenderer != null)
        {
            vineRenderer.enabled = false;
        }
        foreach (SpriteRenderer segment in vineSegments)
            segment.enabled = false;

        if (fling)
        {
            Vector2 v = rb.linearVelocity * releaseBoost;
            v.y += releaseLift;
            rb.linearVelocity = v;
        }

        player.SetSwinging(false);
        OnSwingStateChanged?.Invoke(false);
    }

    private Vector2 CurrentPivot => wrapPoints.Count > 0 ? wrapPoints[wrapPoints.Count - 1].Position : anchor.Position;

    private bool SegmentClear(Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        if (delta.sqrMagnitude < 0.000001f)
        {
            return true;
        }

        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(obstacleLayers);
        Physics2D.Raycast(from, delta.normalized, filter, rayHits, delta.magnitude);
        foreach (RaycastHit2D hit in rayHits)
        {
            if (hit.collider != null && hit.collider.attachedRigidbody != rb)
            {
                return false;
            }
        }
        return true;
    }

    private bool UpdateRopePath()
    {
        for (int i = 0; i < wrapPoints.Count; i++)
        {
            if (wrapPoints[i].collider == null || !wrapPoints[i].collider.isActiveAndEnabled)
            {
                wrapPoints.RemoveRange(i, wrapPoints.Count - i);
                break;
            }
        }

        Vector2 previous = anchor.Position;
        for (int i = 0; i < wrapPoints.Count; i++)
        {
            if (!SegmentClear(previous, wrapPoints[i].Position))
            {
                wrapPoints.RemoveRange(i, wrapPoints.Count - i);
                break;
            }
            previous = wrapPoints[i].Position;
        }

        while (wrapPoints.Count > 0)
        {
            Vector2 beforeLast = wrapPoints.Count > 1 ? wrapPoints[wrapPoints.Count - 2].Position : anchor.Position;
            if (!SegmentClear(beforeLast, HandPosition))
            {
                break;
            }
            wrapPoints.RemoveAt(wrapPoints.Count - 1);
        }

        Vector2 pivot = CurrentPivot;
        if (!SegmentClear(pivot, HandPosition) && !AddRouteAroundObstacles(pivot, HandPosition))
        {
            return false;
        }

        float usedLength = 0f;
        previous = anchor.Position;
        foreach (WrapPoint point in wrapPoints)
        {
            usedLength += Vector2.Distance(previous, point.Position);
            previous = point.Position;
        }

        float remaining = ropeLength - usedLength;
        if (remaining <= 0.05f)
        {
            return false;
        }

        joint.connectedAnchor = previous;
        joint.distance = remaining;
        return true;
    }

    private bool AddRouteAroundObstacles(Vector2 start, Vector2 end)
    {
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(obstacleLayers);
        Physics2D.OverlapCircle(anchor.Position, ropeLength + cornerClearance * 2f, filter, obstacles);
        candidates.Clear();
        foreach (Collider2D obstacle in obstacles)
        {
            if (obstacle.attachedRigidbody == rb)
            {
                continue;
            }
            AddObstacleCorners(obstacle);
        }

        int count = candidates.Count + 2;
        float[] distance = new float[count];
        int[] previous = new int[count];
        bool[] visited = new bool[count];
        for (int i = 0; i < count; i++)
        {
            distance[i] = float.PositiveInfinity;
            previous[i] = -1;
        }
        distance[0] = 0f;

        for (int step = 0; step < count; step++)
        {
            int current = -1;
            for (int i = 0; i < count; i++)
                if (!visited[i] && (current < 0 || distance[i] < distance[current]))
                {
                    current = i;
                }
            if (current < 0 || float.IsPositiveInfinity(distance[current]))
            {
                return false;
            }
            if (current == 1)
            {
                break;
            }

            visited[current] = true;
            Vector2 from = RoutePosition(current, start, end);
            for (int next = 1; next < count; next++)
            {
                if (visited[next] || next == current)
                {
                    continue;
                }
                Vector2 to = RoutePosition(next, start, end);
                float nextDistance = distance[current] + Vector2.Distance(from, to);
                if (nextDistance < distance[next] && SegmentClear(from, to))
                {
                    distance[next] = nextDistance;
                    previous[next] = current;
                }
            }
        }

        if (previous[1] < 0)
        {
            return false;
        }
        // Route around visible corners along the shortest clear path.
        List<WrapPoint> route = new List<WrapPoint>();
        for (int index = previous[1]; index > 1; index = previous[index])
            route.Add(candidates[index - 2]);
        route.Reverse();
        wrapPoints.AddRange(route);
        return true;
    }

    private Vector2 RoutePosition(int index, Vector2 start, Vector2 end)
    {
        return index == 0 ? start : index == 1 ? end : candidates[index - 2].Position;
    }

    private void AddObstacleCorners(Collider2D obstacle)
    {
        if (obstacle is BoxCollider2D box)
        {
            Vector2 half = box.size * 0.5f;
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                {
                    Vector2 corner = box.offset + new Vector2(half.x * x, half.y * y);
                    Vector2 world = box.transform.TransformPoint(corner);
                    Vector2 outward = ((Vector2)box.transform.TransformPoint(box.offset + new Vector2(x, y)) -
                        (Vector2)box.transform.TransformPoint(box.offset)).normalized;
                    AddCandidate(obstacle, world + outward * cornerClearance);
                }
            return;
        }

        // A bounding rectangle keeps the rope outside other collider shapes.
        Bounds bounds = obstacle.bounds;
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                AddCandidate(obstacle, (Vector2)bounds.center + new Vector2(
                    x * (bounds.extents.x + cornerClearance), y * (bounds.extents.y + cornerClearance)));
    }

    private void AddCandidate(Collider2D obstacle, Vector2 world)
    {
        candidates.Add(new WrapPoint { collider = obstacle, localPosition = obstacle.transform.InverseTransformPoint(world) });
    }

    private void LateUpdate()
    {
        if (vineRenderer == null)
        {
            return;
        }

        foreach (SpriteRenderer segment in vineSegments)
            segment.enabled = false;
        vineRenderer.enabled = false;
        if (!IsSwinging)
        {
            return;
        }

        Vector2 from = anchor.Position;
        for (int i = 0; i <= wrapPoints.Count; i++)
        {
            Vector2 to = i < wrapPoints.Count ? wrapPoints[i].Position : (Vector2)transform.position + handOffset;
            SpriteRenderer segment = GetVineSegment(i);
            Vector2 delta = to - from;
            segment.enabled = true;
            segment.transform.position = from + delta * 0.5f;
            segment.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90f);
            segment.size = new Vector2(vineWidth, delta.magnitude);
            from = to;
        }
    }

    private SpriteRenderer GetVineSegment(int index)
    {
        if (index == 0)
        {
            return vineRenderer;
        }
        while (vineSegments.Count < index)
        {
            SpriteRenderer segment = Instantiate(vineRenderer, vineRenderer.transform.parent);
            segment.name = "VineSegment";
            vineSegments.Add(segment);
        }
        return vineSegments[index - 1];
    }
}
