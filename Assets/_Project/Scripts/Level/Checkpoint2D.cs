using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider2D))]
public class Checkpoint2D : MonoBehaviour
{
    [Tooltip("Higher numbers are further into the level. Touching a lower one won't move the respawn back.")]
    [SerializeField] private int order;
    [Tooltip("Where the player reappears. Defaults to this object's position.")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private string displayName = "Checkpoint";

    [Header("Visuals")]
    [SerializeField] private GameObject activeVisual;
    [SerializeField] private GameObject inactiveVisual;
    [Tooltip("Played once on the active visual's sprite when reached; it stays on the last frame.")]
    [SerializeField] private Sprite[] activateFrames;
    [SerializeField] private float activateFramesPerSecond = 12f;
    [SerializeField] private AudioClip activateSound;
    [SerializeField] private UnityEvent onActivated;

    public int Order => order;
    public string DisplayName => displayName;
    public Vector2 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Awake()
    {
        SetVisualState(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.attachedRigidbody == null || !other.attachedRigidbody.TryGetComponent(out PlayerController2D _))
        {
            return;
        }

        if (CheckpointManager.Instance != null)
        {
            CheckpointManager.Instance.Activate(this);
        }
    }

    // Toggle active visuals
    public void SetVisualState(bool active)
    {
        if (activeVisual != null)
        {
            activeVisual.SetActive(active);
        }
        if (inactiveVisual != null)
        {
            inactiveVisual.SetActive(!active);
        }
        if (active)
        {
            AudioManager.PlaySfx(activateSound);
            onActivated?.Invoke();
            if (activateFrames != null && activateFrames.Length > 0 && activeVisual != null && isActiveAndEnabled
                && activeVisual.TryGetComponent(out SpriteRenderer activeSprite))
            {
                StartCoroutine(PlayActivateFrames(activeSprite));
            }
        }
    }

    private System.Collections.IEnumerator PlayActivateFrames(SpriteRenderer target)
    {
        var wait = new WaitForSeconds(1f / Mathf.Max(1f, activateFramesPerSecond));
        foreach (Sprite frame in activateFrames)
        {
            target.sprite = frame;
            yield return wait;
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 1f, 0.5f);
        Gizmos.DrawWireSphere(SpawnPosition, 0.3f);
    }
}
