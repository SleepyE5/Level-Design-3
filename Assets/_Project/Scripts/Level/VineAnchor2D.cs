using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Point Mother Nature can swing from once she has the vine power
public class VineAnchor2D : MonoBehaviour
{
    [SerializeField] private float range = 6f;
    [SerializeField] private UnityEvent onGrabbed;

    private static readonly List<VineAnchor2D> active = new List<VineAnchor2D>();

    public static IReadOnlyList<VineAnchor2D> Active => active;
    public float Range => range;
    public Vector2 Position => transform.position;

    private void OnEnable() => active.Add(this);

    private void OnDisable() => active.Remove(this);

    public void NotifyGrabbed() => onGrabbed?.Invoke();

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
