using System;
using System.Collections.Generic;
using UnityEngine;

// One per level scene
public class CheckpointManager : MonoBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    [SerializeField] private PlayerController2D player;
    [Tooltip("Spawn used before any checkpoint is reached. Defaults to where the player starts.")]
    [SerializeField] private Transform levelStart;
    [Tooltip("Restart timed hazards and moving platforms from the top of their cycle on respawn, so every attempt at a timing section is identical.")]
    [SerializeField] private bool restartCyclesOnRespawn = true;
    [SerializeField] private bool onlyMoveForward = true;

    public event Action<Checkpoint2D> OnCheckpointActivated;
    public event Action OnPlayerRespawned;

    public Checkpoint2D ActiveCheckpoint { get; private set; }
    public int RespawnCount { get; private set; }
    public PlayerController2D Player => player;

    private readonly List<IResettable> resettables = new List<IResettable>();
    private Vector2 fallbackSpawn;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Only one CheckpointManager per scene. Removing the duplicate.", this);
            Destroy(this);
            return;
        }

        Instance = this;

        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController2D>();
        }

        if (levelStart != null)
        {
            fallbackSpawn = levelStart.position;
        }
        else if (player != null)
        {
            fallbackSpawn = player.transform.position;
        }
        else
        {
            fallbackSpawn = transform.position;
        }
    }

    // Find all resettable objects
    private void Start()
    {
        foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (behaviour is IResettable resettable)
            {
                Register(resettable);
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void Register(IResettable resettable)
    {
        if (!resettables.Contains(resettable))
        {
            resettables.Add(resettable);
        }
    }

    public void Unregister(IResettable resettable) => resettables.Remove(resettable);

    // Set new respawn point
    public void Activate(Checkpoint2D checkpoint)
    {
        if (checkpoint == ActiveCheckpoint)
        {
            return;
        }
        if (onlyMoveForward && ActiveCheckpoint != null && checkpoint.Order < ActiveCheckpoint.Order)
        {
            return;
        }

        if (ActiveCheckpoint != null)
        {
            ActiveCheckpoint.SetVisualState(false);
        }

        ActiveCheckpoint = checkpoint;
        checkpoint.SetVisualState(true);
        OnCheckpointActivated?.Invoke(checkpoint);
    }

    // Reset level objects and move player to checkpoint
    public void Respawn(PlayerController2D target = null)
    {
        target = target != null ? target : player;
        if (target == null)
        {
            return;
        }

        if (restartCyclesOnRespawn)
        {
            CycleClock.Restart();
        }

        for (int i = resettables.Count - 1; i >= 0; i--)
        {
            // Prune destroyed Unity objects before resetting the remaining level objects.
            if (resettables[i] is UnityEngine.Object obj && obj == null)
            {
                resettables.RemoveAt(i);
            }
            else
            {
                resettables[i].ResetState();
            }
        }

        Vector2 spawn = ActiveCheckpoint != null ? ActiveCheckpoint.SpawnPosition : fallbackSpawn;
        target.RespawnAt(spawn);

        RespawnCount++;
        OnPlayerRespawned?.Invoke();
    }
}
