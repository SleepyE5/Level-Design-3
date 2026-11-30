using System;
using System.Collections.Generic;
using UnityEngine;

// Plays beat notes and fades in music layers as the city blooms
public class SymphonyConductor : MonoBehaviour
{
    [Serializable]
    private class MusicLayer
    {
        [SerializeField] private AudioSource source;
        [Tooltip("Blooms needed before this layer fades in.")]
        [SerializeField] private int bloomsNeeded;
        [SerializeField, Range(0f, 1f)] private float volume = 0.8f;

        public AudioSource Source => source;
        public int BloomsNeeded => bloomsNeeded;
        public float Volume => volume;
    }

    [Header("Notes")]
    [Tooltip("Semitones from the root for each step. Default is a major pentatonic scale.")]
    [SerializeField] private int[] scale = { 0, 2, 4, 7, 9 };
    [Tooltip("Root note in Hz. 261.63 = middle C.")]
    [SerializeField] private float rootFrequency = 261.63f;
    [Tooltip("Optional recorded notes, one per step. Leave empty to use the built-in tone.")]
    [SerializeField] private AudioClip[] noteClips;
    [SerializeField, Range(0f, 1f)] private float noteVolume = 0.5f;
    [SerializeField] private float toneLength = 0.7f;

    [Header("Music Layers")]
    [Tooltip("Looping stems that all start together. Each fades in once enough of the city has bloomed.")]
    [SerializeField] private MusicLayer[] layers;
    [SerializeField] private float layerFadeSpeed = 0.5f;

    public static event Action<int> OnBeat;
    public static event Action<int> OnBloomCountChanged;

    public int BloomCount { get; private set; }

    private static SymphonyConductor instance;
    private AudioSource noteSource;
    private readonly Dictionary<int, AudioClip> toneCache = new Dictionary<int, AudioClip>();

    // Finds the scene's conductor or makes one
    public static SymphonyConductor Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<SymphonyConductor>();
            }
            if (instance == null)
            {
                instance = new GameObject("SymphonyConductor").AddComponent<SymphonyConductor>();
            }
            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        OnBeat = null;
        OnBloomCountChanged = null;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this);
            return;
        }
        instance = this;

        noteSource = gameObject.AddComponent<AudioSource>();
        noteSource.playOnAwake = false;

        if (layers == null)
        {
            return;
        }
        // Start all stems together so fading in later layers keeps them in sync.
        foreach (MusicLayer layer in layers)
        {
            if (layer.Source == null)
            {
                continue;
            }
            layer.Source.loop = true;
            layer.Source.volume = 0f;
            if (layer.Source.clip != null && !layer.Source.isPlaying)
            {
                layer.Source.Play();
            }
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void Update()
    {
        if (layers == null)
        {
            return;
        }
        foreach (MusicLayer layer in layers)
        {
            if (layer.Source == null)
            {
                continue;
            }
            float target = BloomCount >= layer.BloomsNeeded ? layer.Volume * GameSettings.MusicVolume : 0f;
            layer.Source.volume = Mathf.MoveTowards(layer.Source.volume, target, layerFadeSpeed * Time.unscaledDeltaTime);
        }
    }

    public void PlayNote(int note, AudioClip clipOverride = null, float volumeScale = 1f)
    {
        AudioClip clip = clipOverride;
        if (clip == null && noteClips != null && noteClips.Length > 0)
        {
            clip = noteClips[Mod(note, noteClips.Length)];
        }
        if (clip == null)
        {
            clip = GetTone(note);
        }

        noteSource.PlayOneShot(clip, noteVolume * volumeScale * GameSettings.SfxVolume);
        OnBeat?.Invoke(note);
    }

    public void RegisterBloom()
    {
        BloomCount++;
        OnBloomCountChanged?.Invoke(BloomCount);
    }

    // Soft plucked tone so beats work before real sounds are added
    private AudioClip GetTone(int note)
    {
        if (toneCache.TryGetValue(note, out AudioClip cached))
        {
            return cached;
        }

        int steps = Mathf.Max(1, scale.Length);
        int octave = Mathf.FloorToInt(note / (float)steps);
        int semitones = (scale.Length > 0 ? scale[Mod(note, steps)] : 0) + 12 * octave;
        float frequency = rootFrequency * Mathf.Pow(2f, semitones / 12f);

        const int sampleRate = 44100;
        int length = Mathf.Max(1, Mathf.RoundToInt(toneLength * sampleRate));
        float[] data = new float[length];
        for (int i = 0; i < length; i++)
        {
            float t = i / (float)sampleRate;
            float envelope = Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * 6f);
            float phase = 2f * Mathf.PI * frequency * t;
            data[i] = (Mathf.Sin(phase) + 0.3f * Mathf.Sin(phase * 2f) + 0.1f * Mathf.Sin(phase * 3f)) * envelope * 0.5f;
        }

        AudioClip clip = AudioClip.Create("Note " + note, length, 1, sampleRate, false);
        clip.SetData(data, 0);
        toneCache[note] = clip;
        return clip;
    }

    private static int Mod(int value, int count) => ((value % count) + count) % count;
}
