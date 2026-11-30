using UnityEngine;

// Smooth follow with look-ahead. Narrower screens zoom out so the 16:9 view always fits.
public class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector2 offset = new Vector2(0f, 1.5f);
    [SerializeField] private float smoothTime = 0.15f;
    [SerializeField] private float lookAhead = 2f;
    [SerializeField] private float lookAheadSmoothing = 3f;

    [Header("Camera Bounds")]
    [Tooltip("Distance inside overlapping zones over which their camera limits blend.")]
    [SerializeField, Min(0.01f)] private float boundaryBlendDistance = 4f;

    [Header("Screen Fit")]
    [Tooltip("Orthographic size on a 16:9 screen. 0 uses the camera's own size.")]
    [SerializeField] private float referenceSize;
    [SerializeField] private float referenceAspect = 16f / 9f;

    private Vector3 velocity;
    private float currentLookAhead;
    private Rigidbody2D targetBody;
    private Camera cam;
    private float lastAspect;
    private CameraBounds2D activeBounds;
    private bool warnedAboutBounds;
    private bool warnedAboutProjection;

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
            SnapToTarget();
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

        UpdateBounds();
        Vector3 desiredPosition = ClampToBounds(GetTargetPosition());
        // Smooth toward the new limit rather than snapping when zones have different edges.
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);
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
        UpdateBounds();
        transform.position = ClampToBounds(GetTargetPosition());
    }

    private void UpdateBounds()
    {
        CameraBounds2D next = CameraBounds2D.FindForPosition(target.position, activeBounds);
        if (next != activeBounds)
        {
            activeBounds = next;
            warnedAboutBounds = false;
            warnedAboutProjection = false;
        }
    }

    private Vector3 ClampToBounds(Vector3 position)
    {
        if (activeBounds == null || cam == null)
        {
            return position;
        }

        if (!cam.orthographic)
        {
            if (!warnedAboutProjection)
            {
                Debug.LogWarning("Camera bounds require an orthographic camera.", this);
                warnedAboutProjection = true;
            }
            return position;
        }

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector3 right = cam.transform.right;
        Vector3 up = cam.transform.up;
        float extentX = Mathf.Abs(right.x) * halfWidth + Mathf.Abs(up.x) * halfHeight;
        float extentY = Mathf.Abs(right.y) * halfWidth + Mathf.Abs(up.y) * halfHeight;
        Bounds bounds = activeBounds.Bounds;
        bool tooSmall = bounds.size.x < extentX * 2f || bounds.size.y < extentY * 2f;
        if (tooSmall && !warnedAboutBounds)
        {
            Debug.LogWarning("Camera bounds are smaller than the camera view. Enlarge the zone to hide everything outside it.", activeBounds);
        }
        warnedAboutBounds = tooSmall;

        Vector3 fallback = ClampPosition(position, bounds, extentX, extentY);
        Vector3 weightedPosition = Vector3.zero;
        float totalWeight = 0f;
        Vector2 targetPosition = target.position;

        // Blend equally important overlapping zones as the player crosses their edges.
        foreach (CameraBounds2D zone in CameraBounds2D.ActiveBounds)
        {
            if (zone == null || zone.Priority != activeBounds.Priority || !zone.Contains(targetPosition))
            {
                continue;
            }

            Bounds zoneBounds = zone.Bounds;
            float horizontalDepth = Mathf.Min(targetPosition.x - zoneBounds.min.x, zoneBounds.max.x - targetPosition.x);
            float verticalDepth = Mathf.Min(targetPosition.y - zoneBounds.min.y, zoneBounds.max.y - targetPosition.y);
            float edgeDistance = Mathf.Min(horizontalDepth, verticalDepth);
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edgeDistance / Mathf.Max(0.01f, boundaryBlendDistance)));
            weightedPosition += ClampPosition(position, zoneBounds, extentX, extentY) * weight;
            totalWeight += weight;
        }

        return totalWeight > 0.0001f ? weightedPosition / totalWeight : fallback;
    }

    private static Vector3 ClampPosition(Vector3 position, Bounds bounds, float extentX, float extentY)
    {
        position.x = bounds.size.x < extentX * 2f ? bounds.center.x :
            Mathf.Clamp(position.x, bounds.min.x + extentX, bounds.max.x - extentX);
        position.y = bounds.size.y < extentY * 2f ? bounds.center.y :
            Mathf.Clamp(position.y, bounds.min.y + extentY, bounds.max.y - extentY);
        return position;
    }

    private Vector3 GetTargetPosition()
    {
        return new Vector3(target.position.x + offset.x + currentLookAhead, target.position.y + offset.y, transform.position.z);
    }
}
