using UnityEngine;
using UnityEngine.Events;

// Launches along transform.up
[RequireComponent(typeof(Collider2D))]
public class BouncePad2D : MonoBehaviour
{
    [Header("Launch")]
    [SerializeField] private float launchSpeed = 20f;
    [Tooltip("How much of the velocity running across the pad is kept. 1 = all of it, 0 = pure launch direction.")]
    [SerializeField, Range(0f, 1f)] private float keepTangentialVelocity = 1f;
    [SerializeField] private float controlLockTime = 0.1f;
    [SerializeField] private float retriggerCooldown = 0.15f;
    [SerializeField] private bool launchOtherRigidbodies = true;

    [Header("Feedback")]
    [SerializeField] private AudioClip bounceSound;
    [SerializeField] private UnityEvent onBounce;

    private float lastBounceTime = float.NegativeInfinity;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other) => TryBounce(other.attachedRigidbody);

    private void OnCollisionEnter2D(Collision2D collision) => TryBounce(collision.rigidbody);

    // Launch, keeping sideways momentum
    private void TryBounce(Rigidbody2D body)
    {
        if (body == null || body.bodyType != RigidbodyType2D.Dynamic)
        {
            return;
        }
        if (Time.time - lastBounceTime < retriggerCooldown)
        {
            return;
        }

        bool isPlayer = body.TryGetComponent(out PlayerController2D player);
        if (!isPlayer && !launchOtherRigidbodies)
        {
            return;
        }

        Vector2 up = transform.up;
        Vector2 current = isPlayer ? player.Velocity : body.linearVelocity;
        Vector2 tangent = current - Vector2.Dot(current, up) * up;
        Vector2 launch = up * launchSpeed + tangent * keepTangentialVelocity;

        if (isPlayer)
        {
            player.Launch(launch, controlLockTime);
        }
        else
        {
            body.linearVelocity = launch;
        }

        lastBounceTime = Time.time;
        AudioManager.PlaySfxAt(bounceSound, transform.position, 1f, 0.05f);
        onBounce?.Invoke();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.6f, 1f);
        Vector3 start = transform.position;
        Gizmos.DrawLine(start, start + transform.up * (launchSpeed * 0.1f));
    }
}
