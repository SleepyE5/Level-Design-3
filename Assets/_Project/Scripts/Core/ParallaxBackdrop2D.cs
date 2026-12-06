using UnityEngine;

// Moves the background layers slower than the camera so it looks far away, clouds can drift too
public class ParallaxBackdrop2D : MonoBehaviour
{
    [SerializeField] private SpriteRenderer[] layers;
    [Tooltip("0 = moves with the camera, 1 = stays still in the world")]
    [SerializeField] private float[] factors;
    [Tooltip("How fast the layer slides by itself, used for the clouds")]
    [SerializeField] private float[] driftSpeeds;

    private Vector3[] basePositions;

    private void Awake()
    {
        basePositions = new Vector3[layers.Length];
        for (int i = 0; i < layers.Length; i++)
        {
            basePositions[i] = layers[i].transform.localPosition;
        }
    }

    private void LateUpdate()
    {
        float camX = transform.position.x;
        for (int i = 0; i < layers.Length; i++)
        {
            // loop back every sprite width so the strip never runs out
            float period = layers[i].sprite.bounds.size.x;
            float drift = driftSpeeds != null && i < driftSpeeds.Length ? driftSpeeds[i] * Time.time : 0f;
            float shift = -Mathf.Repeat(camX * factors[i] + drift, period);
            layers[i].transform.localPosition = basePositions[i] + new Vector3(shift, 0f, 0f);
        }
    }
}
