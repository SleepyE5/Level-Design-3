using UnityEngine;

// Smooth follow with a little look-ahead in the direction of travel
public class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector2 offset = new Vector2(0f, 1.5f);
    [SerializeField] private float smoothTime = 0.15f;
    [SerializeField] private float lookAhead = 2f;
    [SerializeField] private float lookAheadSmoothing = 3f;

    private Vector3 velocity;
    private float currentLookAhead;
    private Rigidbody2D targetBody;

    private void Start()
    {
        if (target == null)
        {
            PlayerController2D player = FindFirstObjectByType<PlayerController2D>();
            if (player != null)
                target = player.transform;
        }

        if (target != null)
        {
            targetBody = target.GetComponent<Rigidbody2D>();
            transform.position = GetTargetPosition();
        }
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        float direction = targetBody != null && Mathf.Abs(targetBody.linearVelocity.x) > 0.5f ? Mathf.Sign(targetBody.linearVelocity.x) : 0f;
        currentLookAhead = Mathf.Lerp(currentLookAhead, direction * lookAhead, lookAheadSmoothing * Time.deltaTime);

        transform.position = Vector3.SmoothDamp(transform.position, GetTargetPosition(), ref velocity, smoothTime);
    }

    // Snap straight to the target, e.g. after a respawn
    public void SnapToTarget()
    {
        if (target == null)
            return;
        velocity = Vector3.zero;
        transform.position = GetTargetPosition();
    }

    private Vector3 GetTargetPosition()
    {
        return new Vector3(target.position.x + offset.x + currentLookAhead, target.position.y + offset.y, transform.position.z);
    }
}
