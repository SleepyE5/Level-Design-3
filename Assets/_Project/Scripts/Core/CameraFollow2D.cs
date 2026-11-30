using UnityEngine;

// Smooth follow with look-ahead. Narrower screens zoom out so the 16:9 view always fits.
public class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector2 offset = new Vector2(0f, 1.5f);
    [SerializeField] private float smoothTime = 0.15f;
    [SerializeField] private float lookAhead = 2f;
    [SerializeField] private float lookAheadSmoothing = 3f;

    [Header("Screen Fit")]
    [Tooltip("Orthographic size on a 16:9 screen. 0 uses the camera's own size.")]
    [SerializeField] private float referenceSize;
    [SerializeField] private float referenceAspect = 16f / 9f;

    private Vector3 velocity;
    private float currentLookAhead;
    private Rigidbody2D targetBody;
    private Camera cam;
    private float lastAspect;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam != null && referenceSize <= 0f)
        {
            referenceSize = cam.orthographicSize;
        }
        FitToScreen();
    }

    private void Start()
    {
        if (target == null)
        {
            PlayerController2D player = FindFirstObjectByType<PlayerController2D>();
            if (player != null)
            {
                target = player.transform;
            }
        }

        if (target != null)
        {
            targetBody = target.GetComponent<Rigidbody2D>();
            transform.position = GetTargetPosition();
        }
    }

    private void LateUpdate()
    {
        FitToScreen();
        if (target == null)
        {
            return;
        }

        float direction = targetBody != null && Mathf.Abs(targetBody.linearVelocity.x) > 0.5f ? Mathf.Sign(targetBody.linearVelocity.x) : 0f;
        currentLookAhead = Mathf.Lerp(currentLookAhead, direction * lookAhead, lookAheadSmoothing * Time.deltaTime);

        transform.position = Vector3.SmoothDamp(transform.position, GetTargetPosition(), ref velocity, smoothTime);
    }

    private void FitToScreen()
    {
        if (cam == null || !cam.orthographic || Mathf.Approximately(cam.aspect, lastAspect))
        {
            return;
        }
        // Keep the reference horizontal view visible on narrower screens.
        lastAspect = cam.aspect;
        cam.orthographicSize = cam.aspect < referenceAspect ? referenceSize * referenceAspect / cam.aspect : referenceSize;
    }

    // Snap straight to the target, e.g. after a respawn
    public void SnapToTarget()
    {
        if (target == null)
        {
            return;
        }
        velocity = Vector3.zero;
        transform.position = GetTargetPosition();
    }

    private Vector3 GetTargetPosition()
    {
        return new Vector3(target.position.x + offset.x + currentLookAhead, target.position.y + offset.y, transform.position.z);
    }
}
