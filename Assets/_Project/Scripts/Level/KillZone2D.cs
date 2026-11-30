using UnityEngine;

// Pits, spikes, lasers
[RequireComponent(typeof(Collider2D))]
public class KillZone2D : MonoBehaviour
{
    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other) => TryKill(other);

    private void OnCollisionEnter2D(Collision2D collision) => TryKill(collision.collider);

    // Respawn player, reload scene if no CheckpointManager
    public static bool TryKill(Collider2D other)
    {
        Rigidbody2D body = other.attachedRigidbody;
        if (body == null || !body.TryGetComponent(out PlayerController2D player))
        {
            return false;
        }

        if (CheckpointManager.Instance != null)
        {
            CheckpointManager.Instance.Respawn(player);
        }
        else
        {
            Debug.LogWarning("No CheckpointManager in the scene, reloading the level instead.");
            SceneLoader.ReloadCurrentScene();
        }

        return true;
    }
}
