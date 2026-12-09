using UnityEngine;
using UnityEngine.Events;

public enum CrateMode
{
    Breakable,
    Vaultable,
    Pushable
}

[RequireComponent(typeof(Collider2D))]
public class ParkourCrate2D : MonoBehaviour, IResettable
{
    [SerializeField] private CrateMode mode = CrateMode.Breakable;

    [Header("Breakable")]
    [SerializeField] private float minImpactSpeed = 6f;
    [Tooltip("Player keeps the speed they had before hitting the crate.")]
    [SerializeField] private bool keepPlayerMomentum = true;
    [SerializeField] private GameObject breakEffectPrefab;
    [SerializeField] private AudioClip breakSound;
    [SerializeField] private UnityEvent onBroken;

    [Header("Vaultable")]
    [SerializeField] private float vaultMinSpeed = 5f;
    [Tooltip("Tallest obstacle (measured from the player's feet) that triggers an auto-vault.")]
    [SerializeField] private float vaultMaxHeight = 1.3f;
    [SerializeField] private float vaultClearance = 0.25f;
    [SerializeField] private float vaultCooldown = 0.3f;

    [Header("Pushable")]
    [SerializeField] private float pushMass = 3f;
    [Tooltip("Caps sideways speed so the crate can't fly off ledges. 0 = no cap.")]
    [SerializeField] private float maxPushSpeed = 0f;

    public bool IsBroken { get; private set; }
    public CrateMode Mode => mode;

    private Collider2D col;
    private Rigidbody2D rb;
    private Renderer[] renderers;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private float lastVaultTime = float.NegativeInfinity;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        rb = GetComponent<Rigidbody2D>();
        renderers = GetComponentsInChildren<Renderer>(true);
        startPosition = transform.position;
        startRotation = transform.rotation;

        if (mode == CrateMode.Pushable)
        {
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody2D>();
            }
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.mass = pushMass;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
        else if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    private void FixedUpdate()
    {
        if (mode == CrateMode.Pushable && maxPushSpeed > 0f && rb != null)
        {
            Vector2 v = rb.linearVelocity;
            v.x = Mathf.Clamp(v.x, -maxPushSpeed, maxPushSpeed);
            rb.linearVelocity = v;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision) => HandleContact(collision);

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (mode == CrateMode.Vaultable)
        {
            HandleContact(collision);
        }
    }

    private void HandleContact(Collision2D collision)
    {
        if (IsBroken || collision.rigidbody == null || !collision.rigidbody.TryGetComponent(out PlayerController2D player))
        {
            return;
        }

        if (mode == CrateMode.Breakable)
        {
            TryBreak(player);
        }
        else if (mode == CrateMode.Vaultable)
        {
            TryVault(player);
        }
    }

    // Break on dash impact
    private void TryBreak(PlayerController2D player)
    {
        Vector2 impactVelocity = player.PreImpactVelocity;
        if (!player.IsDashing || impactVelocity.magnitude < minImpactSpeed)
        {
            return;
        }

        Break();
        if (keepPlayerMomentum)
        {
            player.Velocity = impactVelocity;
        }
        player.AddFlowChain();
    }

    // Auto vault when running into it
    private void TryVault(PlayerController2D player)
    {
        if (!player.IsGrounded || player.IsDashing)
        {
            return;
        }
        if (Time.time - lastVaultTime < vaultCooldown)
        {
            return;
        }

        Vector2 v = player.PreImpactVelocity;
        float towardCrate = Mathf.Sign(col.bounds.center.x - player.transform.position.x);
        if (Mathf.Abs(v.x) < vaultMinSpeed || Mathf.Sign(v.x) != towardCrate)
        {
            return;
        }

        float rise = col.bounds.max.y - player.FeetY;
        if (rise <= 0f || rise > vaultMaxHeight)
        {
            return;
        }

        lastVaultTime = Time.time;
        player.Vault(rise + vaultClearance);
    }

    public void Break()
    {
        if (IsBroken)
        {
            return;
        }

        IsBroken = true;
        SetPresent(false);

        if (breakEffectPrefab != null)
        {
            Instantiate(breakEffectPrefab, transform.position, Quaternion.identity);
        }
        AudioManager.PlaySfxAt(breakSound, transform.position, 1f, 0.08f);
        onBroken?.Invoke();
    }

    public void ResetState()
    {
        IsBroken = false;
        transform.SetPositionAndRotation(startPosition, startRotation);

        if (rb != null)
        {
            rb.position = startPosition;
            rb.rotation = startRotation.eulerAngles.z;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        SetPresent(true);
    }

    // Hide instead of destroy so it can be restored
    private void SetPresent(bool present)
    {
        col.enabled = present;
        if (rb != null)
        {
            rb.simulated = present;
        }
        foreach (Renderer r in renderers)
            r.enabled = present;
    }
}
