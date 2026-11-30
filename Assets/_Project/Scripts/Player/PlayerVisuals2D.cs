using UnityEngine;

// Faces the sprite toward movement and adds a little squash and stretch
public class PlayerVisuals2D : MonoBehaviour
{
    [SerializeField] private PlayerController2D player;
    [SerializeField] private SpriteRenderer sprite;

    [Header("Squash and Stretch")]
    [SerializeField] private Vector2 jumpStretch = new Vector2(0.85f, 1.15f);
    [SerializeField] private Vector2 landSquash = new Vector2(1.2f, 0.8f);
    [SerializeField] private float returnSpeed = 12f;

    [Header("Wall Run")]
    [SerializeField] private float wallRunLean = 12f;
    [SerializeField] private float leanSpeed = 14f;

    private Vector3 baseScale = Vector3.one;
    private float targetLean;

    private void Awake()
    {
        if (player == null)
        {
            player = GetComponentInParent<PlayerController2D>();
        }
        if (sprite != null)
        {
            baseScale = sprite.transform.localScale;
        }
    }

    private void OnEnable()
    {
        player.OnJumped += HandleJumped;
        player.OnLanded += HandleLanded;
        player.OnRespawned += HandleRespawned;
        player.OnWallRunStateChanged += HandleWallRunChanged;
    }

    private void OnDisable()
    {
        player.OnJumped -= HandleJumped;
        player.OnLanded -= HandleLanded;
        player.OnRespawned -= HandleRespawned;
        player.OnWallRunStateChanged -= HandleWallRunChanged;
    }

    private void LateUpdate()
    {
        if (sprite == null)
        {
            return;
        }

        sprite.flipX = player.FacingDirection < 0;

        Transform t = sprite.transform;
        t.localScale = Vector3.Lerp(t.localScale, baseScale, 1f - Mathf.Exp(-returnSpeed * Time.deltaTime));

        float lean = Mathf.LerpAngle(t.localEulerAngles.z, targetLean, 1f - Mathf.Exp(-leanSpeed * Time.deltaTime));
        t.localRotation = Quaternion.Euler(0f, 0f, lean);
    }

    private void HandleJumped() => SetScale(jumpStretch);

    private void HandleLanded() => SetScale(landSquash);

    private void HandleRespawned()
    {
        SetScale(Vector2.one);
        targetLean = 0f;
    }

    // Lean forward into the run
    private void HandleWallRunChanged(bool running)
    {
        targetLean = running ? -player.FacingDirection * wallRunLean : 0f;
    }

    private void SetScale(Vector2 scale)
    {
        if (sprite != null)
        {
            sprite.transform.localScale = new Vector3(baseScale.x * scale.x, baseScale.y * scale.y, baseScale.z);
        }
    }
}
