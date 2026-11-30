using System;
using System.Collections.Generic;
using UnityEngine;

// Picks an animation state from the player's movement.
// Either drop sprite frames into the clips below, or assign an Animator and use the parameter names in SETUP.md.
public class PlayerAnimator2D : MonoBehaviour
{
    public enum State
    {
        Idle,
        Run,
        Jump,
        Fall,
        WallSlide,
        WallRun,
        Dash,
        Swing
    }

    [Serializable]
    private class FrameClip
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float framesPerSecond = 10f;
        [SerializeField] private bool loop = true;

        public bool HasFrames => frames != null && frames.Length > 0;

        public Sprite GetFrame(float time)
        {
            int index = Mathf.FloorToInt(time * framesPerSecond);
            index = loop ? index % frames.Length : Mathf.Min(index, frames.Length - 1);
            return frames[index];
        }
    }

    [SerializeField] private PlayerController2D player;
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private Animator animator;
    [SerializeField] private float runThreshold = 0.5f;

    [Header("Frame Clips (used when no Animator is set)")]
    [SerializeField] private FrameClip idle = new FrameClip();
    [SerializeField] private FrameClip run = new FrameClip();
    [SerializeField] private FrameClip jump = new FrameClip();
    [SerializeField] private FrameClip fall = new FrameClip();
    [SerializeField] private FrameClip wallSlide = new FrameClip();
    [SerializeField] private FrameClip wallRun = new FrameClip();
    [SerializeField] private FrameClip dash = new FrameClip();
    [SerializeField] private FrameClip swing = new FrameClip();

    public State CurrentState { get; private set; }
    public event Action<State> OnStateChanged;

    private static readonly int StateHash = Animator.StringToHash("State");
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int VelocityYHash = Animator.StringToHash("VelocityY");
    private static readonly int GroundedHash = Animator.StringToHash("Grounded");
    private static readonly int WallSlidingHash = Animator.StringToHash("WallSliding");
    private static readonly int WallRunningHash = Animator.StringToHash("WallRunning");
    private static readonly int DashingHash = Animator.StringToHash("Dashing");
    private static readonly int SwingingHash = Animator.StringToHash("Swinging");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int LandHash = Animator.StringToHash("Land");

    private readonly HashSet<int> animatorParams = new HashSet<int>();
    private float stateTime;

    private bool UseAnimator => animator != null && animator.runtimeAnimatorController != null;

    private void Awake()
    {
        if (player == null)
        {
            player = GetComponentInParent<PlayerController2D>();
        }
        if (animator != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
                animatorParams.Add(p.nameHash);
        }
    }

    private void OnEnable()
    {
        player.OnJumped += HandleJumped;
        player.OnLanded += HandleLanded;
    }

    private void OnDisable()
    {
        player.OnJumped -= HandleJumped;
        player.OnLanded -= HandleLanded;
    }

    private void Update()
    {
        State next = PickState();
        if (next != CurrentState)
        {
            CurrentState = next;
            stateTime = 0f;
            OnStateChanged?.Invoke(next);
        }
        stateTime += Time.deltaTime;

        if (UseAnimator)
        {
            UpdateAnimator();
        }
        else
        {
            UpdateFrames();
        }
    }

    private State PickState()
    {
        Vector2 v = player.Velocity;
        // Check swing, dash, and wall states before the general airborne and grounded states.
        if (player.IsSwinging)
        {
            return State.Swing;
        }
        if (player.IsDashing)
        {
            return State.Dash;
        }
        if (player.IsWallRunning)
        {
            return State.WallRun;
        }
        if (player.IsWallSliding)
        {
            return State.WallSlide;
        }
        if (!player.IsGrounded)
        {
            return v.y > 0f ? State.Jump : State.Fall;
        }
        // Input check stops riding a moving platform from playing the run
        bool running = Mathf.Abs(player.MoveInput.x) > 0.1f && Mathf.Abs(v.x) > runThreshold;
        return running ? State.Run : State.Idle;
    }

    private void UpdateAnimator()
    {
        Vector2 v = player.Velocity;
        SetInt(StateHash, (int)CurrentState);
        SetFloat(SpeedHash, Mathf.Abs(v.x));
        SetFloat(VelocityYHash, v.y);
        SetBool(GroundedHash, player.IsGrounded);
        SetBool(WallSlidingHash, player.IsWallSliding);
        SetBool(WallRunningHash, player.IsWallRunning);
        SetBool(DashingHash, player.IsDashing);
        SetBool(SwingingHash, player.IsSwinging);
    }

    private void UpdateFrames()
    {
        if (sprite == null)
        {
            return;
        }
        FrameClip clip = ClipFor(CurrentState);
        if (clip != null)
        {
            sprite.sprite = clip.GetFrame(stateTime);
        }
    }

    // Missing clips fall back to a close match, then to idle
    private FrameClip ClipFor(State state)
    {
        switch (state)
        {
            case State.Swing: return First(swing, jump, idle);
            case State.Dash: return First(dash, run, idle);
            case State.WallRun: return First(wallRun, run, idle);
            case State.WallSlide: return First(wallSlide, fall, jump, idle);
            case State.Fall: return First(fall, jump, idle);
            case State.Jump: return First(jump, idle);
            case State.Run: return First(run, idle);
            default: return First(idle);
        }
    }

    private static FrameClip First(params FrameClip[] clips)
    {
        foreach (FrameClip clip in clips)
            if (clip != null && clip.HasFrames)
            {
                return clip;
            }
        return null;
    }

    private void HandleJumped() => SetTrigger(JumpHash);

    private void HandleLanded() => SetTrigger(LandHash);

    private void SetFloat(int hash, float value)
    {
        if (animatorParams.Contains(hash))
        {
            animator.SetFloat(hash, value);
        }
    }

    private void SetInt(int hash, int value)
    {
        if (animatorParams.Contains(hash))
        {
            animator.SetInteger(hash, value);
        }
    }

    private void SetBool(int hash, bool value)
    {
        if (animatorParams.Contains(hash))
        {
            animator.SetBool(hash, value);
        }
    }

    private void SetTrigger(int hash)
    {
        if (UseAnimator && animatorParams.Contains(hash))
        {
            animator.SetTrigger(hash);
        }
    }
}
