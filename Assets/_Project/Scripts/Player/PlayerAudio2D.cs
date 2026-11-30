using UnityEngine;

// Player sound effects. Leave any clip empty to skip that sound.
[RequireComponent(typeof(PlayerController2D))]
public class PlayerAudio2D : MonoBehaviour
{
    [Header("Jumping")]
    [SerializeField] private AudioClip jump;
    [SerializeField] private AudioClip wallJump;
    [SerializeField] private AudioClip wallRunJump;
    [SerializeField] private AudioClip land;
    [SerializeField] private float landMinSpeed = 4f;
    [SerializeField] private float landLoudSpeed = 20f;

    [Header("Running")]
    [SerializeField] private AudioClip[] footsteps;
    [SerializeField] private float stepInterval = 0.3f;
    [SerializeField] private float stepMinSpeed = 1f;

    [Header("Moves")]
    [SerializeField] private AudioClip dash;
    [SerializeField] private AudioClip wallRunStart;
    [SerializeField] private AudioClip swingGrab;
    [SerializeField] private AudioClip swingRelease;

    [Header("Death")]
    [SerializeField] private AudioClip respawn;

    [Header("Mix")]
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [SerializeField] private float pitchVariation = 0.05f;

    private PlayerController2D player;
    private VineSwing2D swing;
    private float stepTimer;

    private void Awake()
    {
        player = GetComponent<PlayerController2D>();
        swing = GetComponent<VineSwing2D>();
    }

    private void OnEnable()
    {
        player.OnJumped += HandleJumped;
        player.OnLanded += HandleLanded;
        player.OnDashStateChanged += HandleDashChanged;
        player.OnWallRunStateChanged += HandleWallRunChanged;
        player.OnRespawned += HandleRespawned;
        if (swing != null)
        {
            swing.OnSwingStateChanged += HandleSwingChanged;
        }
    }

    private void OnDisable()
    {
        player.OnJumped -= HandleJumped;
        player.OnLanded -= HandleLanded;
        player.OnDashStateChanged -= HandleDashChanged;
        player.OnWallRunStateChanged -= HandleWallRunChanged;
        player.OnRespawned -= HandleRespawned;
        if (swing != null)
        {
            swing.OnSwingStateChanged -= HandleSwingChanged;
        }
    }

    private void Update()
    {
        if (footsteps == null || footsteps.Length == 0)
        {
            return;
        }

        bool running = player.IsGrounded && !player.IsDashing
            && Mathf.Abs(player.MoveInput.x) > 0.1f && Mathf.Abs(player.Velocity.x) > stepMinSpeed;
        if (!running)
        {
            stepTimer = 0f;
            return;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            Play(footsteps[Random.Range(0, footsteps.Length)], 0.6f);
            stepTimer = stepInterval;
        }
    }

    private void HandleJumped()
    {
        switch (player.LastJumpKind)
        {
            case PlayerController2D.JumpKind.Wall: Play(wallJump != null ? wallJump : jump); break;
            case PlayerController2D.JumpKind.WallRun: Play(wallRunJump != null ? wallRunJump : jump); break;
            default: Play(jump); break;
        }
    }

    // Louder the harder you land
    private void HandleLanded()
    {
        float impact = Mathf.Abs(player.PreImpactVelocity.y);
        if (impact < landMinSpeed)
        {
            return;
        }
        Play(land, Mathf.Lerp(0.4f, 1f, Mathf.InverseLerp(landMinSpeed, landLoudSpeed, impact)));
        stepTimer = stepInterval;
    }

    private void HandleDashChanged(bool dashing)
    {
        if (dashing)
        {
            Play(dash);
        }
    }

    private void HandleWallRunChanged(bool running)
    {
        if (running)
        {
            Play(wallRunStart);
        }
    }

    private void HandleSwingChanged(bool swinging) => Play(swinging ? swingGrab : swingRelease);

    private void HandleRespawned() => Play(respawn, 1f, 0f);

    private void Play(AudioClip clip, float scale = 1f, float variation = -1f)
    {
        AudioManager.PlaySfx(clip, volume * scale, variation < 0f ? pitchVariation : variation);
    }
}
