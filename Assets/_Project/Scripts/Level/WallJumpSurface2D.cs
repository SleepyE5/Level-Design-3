using UnityEngine;

// Wall the player slides down and jumps off, keeps the object on the layer PlayerController2D checks
[RequireComponent(typeof(Collider2D))]
public class WallJumpSurface2D : MonoBehaviour
{
    public const string WallLayerName = "ClimbableWall";

    private Collider2D col;
    private int wallLayer = -1;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        ApplyWallLayer();
    }

    private void Reset()
    {
        ApplyWallLayer();
    }

    private void OnValidate()
    {
#if UNITY_EDITOR
        // Unity doesn't allow layer changes inside OnValidate, so do it right after
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null)
            {
                ApplyWallLayer();
            }
        };
#endif
    }

    private int ResolveWallLayer()
    {
        if (wallLayer < 0)
        {
            wallLayer = LayerMask.NameToLayer(WallLayerName);
        }
        return wallLayer;
    }

    private void ApplyWallLayer()
    {
        int layer = ResolveWallLayer();
        if (layer < 0)
        {
            Debug.LogWarning($"{name}: no {WallLayerName} layer in Project Settings, the player cannot jump off this.", this);
            return;
        }

        if (gameObject.layer != layer)
        {
            gameObject.layer = layer;
        }
    }

    private void OnDrawGizmos()
    {
        int layer = ResolveWallLayer();
        if (layer < 0 || gameObject.layer != layer)
        {
            return;
        }

        Collider2D c = col != null ? col : GetComponent<Collider2D>();
        if (c == null)
        {
            return;
        }

        Gizmos.color = new Color(1f, 0.65f, 0.15f, 0.8f);
        Gizmos.matrix = transform.localToWorldMatrix;

        if (c is BoxCollider2D box)
        {
            Gizmos.DrawWireCube(box.offset, box.size);
        }
        else
        {
            Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
        }
    }
}
