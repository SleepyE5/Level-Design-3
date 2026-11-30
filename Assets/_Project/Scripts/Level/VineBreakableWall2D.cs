using UnityEngine;
using UnityEngine.Events;

// A solid wall that breaks when the player swings into it with enough impact speed.
[RequireComponent(typeof(Collider2D))]
public class VineBreakableWall2D : MonoBehaviour, IResettable
{
    [SerializeField, Min(0f)] private float minImpactSpeed = 8f;
    [Tooltip("Keep the player's pre-impact velocity after the wall breaks.")]
    [SerializeField] private bool keepPlayerMomentum = true;
    [SerializeField] private GameObject breakEffectPrefab;
    [SerializeField] private AudioClip breakSound;
    [SerializeField] private UnityEvent onBroken;

    public bool IsBroken { get; private set; }

    private Collider2D wallCollider;
    private Renderer[] wallRenderers;
    private bool[] rendererWasEnabled;

    private void Awake()
    {
        wallCollider = GetComponent<Collider2D>();
        wallRenderers = GetComponentsInChildren<Renderer>(true);
        rendererWasEnabled = new bool[wallRenderers.Length];
        for (int i = 0; i < wallRenderers.Length; i++)
            rendererWasEnabled[i] = wallRenderers[i].enabled;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (IsBroken || collision.rigidbody == null
            || !collision.rigidbody.TryGetComponent(out PlayerController2D player)
            || !player.IsSwinging)
        {
            return;
        }

        Vector2 impactVelocity = player.PreImpactVelocity;
        bool strongImpact = false;
        for (int i = 0; i < collision.contactCount; i++)
        {
            // Project velocity onto the contact normal so sideways swing speed cannot break the wall.
            if (Mathf.Abs(Vector2.Dot(impactVelocity, collision.GetContact(i).normal)) >= minImpactSpeed)
            {
                strongImpact = true;
                break;
            }
        }

        if (!strongImpact)
        {
            return;
        }

        IsBroken = true;
        wallCollider.enabled = false;
        foreach (Renderer wallRenderer in wallRenderers)
            wallRenderer.enabled = false;

        if (keepPlayerMomentum)
        {
            player.Velocity = impactVelocity;
        }
        player.AddFlowChain();
        if (breakEffectPrefab != null)
        {
            Instantiate(breakEffectPrefab, transform.position, Quaternion.identity);
        }
        AudioManager.PlaySfxAt(breakSound, transform.position, 1f, 0.08f);
        onBroken?.Invoke();
    }

    public void ResetState()
    {
        if (!IsBroken)
        {
            return;
        }

        IsBroken = false;
        wallCollider.enabled = true;
        for (int i = 0; i < wallRenderers.Length; i++)
            wallRenderers[i].enabled = rendererWasEnabled[i];
    }
}
