using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PlayerController2D : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private KeyCode jumpKey = KeyCode.Space;
    [SerializeField] private KeyCode dashKey = KeyCode.LeftShift;
    [SerializeField] private KeyCode jumpButton = KeyCode.JoystickButton0;
    [SerializeField] private KeyCode dashButton = KeyCode.JoystickButton2;
    [SerializeField, Range(0f, 1f)] private float inputDeadZone = 0.25f;
    [SerializeField] private float dashBufferTime = 0.08f;

    [Header("Collision")]
    [SerializeField] private LayerMask groundLayers;
    [SerializeField] private LayerMask climbableWallLayers;
    [SerializeField] private float groundCheckDepth = 0.06f;
    [SerializeField] private float wallCheckDistance = 0.06f;

    [Header("Tuning")]
    [Tooltip("Shared movement numbers. A level can swap in its own copy through LevelSettings.")]
    [SerializeField] private PlayerMovementProfile profile;

    [Header("Visuals (optional)")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private UnityEvent<bool> onDashChanged;
    [SerializeField] private UnityEvent<bool> onWallRunChanged;

    public event Action<bool> OnDashStateChanged;
    public event Action<bool> OnWallRunStateChanged;
    public event Action OnJumped;
    public event Action OnLanded;
    public event Action OnRespawned;

    public enum JumpKind
    {
        Ground,
        Wall,
        WallRun
    }

    public bool InputEnabled { get; set; } = true;
    public JumpKind LastJumpKind { get; private set; }
    public bool IsGrounded { get; private set; }
    public bool IsDashing { get; private set; }
    public bool IsWallSliding { get; private set; }
    public bool IsWallRunning { get; private set; }
    public bool IsSwinging { get; private set; }
    public Collider2D GroundCollider { get; private set; }
    public int FacingDirection { get; private set; } = 1;
    public float CurrentFlow { get; private set; }
    public Vector2 MoveInput => moveInput;
    public float FeetY => col.bounds.min.y;

    // Velocity before the last physics step, used to keep momentum through impacts
    public Vector2 PreImpactVelocity { get; private set; }

    public Vector2 Velocity
    {
        get => rb.linearVelocity;
        set => rb.linearVelocity = value;
    }

    private Rigidbody2D rb;
    private Collider2D col;

    private Vector2 moveInput;
    private bool jumpHeld;
    private float lastJumpPressedTime = float.NegativeInfinity;
    private float lastDashPressedTime = float.NegativeInfinity;

    private float jumpVelocity;
    private float baseGravityScale;
    private float jumpGravity;
    private bool isJumping;

    private float lastGroundedTime = float.NegativeInfinity;
    private IPlatformVelocity groundPlatform;
    private int wallDirection;
    private int lastWallDirection;
    private float lastWallTime = float.NegativeInfinity;
    private int lastWallJumpSide;
    private float inputLockUntil;
    private float controlLockDuration;

    private Vector2 dashDirection;
    private float dashEndTime;
    private float nextDashTime;
    private int airDashesUsed;
    private readonly List<Collider2D> dashZoneOverlaps = new List<Collider2D>();
    private readonly List<RaycastHit2D> dashZoneHits = new List<RaycastHit2D>();

    private readonly List<WallRunSurface2D> wallRunSurfaces = new List<WallRunSurface2D>();
    private WallRunSurface2D wallRunSurface;
    private WallRunSurface2D usedWallRunSurface;
    private int wallRunDirection;
    private float wallRunStartTime;

    private float lastFlowTime;

    private Vector2 PlatformVelocity => groundPlatform != null ? groundPlatform.Velocity : Vector2.zero;
    private float FlowJumpMultiplier => 1f + profile.FlowJumpBonus * CurrentFlow;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // Stops sticking to walls
        if (col.sharedMaterial == null)
        {
            col.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
        }

        // Fallback to defaults
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<PlayerMovementProfile>();
        }

        RecalculateJumpPhysics();
    }

    public PlayerMovementProfile Profile => profile;

    public void SetProfile(PlayerMovementProfile newProfile)
    {
        if (newProfile == null)
        {
            return;
        }
        profile = newProfile;
        RecalculateJumpPhysics();
    }

    // Gravity and jump speed from jump height and apex time
    private void RecalculateJumpPhysics()
    {
        jumpGravity = 2f * profile.JumpHeight / (profile.TimeToJumpApex * profile.TimeToJumpApex);
        jumpVelocity = jumpGravity * profile.TimeToJumpApex;
        float worldGravity = Mathf.Abs(Physics2D.gravity.y);
        baseGravityScale = worldGravity > 0f ? jumpGravity / worldGravity : 1f;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        if (!InputEnabled)
        {
            moveInput = Vector2.zero;
            jumpHeld = false;
            return;
        }

        // Rebinds from the settings menu win over the Inspector keys
        KeyCode jump = GameSettings.GetKey(BindableAction.Jump, jumpKey);
        KeyCode dash = GameSettings.GetKey(BindableAction.Dash, dashKey);

        moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        jumpHeld = Input.GetKey(jump) || Input.GetKey(jumpButton);

        if (Input.GetKeyDown(jump) || Input.GetKeyDown(jumpButton))
        {
            lastJumpPressedTime = Time.time;
        }
        if (Input.GetKeyDown(dash) || Input.GetKeyDown(dashButton))
        {
            lastDashPressedTime = Time.time;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = FacingDirection < 0;
        }
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        bool dashMovedThisStep = IsDashing;

        // Allows live tuning in Play Mode
        RecalculateJumpPhysics();
        CheckSurroundings();

        // Vine swing drives the body itself
        if (IsSwinging)
        {
            rb.gravityScale = baseGravityScale;
            UpdateFlow(dt);
            PreImpactVelocity = rb.linearVelocity;
            return;
        }

        if (IsDashing)
        {
            UpdateDash();
        }
        else
        {
            TryStartDash();
            if (!IsDashing)
            {
                if (IsWallRunning)
                {
                    UpdateWallRun(dt);
                }
                else
                {
                    HandleHorizontal(dt);
                    HandleWall();
                    TryStartWallRun();
                }
                HandleJump();
                ApplyGravity();
                ApplyCornerCorrection(dt);
            }
        }

        dashMovedThisStep |= IsDashing;
        if (dashMovedThisStep && DashWillEnterNoDashZone(dt))
        {
            EndDash(false);
            rb.linearVelocity = Vector2.zero;
            lastDashPressedTime = float.NegativeInfinity;
        }

        UpdateFlow(dt);
        PreImpactVelocity = rb.linearVelocity;
    }

    // Ground and wall checks
    private void CheckSurroundings()
    {
        bool wasGrounded = IsGrounded;
        Bounds b = col.bounds;

        Vector2 groundCenter = new Vector2(b.center.x, b.min.y - groundCheckDepth * 0.5f);
        Vector2 groundSize = new Vector2(b.size.x * 0.9f, groundCheckDepth);
        Collider2D groundHit = Physics2D.OverlapBox(groundCenter, groundSize, 0f, groundLayers);

        groundPlatform = null;
        if (groundHit != null && groundHit.attachedRigidbody != null)
        {
            groundHit.attachedRigidbody.TryGetComponent(out groundPlatform);
        }

        // Compare vertical speed to the platform, not world space.
        float relativeVy = rb.linearVelocity.y - PlatformVelocity.y;
        IsGrounded = groundHit != null && relativeVy <= 0.1f;
        GroundCollider = IsGrounded ? groundHit : null;

        if (IsGrounded)
        {
            lastGroundedTime = Time.time;
            airDashesUsed = 0;
            usedWallRunSurface = null;
            lastWallJumpSide = 0;
            isJumping = false;
            if (!wasGrounded)
            {
                OnLanded?.Invoke();
            }
        }

        Vector2 wallSize = new Vector2(wallCheckDistance, b.size.y * 0.7f);
        bool right = Physics2D.OverlapBox(new Vector2(b.max.x + wallCheckDistance * 0.5f, b.center.y), wallSize, 0f, climbableWallLayers);
        bool left = Physics2D.OverlapBox(new Vector2(b.min.x - wallCheckDistance * 0.5f, b.center.y), wallSize, 0f, climbableWallLayers);
        wallDirection = right ? 1 : left ? -1 : 0;

        if (wallDirection != 0 && !IsGrounded)
        {
            lastWallTime = Time.time;
            lastWallDirection = wallDirection;
        }
    }

    private float HorizontalInput => Mathf.Abs(moveInput.x) > inputDeadZone ? Mathf.Sign(moveInput.x) : 0f;
    // Stick input scaled past the dead zone, keyboard stays at full speed
    private float AnalogHorizontalInput
    {
        get
        {
            float x = moveInput.x;
            if (Mathf.Abs(x) <= inputDeadZone)
            {
                return 0f;
            }
            return Mathf.Sign(x) * Mathf.InverseLerp(inputDeadZone, 1f, Mathf.Abs(x));
        }
    }

    private float VerticalInput => Mathf.Abs(moveInput.y) > inputDeadZone ? Mathf.Sign(moveInput.y) : 0f;

    // Run
    private void HandleHorizontal(float dt)
    {
        // Control fades back in after a wall jump or launch instead of snapping on
        float control = controlLockDuration > 0f ? Mathf.Clamp01(1f - (inputLockUntil - Time.time) / controlLockDuration) : 1f;
        if (control <= 0f)
        {
            return;
        }

        float inputX = AnalogHorizontalInput;
        float inputDir = Mathf.Sign(inputX) * (inputX != 0f ? 1f : 0f);
        Vector2 v = rb.linearVelocity;
        float platformX = IsGrounded ? PlatformVelocity.x : 0f;
        float relativeX = v.x - platformX;

        float maxSpeed = profile.MaxRunSpeed * (IsNearApex ? profile.ApexSpeedMultiplier : 1f);
        float target = inputX * maxSpeed;
        bool turning = inputDir != 0f && Mathf.Abs(relativeX) > 0.1f && Mathf.Sign(relativeX) != inputDir;

        float rate;
        if (inputDir != 0f && Mathf.Abs(relativeX) > maxSpeed && Mathf.Sign(relativeX) == inputDir)
        {
            rate = profile.OverspeedDecay;
        }
        else if (turning)
        {
            rate = IsGrounded ? profile.TurnAcceleration : profile.AirTurnAcceleration;
        }
        else if (inputX != 0f)
        {
            rate = IsGrounded ? profile.GroundAcceleration : profile.AirAcceleration;
        }
        else
        {
            rate = IsGrounded ? profile.GroundDeceleration : profile.AirDeceleration;
        }

        relativeX = Mathf.MoveTowards(relativeX, target, rate * control * dt);
        v.x = relativeX + platformX;

        // Stick to platforms moving down
        if (IsGrounded && !isJumping && PlatformVelocity.y < 0f)
        {
            v.y = PlatformVelocity.y;
        }

        rb.linearVelocity = v;

        if (inputDir != 0f)
        {
            FacingDirection = (int)inputDir;
        }
    }

    // Wall slide
    private void HandleWall()
    {
        IsWallSliding = false;

        if (IsGrounded || wallDirection == 0)
        {
            return;
        }
        if (HorizontalInput != wallDirection || Time.time < inputLockUntil)
        {
            return;
        }

        Vector2 v = rb.linearVelocity;
        if (v.y <= 0f)
        {
            IsWallSliding = true;
            float limit = VerticalInput < 0f ? profile.WallFastSlideSpeed : profile.WallSlideSpeed;
            v.y = Mathf.Max(v.y, -limit);
            rb.linearVelocity = v;
        }

        FacingDirection = wallDirection;
    }

    // Wall run
    public void EnterWallRunSurface(WallRunSurface2D surface)
    {
        if (!wallRunSurfaces.Contains(surface))
        {
            wallRunSurfaces.Add(surface);
        }
    }

    public void ExitWallRunSurface(WallRunSurface2D surface)
    {
        wallRunSurfaces.Remove(surface);
    }

    private void TryStartWallRun()
    {
        wallRunSurfaces.RemoveAll(s => s == null);
        if (!profile.AllowWallRun || IsGrounded || wallRunSurfaces.Count == 0)
        {
            return;
        }

        WallRunSurface2D surface = wallRunSurfaces[wallRunSurfaces.Count - 1];
        if (surface == usedWallRunSurface)
        {
            return;
        }

        float vx = rb.linearVelocity.x;
        if (Mathf.Abs(vx) < profile.WallRunMinSpeed || HorizontalInput != Mathf.Sign(vx) || VerticalInput < 0f)
        {
            return;
        }

        wallRunSurface = surface;
        usedWallRunSurface = surface;
        wallRunDirection = (int)Mathf.Sign(vx);
        wallRunStartTime = Time.time;
        isJumping = false;
        airDashesUsed = 0;
        lastWallJumpSide = 0;
        FacingDirection = wallRunDirection;

        // Keep falling speed but cap rising speed
        float vy = Mathf.Min(rb.linearVelocity.y, profile.WallRunEntryLift);
        rb.linearVelocity = new Vector2(vx, vy);
        SetWallRunning(true);
        surface.NotifyWallRunStarted();
        AddFlowChain();
    }

    private void UpdateWallRun(float dt)
    {
        bool expired = Time.time - wallRunStartTime >= profile.WallRunDuration;
        bool leftSurface = !wallRunSurfaces.Contains(wallRunSurface);
        bool letGo = HorizontalInput == -wallRunDirection || VerticalInput < 0f;

        if (expired || leftSurface || letGo || IsGrounded || wallDirection == wallRunDirection)
        {
            EndWallRun();
            HandleHorizontal(dt);
            HandleWall();
            return;
        }

        Vector2 axis = wallRunSurface.RunAxis;
        Vector2 up = new Vector2(-axis.y, axis.x);

        // Follow the panel at first, then slowly sink relative to it
        float elapsed = Time.time - wallRunStartTime;
        float sink = Mathf.InverseLerp(profile.WallRunHoldTime, profile.WallRunDuration, elapsed);
        float targetUpSpeed = -profile.WallRunMaxSinkSpeed * sink * sink;

        // Never slip out of the bottom of the panel, and lift up into it if caught low
        Bounds playerBounds = col.bounds;
        Vector2 feet = new Vector2(playerBounds.center.x, playerBounds.min.y);
        float heightAboveFloor = wallRunSurface.DistanceAboveBottom(feet, up);
        bool belowFloor = heightAboveFloor < 0.05f;
        if (belowFloor)
        {
            targetUpSpeed = Mathf.Max(targetUpSpeed, -heightAboveFloor * profile.WallRunVerticalDamping);
        }

        Vector2 v = rb.linearVelocity;
        float speed = Mathf.MoveTowards(Mathf.Abs(Vector2.Dot(v, axis)), profile.WallRunSpeed, profile.WallRunAcceleration * dt);
        float upSpeed = Mathf.MoveTowards(Vector2.Dot(v, up), targetUpSpeed, profile.WallRunVerticalDamping * (belowFloor ? 3f : 1f) * dt);
        rb.linearVelocity = axis * (speed * wallRunDirection) + up * upSpeed;
        FacingDirection = wallRunDirection;
    }

    private void EndWallRun()
    {
        if (!IsWallRunning)
        {
            return;
        }
        wallRunSurface = null;
        SetWallRunning(false);
    }

    private void SetWallRunning(bool running)
    {
        IsWallRunning = running;
        OnWallRunStateChanged?.Invoke(running);
        onWallRunChanged?.Invoke(running);
    }

    // Ground jump or wall jump
    private void HandleJump()
    {
        if (Time.time - lastJumpPressedTime > profile.JumpBufferTime)
        {
            return;
        }

        bool onWall = wallDirection != 0 || Time.time - lastWallTime <= profile.WallCoyoteTime;
        int wallSide = wallDirection != 0 ? wallDirection : lastWallDirection;
        // Block consecutive jumps from the same wall.
        if (onWall && !profile.AllowRepeatWallJumps && wallSide == lastWallJumpSide)
        {
            onWall = false;
        }
        bool inCoyote = Time.time - lastGroundedTime <= profile.CoyoteTime;

        bool wallRunJump = IsWallRunning;
        if (wallRunJump)
        {
            float vx = rb.linearVelocity.x + wallRunDirection * profile.WallRunJumpBoost;
            rb.linearVelocity = new Vector2(vx, jumpVelocity * FlowJumpMultiplier);
            EndWallRun();
            AddFlowChain();
            LastJumpKind = JumpKind.WallRun;
        }
        else if (IsGrounded || (inCoyote && !onWall))
        {
            Vector2 v = rb.linearVelocity;
            v.y = jumpVelocity * FlowJumpMultiplier + Mathf.Max(0f, PlatformVelocity.y);
            rb.linearVelocity = v;

            if (Mathf.Abs(v.x) >= profile.MaxRunSpeed * profile.FlowSpeedThreshold)
            {
                AddFlowChain();
            }
            LastJumpKind = JumpKind.Ground;
        }
        else if (onWall)
        {
            int dir = wallSide;
            lastWallJumpSide = dir;
            rb.linearVelocity = new Vector2(-dir * profile.WallJumpVelocity.x, profile.WallJumpVelocity.y * FlowJumpMultiplier);
            LockControl(profile.WallJumpInputLock);
            FacingDirection = -dir;
            lastWallTime = float.NegativeInfinity;
            AddFlowChain();
            LastJumpKind = JumpKind.Wall;
        }
        else
        {
            return;
        }

        lastJumpPressedTime = float.NegativeInfinity;
        lastGroundedTime = float.NegativeInfinity;
        // Wall run jumps are a fixed kick, so releasing jump early doesn't cut them
        isJumping = !wallRunJump;
        IsGrounded = false;
        OnJumped?.Invoke();
    }

    // Faster fall and short hop when jump is released
    private void ApplyGravity()
    {
        if (IsWallRunning)
        {
            rb.gravityScale = 0f;
            return;
        }

        Vector2 v = rb.linearVelocity;
        bool fastFalling = !IsGrounded && !IsWallSliding && VerticalInput < 0f && v.y < 0f;

        float multiplier = 1f;
        if (v.y > 0f && isJumping && !jumpHeld)
        {
            multiplier = profile.JumpCutGravityMultiplier;
        }
        else if (IsNearApex && jumpHeld)
        {
            multiplier = profile.ApexGravityMultiplier;
        }
        else if (v.y < 0f)
        {
            multiplier = profile.FallGravityMultiplier * (fastFalling ? profile.FastFallMultiplier : 1f);
        }

        rb.gravityScale = baseGravityScale * multiplier;

        float maxFall = fastFalling ? profile.MaxFastFallSpeed : profile.MaxFallSpeed;
        if (v.y < -maxFall)
        {
            rb.linearVelocity = new Vector2(v.x, -maxFall);
        }
    }

    private bool IsNearApex => !IsGrounded && isJumping && Mathf.Abs(rb.linearVelocity.y) < profile.ApexThreshold;

    // Slide around ceiling corners instead of bonking on them
    private void ApplyCornerCorrection(float dt)
    {
        float vy = rb.linearVelocity.y;
        if (vy <= 0f || profile.CornerCorrection <= 0f)
        {
            return;
        }

        Bounds b = col.bounds;
        float reach = vy * dt + 0.02f;
        Vector2 headSize = new Vector2(b.size.x * 0.95f, reach);
        Vector2 headCenter = new Vector2(b.center.x, b.max.y + reach * 0.5f);

        Collider2D hit = Physics2D.OverlapBox(headCenter, headSize, 0f, groundLayers);
        if (hit == null || hit.usedByEffector)
        {
            return;
        }

        for (float nudge = 0.05f; nudge <= profile.CornerCorrection + 0.001f; nudge += 0.05f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if (Physics2D.OverlapBox(headCenter + new Vector2(nudge * side, 0f), headSize, 0f, groundLayers) == null)
                {
                    rb.position += new Vector2(nudge * side, 0f);
                    return;
                }
            }
        }
    }

    // Dash
    private void TryStartDash()
    {
        if (Time.time - lastDashPressedTime > dashBufferTime)
        {
            return;
        }

        if (IsInNoDashZone())
        {
            lastDashPressedTime = float.NegativeInfinity;
            return;
        }

        if (Time.time < nextDashTime)
        {
            return;
        }
        if (!IsGrounded && airDashesUsed >= profile.MaxAirDashes)
        {
            return;
        }

        Vector2 dir = new Vector2(HorizontalInput, VerticalInput);
        if (IsGrounded && dir.y < 0f)
        {
            dir.y = 0f;
        }
        if (dir == Vector2.zero)
        {
            dir = new Vector2(FacingDirection, 0f);
        }

        lastDashPressedTime = float.NegativeInfinity;
        if (!IsGrounded)
        {
            airDashesUsed++;
        }
        EndWallRun();

        dashDirection = dir.normalized;
        dashEndTime = Time.time + profile.DashDuration;
        nextDashTime = dashEndTime + profile.DashCooldown * (1f - profile.FlowDashRechargeBonus * CurrentFlow);
        isJumping = false;

        if (dashDirection.x != 0f)
        {
            FacingDirection = (int)Mathf.Sign(dashDirection.x);
        }

        rb.gravityScale = 0f;
        rb.linearVelocity = dashDirection * profile.DashSpeed;
        SetDashing(true);
        AddFlowChain();
    }

    private static bool IsNoDashZone(Collider2D collider)
    {
        return collider != null && collider.isTrigger
            && collider.TryGetComponent(out NoDashZone2D zone) && zone.isActiveAndEnabled;
    }

    private bool IsInNoDashZone()
    {
        ContactFilter2D filter = new ContactFilter2D { useTriggers = true };
        col.Overlap(filter, dashZoneOverlaps);
        foreach (Collider2D overlap in dashZoneOverlaps)
        {
            if (IsNoDashZone(overlap))
            {
                return true;
            }
        }
        return false;
    }

    private bool DashWillEnterNoDashZone(float dt)
    {
        if (IsInNoDashZone())
        {
            return true;
        }

        Vector2 movement = rb.linearVelocity * dt;
        if (movement.sqrMagnitude == 0f)
        {
            return false;
        }

        ContactFilter2D filter = new ContactFilter2D { useTriggers = true };
        col.Cast(movement.normalized, filter, dashZoneHits, movement.magnitude);
        foreach (RaycastHit2D hit in dashZoneHits)
        {
            if (IsNoDashZone(hit.collider))
            {
                return true;
            }
        }
        return false;
    }

    private void UpdateDash()
    {
        rb.gravityScale = 0f;
        rb.linearVelocity = dashDirection * profile.DashSpeed;

        if (Time.time >= dashEndTime)
        {
            EndDash(true);
        }
    }

    private void EndDash(bool keepMomentum)
    {
        if (!IsDashing)
        {
            return;
        }

        if (keepMomentum)
        {
            rb.linearVelocity = dashDirection * (profile.DashSpeed * profile.DashEndSpeedMultiplier);
        }

        rb.gravityScale = baseGravityScale;
        SetDashing(false);
    }

    private void SetDashing(bool dashing)
    {
        IsDashing = dashing;
        OnDashStateChanged?.Invoke(dashing);
        onDashChanged?.Invoke(dashing);
    }

    private void LockControl(float duration)
    {
        inputLockUntil = Time.time + duration;
        controlLockDuration = duration;
    }

    public void ResetDash()
    {
        airDashesUsed = 0;
        nextDashTime = 0f;
    }

    // Flow / momentum meter
    private void UpdateFlow(float dt)
    {
        // Riding a platform alone should not build flow.
        float horizontalSpeed = Mathf.Abs(rb.linearVelocity.x - PlatformVelocity.x);
        bool flowing = IsDashing || horizontalSpeed >= profile.MaxRunSpeed * profile.FlowSpeedThreshold;

        if (flowing)
        {
            CurrentFlow += profile.FlowGainPerSecond * dt;
            lastFlowTime = Time.time;
        }
        else if (Time.time - lastFlowTime > profile.FlowGracePeriod)
        {
            CurrentFlow -= profile.FlowDecayPerSecond * dt;
        }

        CurrentFlow = Mathf.Clamp01(CurrentFlow);
    }

    public void AddFlowChain(float multiplier = 1f)
    {
        CurrentFlow = Mathf.Clamp01(CurrentFlow + profile.FlowChainBonus * multiplier);
        lastFlowTime = Time.time;
    }

    // Used by the vine swing
    public void SetSwinging(bool swinging)
    {
        if (IsSwinging == swinging)
        {
            return;
        }

        IsSwinging = swinging;
        isJumping = false;
        if (swinging)
        {
            EndDash(false);
            EndWallRun();
            rb.gravityScale = baseGravityScale;
        }
        else
        {
            airDashesUsed = 0;
            lastWallJumpSide = 0;
            AddFlowChain();
        }
    }

    // Used by bounce pads
    public void Launch(Vector2 velocity, float controlLockTime = 0f)
    {
        EndDash(false);
        EndWallRun();
        rb.linearVelocity = velocity;
        rb.gravityScale = baseGravityScale;
        isJumping = false;
        IsGrounded = false;
        lastGroundedTime = float.NegativeInfinity;
        LockControl(controlLockTime);
        lastWallJumpSide = 0;
        ResetDash();
        AddFlowChain();
    }

    // Used by vaultable crates
    public void Vault(float height)
    {
        EndWallRun();
        Vector2 v = PreImpactVelocity;
        v.y = Mathf.Sqrt(2f * jumpGravity * Mathf.Max(0f, height));
        rb.linearVelocity = v;
        isJumping = false;
        IsGrounded = false;
        lastGroundedTime = float.NegativeInfinity;
        AddFlowChain();
    }

    public void RespawnAt(Vector2 position)
    {
        EndDash(false);
        EndWallRun();
        usedWallRunSurface = null;
        lastWallJumpSide = 0;
        rb.position = position;
        transform.position = position;
        rb.linearVelocity = Vector2.zero;
        rb.gravityScale = baseGravityScale;
        rb.WakeUp();

        PreImpactVelocity = Vector2.zero;
        CurrentFlow = 0f;
        isJumping = false;
        inputLockUntil = 0f;
        controlLockDuration = 0f;
        lastJumpPressedTime = float.NegativeInfinity;
        lastDashPressedTime = float.NegativeInfinity;
        ResetDash();

        OnRespawned?.Invoke();
    }

    private void OnDrawGizmosSelected()
    {
        Collider2D c = col != null ? col : GetComponent<Collider2D>();
        if (c == null)
        {
            return;
        }

        Bounds b = c.bounds;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(new Vector2(b.center.x, b.min.y - groundCheckDepth * 0.5f), new Vector2(b.size.x * 0.9f, groundCheckDepth));
        Gizmos.color = Color.cyan;
        Vector2 wallSize = new Vector2(wallCheckDistance, b.size.y * 0.7f);
        Gizmos.DrawWireCube(new Vector2(b.max.x + wallCheckDistance * 0.5f, b.center.y), wallSize);
        Gizmos.DrawWireCube(new Vector2(b.min.x - wallCheckDistance * 0.5f, b.center.y), wallSize);
    }
}
