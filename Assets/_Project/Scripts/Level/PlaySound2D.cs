using UnityEngine;

// Plays a sound from a UnityEvent, e.g. a BouncePad's On Bounce or a crate's On Broken
public class PlaySound2D : MonoBehaviour
{
    [SerializeField] private AudioClip[] clips;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [SerializeField] private float pitchVariation = 0.05f;
    [SerializeField] private bool useDistance = true;

    public void Play()
    {
        if (clips == null || clips.Length == 0)
        {
            return;
        }
        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (useDistance)
        {
            AudioManager.PlaySfxAt(clip, transform.position, volume, pitchVariation);
        }
        else
        {
            AudioManager.PlaySfx(clip, volume, pitchVariation);
        }
    }
}
