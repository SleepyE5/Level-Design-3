using UnityEngine;

// Per-level overrides, goes on LevelSystems
public class LevelSettings : MonoBehaviour
{
    [Tooltip("This level's copy of the movement profile. Leave empty to use the Player prefab's default.")]
    [SerializeField] private PlayerMovementProfile playerProfile;
    [SerializeField] private PlayerController2D player;

    private void Awake()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController2D>();
        }

        if (player != null && playerProfile != null)
        {
            player.SetProfile(playerProfile);
        }
    }
}
