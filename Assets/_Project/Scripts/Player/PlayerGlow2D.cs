using UnityEngine;
using UnityEngine.Rendering.Universal;

// Player light gets brighter as flow builds
public class PlayerGlow2D : MonoBehaviour
{
    [SerializeField] private Light2D glow;
    [SerializeField] private PlayerController2D player;
    [SerializeField] private float idleIntensity = 0.5f;
    [SerializeField] private float fullFlowIntensity = 1.4f;

    private void Update()
    {
        glow.intensity = Mathf.Lerp(idleIntensity, fullFlowIntensity, player.CurrentFlow);
    }
}
