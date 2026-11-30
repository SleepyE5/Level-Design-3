using UnityEngine;

// Player movement values, one copy per level
[CreateAssetMenu(fileName = "PlayerProfile", menuName = "Platformer/Player Movement Profile")]
public class PlayerMovementProfile : ScriptableObject
{
    [Header("Run")]
    [SerializeField] private float maxRunSpeed = 9f;
    [SerializeField] private float groundAcceleration = 75f;
    [SerializeField] private float groundDeceleration = 60f;
    [Tooltip("Used when reversing direction on the ground, keeps turns snappy.")]
    [SerializeField] private float turnAcceleration = 140f;
    [SerializeField] private float airAcceleration = 50f;
    [SerializeField] private float airDeceleration = 25f;
    [SerializeField] private float airTurnAcceleration = 80f;
    [Tooltip("How fast speed above Max Run Speed bleeds off while still holding that direction.")]
    [SerializeField] private float overspeedDecay = 8f;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 3.2f;
    [SerializeField] private float timeToJumpApex = 0.38f;
    [SerializeField] private float fallGravityMultiplier = 1.8f;
    [SerializeField] private float jumpCutGravityMultiplier = 2.6f;
    [SerializeField] private float maxFallSpeed = 20f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    [Header("Air Feel")]
    [Tooltip("Vertical speed below which the player counts as near the top of a jump.")]
    [SerializeField] private float apexThreshold = 2f;
    [Tooltip("Lighter gravity at the top of a held jump for a short hang.")]
    [SerializeField, Range(0.1f, 1f)] private float apexGravityMultiplier = 0.55f;
    [SerializeField, Range(1f, 1.5f)] private float apexSpeedMultiplier = 1.1f;
    [Tooltip("Extra fall gravity while holding down.")]
    [SerializeField] private float fastFallMultiplier = 1.5f;
    [SerializeField] private float maxFastFallSpeed = 26f;
    [Tooltip("How far the player is nudged sideways to slip past a ceiling corner.")]
    [SerializeField] private float cornerCorrection = 0.3f;

    [Header("Wall Slide / Wall Jump")]
    [SerializeField] private float wallSlideSpeed = 2.5f;
    [SerializeField] private float wallFastSlideSpeed = 8f;
    [SerializeField] private Vector2 wallJumpVelocity = new Vector2(9f, 14f);
    [Tooltip("Air control fades back in over this time after a wall jump.")]
    [SerializeField] private float wallJumpInputLock = 0.2f;
    [SerializeField] private float wallCoyoteTime = 0.08f;
    [Tooltip("Off: you have to land, wall run or touch the opposite wall before jumping off the same side again.")]
    [SerializeField] private bool allowRepeatWallJumps = false;

    [Header("Wall Run")]
    [SerializeField] private bool allowWallRun = true;
    [Tooltip("Horizontal speed needed to start a wall run.")]
    [SerializeField] private float wallRunMinSpeed = 4f;
    [SerializeField] private float wallRunSpeed = 11f;
    [SerializeField] private float wallRunAcceleration = 10f;
    [SerializeField] private float wallRunDuration = 1.2f;
    [Tooltip("Upward speed is capped to this when a run starts, so jumping in can't carry you up the wall.")]
    [SerializeField] private float wallRunEntryLift = 1f;
    [Tooltip("Seconds the run follows the panel before it starts to sink.")]
    [SerializeField] private float wallRunHoldTime = 0.4f;
    [SerializeField] private float wallRunMaxSinkSpeed = 3f;
    [Tooltip("How quickly speed settles toward the panel's running direction.")]
    [SerializeField] private float wallRunVerticalDamping = 14f;
    [Tooltip("Extra forward speed when jumping off a wall run.")]
    [SerializeField] private float wallRunJumpBoost = 3f;

    [Header("Vine Swing")]
    [Tooltip("Unlocks the vine swing power for levels using this profile.")]
    [SerializeField] private bool allowVineSwing;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 22f;
    [SerializeField] private float dashDuration = 0.14f;
    [SerializeField] private float dashCooldown = 0.4f;
    [SerializeField] private int maxAirDashes = 1;
    [SerializeField, Range(0f, 1f)] private float dashEndSpeedMultiplier = 0.55f;

