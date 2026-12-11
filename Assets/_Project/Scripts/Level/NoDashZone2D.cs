using UnityEngine;

// No dashing while the player is inside this trigger
[RequireComponent(typeof(Collider2D))]
public class NoDashZone2D : MonoBehaviour
{
    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnDrawGizmos()
    {
        if (!TryGetComponent(out BoxCollider2D box))
        {
            return;
        }

        Gizmos.color = new Color(1f, 0.25f, 0.2f, 0.8f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.offset, box.size);
    }
}
