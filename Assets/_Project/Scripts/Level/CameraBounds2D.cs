using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class CameraBounds2D : MonoBehaviour
{
    [Tooltip("Higher-priority bounds take over where zones overlap.")]
    [SerializeField] private int priority;

    private static readonly List<CameraBounds2D> activeBounds = new List<CameraBounds2D>();
    private BoxCollider2D box;

    public int Priority => priority;
    public Bounds Bounds => box.bounds;
    internal static IReadOnlyList<CameraBounds2D> ActiveBounds => activeBounds;

    private void OnEnable()
    {
        box = GetComponent<BoxCollider2D>();
        if (!activeBounds.Contains(this))
        {
            activeBounds.Add(this);
        }
    }

    private void OnDisable()
    {
        activeBounds.Remove(this);
    }

    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    public static CameraBounds2D FindForPosition(Vector2 position, CameraBounds2D current)
    {
        CameraBounds2D best = current != null && current.Contains(position) ? current : null;
        foreach (CameraBounds2D candidate in activeBounds)
        {
            if (candidate != null && candidate.Contains(position) &&
                (best == null || candidate.Priority > best.Priority))
            {
                best = candidate;
            }
        }

        return best;
    }

    internal bool Contains(Vector2 position)
    {
        if (!isActiveAndEnabled || box == null || !box.enabled)
        {
            return false;
        }

        Bounds bounds = box.bounds;
        return position.x >= bounds.min.x && position.x <= bounds.max.x &&
               position.y >= bounds.min.y && position.y <= bounds.max.y;
    }

    private void OnDrawGizmos()
    {
        BoxCollider2D collider = GetComponent<BoxCollider2D>();
        if (collider == null)
        {
            return;
        }

        // The camera is clamped to the world-aligned rectangle, including if this object is rotated.
        Bounds bounds = collider.bounds;
        Gizmos.color = new Color(0.25f, 0.8f, 1f, 1f);
        Gizmos.DrawWireCube(bounds.center, bounds.size);
    }
}
