using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Turns a piece of the city green when Mother Nature reaches it
public class Bloomable2D : MonoBehaviour
{
    [SerializeField] private SpriteRenderer[] renderers;
    [SerializeField] private Color dormantColor = new Color(0.75f, 0.75f, 0.78f);
    [SerializeField] private Color bloomColor = new Color(0.55f, 1f, 0.5f);
    [SerializeField] private float bloomTime = 0.5f;
    [Tooltip("Bloom as soon as the player touches it. Turn off to bloom only from code or events.")]
    [SerializeField] private bool bloomOnTouch = true;
    [Tooltip("Objects switched on once bloomed, like vines or flowers.")]
    [SerializeField] private GameObject[] showWhenBloomed;
    [SerializeField] private UnityEvent onBloom;

    public bool IsBloomed { get; private set; }

    private void Awake()
    {
        if (renderers == null || renderers.Length == 0)
        {
            renderers = GetComponentsInChildren<SpriteRenderer>();
        }

        SetColor(dormantColor);
        SetShown(false);
    }

    private void OnCollisionEnter2D(Collision2D collision) => TryTouch(collision.rigidbody);

    private void OnTriggerEnter2D(Collider2D other) => TryTouch(other.attachedRigidbody);

    private void TryTouch(Rigidbody2D body)
    {
        if (bloomOnTouch && body != null && body.TryGetComponent(out PlayerController2D _))
        {
            Bloom();
        }
    }

    public void Bloom()
    {
        if (IsBloomed)
        {
            return;
        }

        IsBloomed = true;
        SetShown(true);
        StartCoroutine(FadeTo(bloomColor));
        SymphonyConductor.Instance.RegisterBloom();
        onBloom?.Invoke();
    }

    private IEnumerator FadeTo(Color target)
    {
        Color start = renderers.Length > 0 ? renderers[0].color : target;
        for (float t = 0f; t < bloomTime; t += Time.deltaTime)
        {
            SetColor(Color.Lerp(start, target, t / bloomTime));
            yield return null;
        }
        SetColor(target);
    }

    private void SetColor(Color color)
    {
        foreach (SpriteRenderer r in renderers)
        {
            if (r != null)
            {
                r.color = color;
            }
        }
    }

    private void SetShown(bool shown)
    {
        if (showWhenBloomed == null)
        {
            return;
        }
        foreach (GameObject go in showWhenBloomed)
        {
            if (go != null)
            {
                go.SetActive(shown);
            }
        }
    }
}
