using System.Collections;
using UnityEngine;

// Plays sound effects and music. Created on first use and kept between scenes.
public class AudioManager : MonoBehaviour
{
    [SerializeField] private int sfxVoices = 12;
    [SerializeField] private float defaultMusicFade = 1f;

    private static AudioManager instance;

    private AudioSource[] sfxSources;
    private AudioSource uiSource;
    private AudioSource[] musicSources;
    private int nextVoice;
    private int activeMusic;
    private float musicClipVolume = 1f;
    private Coroutine musicFade;

    public static AudioManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<AudioManager>();
                if (instance == null)
                {
                    instance = new GameObject("AudioManager").AddComponent<AudioManager>();
                }
            }
            return instance;
        }
    }

    public AudioClip CurrentMusic => musicSources[activeMusic].clip;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        sfxSources = new AudioSource[Mathf.Max(1, sfxVoices)];
        for (int i = 0; i < sfxSources.Length; i++)
            sfxSources[i] = CreateSource(false);

        // Menu sounds and music keep playing while the game is paused
        uiSource = CreateSource(false);
        uiSource.ignoreListenerPause = true;

        musicSources = new[] { CreateSource(true), CreateSource(true) };
        foreach (AudioSource source in musicSources)
            source.ignoreListenerPause = true;
    }

    private void OnEnable() => GameSettings.OnChanged += HandleSettingsChanged;

    private void OnDisable() => GameSettings.OnChanged -= HandleSettingsChanged;

    private AudioSource CreateSource(bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        return source;
    }

    public static void PlaySfx(AudioClip clip, float volume = 1f, float pitchVariation = 0f)
    {
        if (clip != null)
        {
            Instance.PlayOn(Instance.NextVoice(), clip, volume, pitchVariation);
        }
    }

    // Quieter the further it is from the camera
    public static void PlaySfxAt(AudioClip clip, Vector2 position, float volume = 1f, float pitchVariation = 0f, float audibleRange = 20f)
    {
        if (clip == null)
        {
            return;
        }
        Camera cam = Camera.main;
        if (cam != null)
        {
            float distance = Vector2.Distance(cam.transform.position, position);
            volume *= 1f - Mathf.Clamp01(distance / Mathf.Max(0.01f, audibleRange));
        }
        if (volume > 0.01f)
        {
            PlaySfx(clip, volume, pitchVariation);
        }
    }

    public static void PlayUi(AudioClip clip, float volume = 1f)
    {
        if (clip != null)
        {
            Instance.PlayOn(Instance.uiSource, clip, volume, 0f);
        }
    }

    public static void PlayMusic(AudioClip clip, float volume = 1f, float fadeTime = -1f)
    {
        AudioManager manager = Instance;
        if (fadeTime < 0f)
        {
            fadeTime = manager.defaultMusicFade;
        }
        if (clip == manager.CurrentMusic && manager.musicSources[manager.activeMusic].isPlaying)
        {
            manager.musicClipVolume = volume;
            manager.HandleSettingsChanged();
            return;
        }
        if (manager.musicFade != null)
        {
            manager.StopCoroutine(manager.musicFade);
        }
        manager.musicFade = manager.StartCoroutine(manager.CrossFade(clip, volume, fadeTime));
    }

    public static void StopMusic(float fadeTime = -1f) => PlayMusic(null, 1f, fadeTime);

    private AudioSource NextVoice()
    {
        AudioSource source = sfxSources[nextVoice];
        nextVoice = (nextVoice + 1) % sfxSources.Length;
        return source;
    }

    private void PlayOn(AudioSource source, AudioClip clip, float volume, float pitchVariation)
    {
        source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        source.PlayOneShot(clip, volume * GameSettings.SfxVolume);
    }

    private IEnumerator CrossFade(AudioClip clip, float volume, float fadeTime)
    {
        // Alternate sources so the current track can fade out while the next fades in.
        AudioSource from = musicSources[activeMusic];
        activeMusic = 1 - activeMusic;
        AudioSource to = musicSources[activeMusic];

        musicClipVolume = volume;
        to.clip = clip;
        to.volume = 0f;
        if (clip != null)
        {
            to.Play();
        }

        float startFrom = from.volume;
        float target = volume * GameSettings.MusicVolume;
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            float k = t / fadeTime;
            from.volume = Mathf.Lerp(startFrom, 0f, k);
            to.volume = Mathf.Lerp(0f, target, k);
            yield return null;
        }

        from.Stop();
        from.clip = null;
        to.volume = target;
        musicFade = null;
    }

    private void HandleSettingsChanged()
    {
        if (musicFade == null && musicSources != null)
        {
            musicSources[activeMusic].volume = musicClipVolume * GameSettings.MusicVolume;
        }
    }
}
