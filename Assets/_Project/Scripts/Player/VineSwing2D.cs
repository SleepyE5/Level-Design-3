using System;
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
            vineRenderer.enabled = false;
    }

    private void OnEnable() => player.OnRespawned += HandleRespawned;

    private void OnDisable() => player.OnRespawned -= HandleRespawned;

    private void HandleRespawned() => Release(false);

    private void Update()
    {
        bool unlocked = player.Profile != null && player.Profile.AllowVineSwing;
        if (!unlocked || !player.InputEnabled || Time.timeScale <= 0f)
        {
            held = false;
            if (IsSwinging && !unlocked)
                Release(false);
            return;
        }

        KeyCode swing = GameSettings.GetKey(BindableAction.Swing, swingKey);
        held = Input.GetKey(swing) || Input.GetKey(swingButton);
        if (Input.GetKeyDown(swing) || Input.GetKeyDown(swingButton))
            lastPressTime = Time.time;

        if (IsSwinging && !held)
            Release(true);
    }

    private void FixedUpdate()
    {
        if (!IsSwinging)
        {
            if (held && Time.time - lastPressTime <= grabBufferTime && !player.IsGrounded)
                TryGrab();
            return;
        }

        if (player.IsGrounded)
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
                continue;
            float distance = Vector2.Distance(hand, candidate.Position);
            if (distance <= Mathf.Min(candidate.Range, maxLength) && distance < bestDistance)
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        if (best == null)
            return;

        anchor = best;
        lastPressTime = float.NegativeInfinity;
        joint.anchor = handOffset;
        joint.connectedBody = null;
        joint.connectedAnchor = anchor.Position;
        joint.distance = Mathf.Clamp(bestDistance, minLength, maxLength);
        joint.enabled = true;

        player.SetSwinging(true);
        anchor.NotifyGrabbed();
        OnSwingStateChanged?.Invoke(true);
    }

    // Push along the swing to build speed
    private void Pump(float dt)
    {
        Vector2 toAnchor = anchor.Position - HandPosition;
        Vector2 tangent = new Vector2(toAnchor.y, -toAnchor.x).normalized;

        float input = player.MoveInput.x;
        if (Mathf.Abs(input) > 0.25f)
            rb.linearVelocity += tangent * (Mathf.Sign(input) * pumpAcceleration * dt);

        if (rb.linearVelocity.magnitude > maxSwingSpeed)
            rb.linearVelocity = rb.linearVelocity.normalized * maxSwingSpeed;
    }

    private void Release(bool fling)
    {
        if (!IsSwinging)
            return;

        joint.enabled = false;
        anchor = null;

        if (fling)
        {
            Vector2 v = rb.linearVelocity * releaseBoost;
            v.y += releaseLift;
            rb.linearVelocity = v;
        }

        player.SetSwinging(false);
        OnSwingStateChanged?.Invoke(false);
    }

    private void LateUpdate()
    {
        if (vineRenderer == null)
            return;

        vineRenderer.enabled = IsSwinging;
        if (!IsSwinging)
            return;

        Vector2 hand = (Vector2)transform.position + handOffset;
        Vector2 delta = anchor.Position - hand;
        Transform vine = vineRenderer.transform;
        vine.position = hand + delta * 0.5f;
        vine.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90f);
        vineRenderer.size = new Vector2(vineWidth, delta.magnitude);
    }
}
