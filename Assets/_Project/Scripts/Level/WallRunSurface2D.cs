using UnityEngine;
using UnityEngine.Events;

// Background wall the player can run along mid-air
[RequireComponent(typeof(Collider2D))]
public class WallRunSurface2D : MonoBehaviour
{
    [SerializeField] private UnityEvent onWallRunStarted;

    private Collider2D col;

    public Bounds Bounds => col.bounds;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
    }

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent(out PlayerController2D player))
            player.EnterWallRunSurface(this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent(out PlayerController2D player))
            player.ExitWallRunSurface(this);
    }

    public void NotifyWallRunStarted() => onWallRunStarted?.Invoke();

    private void OnDrawGizmos()
    {
        if (!TryGetComponent(out BoxCollider2D box))
            return;

        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.6f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.offset, box.size);
    }
}
