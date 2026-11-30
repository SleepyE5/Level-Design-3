using UnityEngine;

// Starts this scene's music. The same clip keeps playing across scenes without restarting.
public class LevelMusic : MonoBehaviour
{
    [SerializeField] private AudioClip music;
    [SerializeField, Range(0f, 1f)] private float volume = 0.7f;
    [SerializeField] private float fadeTime = 1f;
    [SerializeField] private bool stopIfEmpty;

    private void Start()
    {
        if (music != null)
        {
            AudioManager.PlayMusic(music, volume, fadeTime);
        }
        else if (stopIfEmpty)
        {
            AudioManager.StopMusic(fadeTime);
        }
    }
}
