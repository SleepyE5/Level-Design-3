using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Does something when the player walks in, or presses interact inside it.
// Shows text, turns objects on or off, plays a sound and fires an event for anything else.
[RequireComponent(typeof(Collider2D))]
public class EventTrigger2D : MonoBehaviour, IResettable
{
    private enum Activation
    {
        OnEnter,
        OnInteract
    }

    [Header("When")]
    [SerializeField] private Activation activation = Activation.OnEnter;
    [SerializeField] private KeyCode interactKey = KeyCode.F;
    [SerializeField] private KeyCode interactButton = KeyCode.JoystickButton3;
    [SerializeField] private string interactPrompt = "Press F";
    [SerializeField] private bool triggerOnce = true;
    [SerializeField] private float delay;
    [SerializeField] private bool resetOnRespawn;

    [Header("Text")]
    [SerializeField, TextArea(2, 4)] private string[] messages;
    [SerializeField] private float secondsPerMessage = 3f;
    [SerializeField] private bool freezePlayerWhileText;

    [Header("Objects")]
    [SerializeField] private GameObject[] enableObjects;
    [SerializeField] private GameObject[] disableObjects;

    [Header("Audio")]
    [SerializeField] private AudioClip sound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;

    [Header("Events")]
    [SerializeField] private UnityEvent onTriggered;
    [SerializeField] private UnityEvent onPlayerEnter;
    [SerializeField] private UnityEvent onPlayerExit;

    private PlayerController2D playerInside;
    private bool used;
    private Coroutine running;
    private PlayerController2D frozenPlayer;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Update()
    {
        if (activation != Activation.OnInteract || playerInside == null || !CanFire())
        {
            return;
        }
        if (Input.GetKeyDown(interactKey) || Input.GetKeyDown(interactButton))
        {
            Fire();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!TryGetPlayer(other, out PlayerController2D player))
        {
            return;
        }
        playerInside = player;
        onPlayerEnter?.Invoke();

        if (activation == Activation.OnEnter)
        {
            if (CanFire())
            {
                Fire();
            }
        }
        else if (CanFire() && ScreenMessageUI.Instance != null)
        {
            ScreenMessageUI.Instance.ShowPrompt(interactPrompt, this);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!TryGetPlayer(other, out PlayerController2D player) || player != playerInside)
        {
            return;
        }
        playerInside = null;
        onPlayerExit?.Invoke();
        if (ScreenMessageUI.Instance != null)
        {
            ScreenMessageUI.Instance.HidePrompt(this);
        }
    }

    public void Fire()
    {
        if (!CanFire())
        {
            return;
        }
        used = true;
        if (ScreenMessageUI.Instance != null)
        {
            ScreenMessageUI.Instance.HidePrompt(this);
        }
        running = StartCoroutine(Run());
    }

    public void ResetState()
    {
        if (!resetOnRespawn)
        {
            return;
        }
        if (running != null)
        {
            StopCoroutine(running);
        }
        running = null;
        used = false;
        playerInside = null;
        Unfreeze();
    }

    private void OnDisable() => Unfreeze();

    private void Unfreeze()
    {
        if (frozenPlayer != null)
        {
            // Restore the captured player's input even if they leave the trigger before the text ends.
            frozenPlayer.InputEnabled = true;
        }
        frozenPlayer = null;
    }

    private static void SetActive(GameObject[] objects, bool active)
    {
        if (objects == null)
        {
            return;
        }
        foreach (GameObject obj in objects)
            if (obj != null)
            {
                obj.SetActive(active);
            }
    }

    private bool CanFire() => !(triggerOnce && used) && running == null;

    private IEnumerator Run()
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        SetActive(enableObjects, true);
        SetActive(disableObjects, false);

        if (sound != null)
        {
            AudioManager.PlaySfx(sound, soundVolume);
        }

        onTriggered?.Invoke();

        bool hasText = messages != null && messages.Length > 0 && ScreenMessageUI.Instance != null;
        if (hasText)
        {
            ScreenMessageUI.Instance.Show(messages, secondsPerMessage);
            if (freezePlayerWhileText)
            {
                PlayerController2D player = playerInside != null ? playerInside : FindAnyObjectByType<PlayerController2D>();
                if (player != null)
                {
                    frozenPlayer = player;
                    player.InputEnabled = false;
                    yield return new WaitForSeconds(secondsPerMessage * messages.Length);
                    Unfreeze();
                }
            }
        }

        running = null;

        // Re-show the prompt for repeatable interact triggers
        if (activation == Activation.OnInteract && playerInside != null && CanFire() && ScreenMessageUI.Instance != null)
        {
            ScreenMessageUI.Instance.ShowPrompt(interactPrompt, this);
        }
    }

    private static bool TryGetPlayer(Collider2D other, out PlayerController2D player)
    {
        player = null;
        return other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent(out player);
    }

    private void OnDrawGizmos()
    {
        if (!TryGetComponent(out BoxCollider2D box))
        {
            return;
        }
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.5f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.offset, box.size);
    }
}
