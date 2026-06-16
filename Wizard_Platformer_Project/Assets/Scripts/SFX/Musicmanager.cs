using UnityEngine;

/// <summary>
/// MusicManager: Attach to the Main Camera.
/// Plays looping background music for the scene.
/// Survives scene loads via DontDestroyOnLoad.
///
/// SETUP:
///   1. Select Main Camera in Hierarchy
///   2. Add Component → MusicManager
///   3. Drag your background music WAV/OGG into the Music clip field
///   4. Adjust Volume (default 0.35 so SFX sit above it)
///   5. Press Play — music starts automatically and loops forever
/// </summary>
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    [Header("Background Music")]
    [Tooltip("Drag your looping background music clip here.")]
    public AudioClip musicClip;

    [Range(0f, 1f)]
    [Tooltip("Music volume — keep below 0.5 so SFX sit above it.")]
    public float volume = 0.35f;

    [Tooltip("Start playing immediately on scene load.")]
    public bool playOnStart = true;

    private AudioSource _source;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _source = gameObject.AddComponent<AudioSource>();
        _source.clip = musicClip;
        _source.loop = true;
        _source.volume = volume;
        _source.playOnAwake = false;
        _source.spatialBlend = 0f; // 2D — not positional
    }

    private void Start()
    {
        if (playOnStart && musicClip != null)
            _source.Play();
    }

    // -----------------------------------------------------------------------
    // Public API — call these from any script if needed
    // -----------------------------------------------------------------------

    /// <summary>Swap to a different music clip (e.g. boss fight music).</summary>
    public void PlayClip(AudioClip clip, float fadeVolume = 0.35f)
    {
        if (clip == null) return;
        _source.Stop();
        _source.clip = clip;
        _source.volume = fadeVolume;
        _source.Play();
    }

    /// <summary>Stop music.</summary>
    public void Stop() => _source.Stop();

    /// <summary>Pause music.</summary>
    public void Pause() => _source.Pause();

    /// <summary>Resume after pause.</summary>
    public void Resume() => _source.UnPause();

    /// <summary>Set volume at runtime.</summary>
    public void SetVolume(float v) => _source.volume = Mathf.Clamp01(v);
}