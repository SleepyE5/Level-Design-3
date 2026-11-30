using UnityEngine;
using UnityEngine.Events;

// Background wall the player can run along mid-air
[RequireComponent(typeof(Collider2D))]
public class WallRunSurface2D : MonoBehaviour
{
    [SerializeField] private UnityEvent onWallRunStarted;

    private Collider2D col;

    public Vector2 RunAxis
    {
        get
        {
            Vector2 axis = transform.TransformVector(Vector2.right).normalized;
            return axis.x < 0f ? -axis : axis;
        }
    }

    public float DistanceAboveBottom(Vector2 position, Vector2 up)
    {
        if (col is BoxCollider2D box)
        {
            float bottomSide = Vector2.Dot(transform.TransformVector(Vector2.up), up) >= 0f ? -1f : 1f;
            Vector2 bottom = transform.TransformPoint(box.offset + Vector2.up * (box.size.y * 0.5f * bottomSide));
            return Vector2.Dot(position - bottom, up);
        }

        Bounds bounds = col.bounds;
        float bottomProjection = Vector2.Dot(bounds.center, up)
            - Mathf.Abs(up.x) * bounds.extents.x - Mathf.Abs(up.y) * bounds.extents.y;
        return Vector2.Dot(position, up) - bottomProjection;
    }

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
        {
            player.EnterWallRunSurface(this);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent(out PlayerController2D player))
        {
            player.ExitWallRunSurface(this);
        }
    }

    public void NotifyWallRunStarted() => onWallRunStarted?.Invoke();

    private void OnDrawGizmos()
    {
        if (!TryGetComponent(out BoxCollider2D box))
        {
            return;
        }

        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.6f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.offset, box.size);
    }
}