    [Header("Flow")]
    [Tooltip("Fraction of Max Run Speed needed to build flow.")]
    [SerializeField, Range(0f, 1.5f)] private float flowSpeedThreshold = 0.75f;
    [SerializeField] private float flowGainPerSecond = 0.3f;
    [SerializeField] private float flowDecayPerSecond = 0.6f;
    [SerializeField] private float flowGracePeriod = 0.4f;
    [Tooltip("Instant flow added by wall jumps, dashes, bounce pads, vaults and crate smashes.")]
    [SerializeField] private float flowChainBonus = 0.08f;
    [Tooltip("Extra jump velocity at full flow (0.12 = +12%).")]
    [SerializeField] private float flowJumpBonus = 0.12f;
    [Tooltip("Dash cooldown reduction at full flow (0.4 = 40% shorter).")]
    [SerializeField, Range(0f, 0.9f)] private float flowDashRechargeBonus = 0.4f;

    public float MaxRunSpeed => maxRunSpeed;
    public float GroundAcceleration => groundAcceleration;
    public float GroundDeceleration => groundDeceleration;
    public float TurnAcceleration => turnAcceleration;
    public float AirAcceleration => airAcceleration;
    public float AirDeceleration => airDeceleration;
    public float AirTurnAcceleration => airTurnAcceleration;
    public float OverspeedDecay => overspeedDecay;
    public float JumpHeight => jumpHeight;
    public float TimeToJumpApex => timeToJumpApex;
    public float FallGravityMultiplier => fallGravityMultiplier;
    public float JumpCutGravityMultiplier => jumpCutGravityMultiplier;
    public float MaxFallSpeed => maxFallSpeed;
    public float CoyoteTime => coyoteTime;
    public float JumpBufferTime => jumpBufferTime;
    public float ApexThreshold => apexThreshold;
    public float ApexGravityMultiplier => apexGravityMultiplier;
    public float ApexSpeedMultiplier => apexSpeedMultiplier;
    public float FastFallMultiplier => fastFallMultiplier;
    public float MaxFastFallSpeed => maxFastFallSpeed;
    public float CornerCorrection => cornerCorrection;
    public float WallSlideSpeed => wallSlideSpeed;
    public float WallFastSlideSpeed => wallFastSlideSpeed;
    public Vector2 WallJumpVelocity => wallJumpVelocity;
    public float WallJumpInputLock => wallJumpInputLock;
    public float WallCoyoteTime => wallCoyoteTime;
    public bool AllowRepeatWallJumps => allowRepeatWallJumps;
    public bool AllowWallRun => allowWallRun;
    public float WallRunMinSpeed => wallRunMinSpeed;
    public float WallRunSpeed => wallRunSpeed;
    public float WallRunAcceleration => wallRunAcceleration;
    public float WallRunDuration => wallRunDuration;
    public float WallRunEntryLift => wallRunEntryLift;
    public float WallRunHoldTime => wallRunHoldTime;
    public float WallRunMaxSinkSpeed => wallRunMaxSinkSpeed;
    public float WallRunVerticalDamping => wallRunVerticalDamping;
    public float WallRunJumpBoost => wallRunJumpBoost;
    public bool AllowVineSwing => allowVineSwing;
    public float DashSpeed => dashSpeed;
    public float DashDuration => dashDuration;
    public float DashCooldown => dashCooldown;
    public int MaxAirDashes => maxAirDashes;
    public float DashEndSpeedMultiplier => dashEndSpeedMultiplier;
    public float FlowSpeedThreshold => flowSpeedThreshold;
    public float FlowGainPerSecond => flowGainPerSecond;
    public float FlowDecayPerSecond => flowDecayPerSecond;
    public float FlowGracePeriod => flowGracePeriod;
    public float FlowChainBonus => flowChainBonus;
    public float FlowJumpBonus => flowJumpBonus;
    public float FlowDashRechargeBonus => flowDashRechargeBonus;

    private void OnValidate()
    {
        timeToJumpApex = Mathf.Max(0.05f, timeToJumpApex);
        jumpHeight = Mathf.Max(0.1f, jumpHeight);
    }
}
