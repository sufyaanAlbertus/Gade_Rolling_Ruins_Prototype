using System.Collections.Generic;
using Assets.Scripts.SFX;
using UnityEngine;

public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

    [System.Serializable]
    public class SoundEntry
    {
        public string key;
        public AudioClip clip;
        [Range(0f, 1f)]
        public float volume = 1f;
    }

    [Header("Sound Library")]
    public List<SoundEntry> soundEntries = new List<SoundEntry>();

    [Header("Audio Source (optional)")]
    public AudioSource audioSource;

    private SFXHashMap _sfxMap;
    private Dictionary<string, float> _volumeLookup = new Dictionary<string, float>();
    private bool _built = false;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // Build in Start — Inspector values are guaranteed assigned by now
        BuildHashMap();
    }

    public void BuildHashMap()
    {
        _sfxMap = new SFXHashMap(31);
        _volumeLookup = new Dictionary<string, float>();
        _built = false;

        if (soundEntries == null || soundEntries.Count == 0)
        {
            Debug.LogWarning("[SFXManager] No sound entries registered!");
            return;
        }

        int loaded = 0;
        foreach (SoundEntry entry in soundEntries)
        {
            if (string.IsNullOrEmpty(entry.key))
            {
                Debug.LogWarning("[SFXManager] Skipping entry with empty key.");
                continue;
            }
            if (entry.clip == null)
            {
                Debug.LogWarning($"[SFXManager] Key '{entry.key}' has no AudioClip assigned — skipping.");
                continue;
            }

            // Trim whitespace so Inspector typos don't break lookup
            string cleanKey = entry.key.Trim();
            _sfxMap.Put(cleanKey, entry.clip);
            _volumeLookup[cleanKey] = entry.volume;
            loaded++;
            Debug.Log($"[SFXManager] Registered '{cleanKey}' → {entry.clip.name}");
        }

        _built = loaded > 0;
        Debug.Log($"[SFXManager] HashMap built with {loaded}/{soundEntries.Count} sounds.");
        _sfxMap.PrintAll();
    }

    public void Play(string key)
    {
        if (string.IsNullOrEmpty(key)) return;

        if (!_built)
        {
            Debug.LogWarning("[SFXManager] HashMap not built yet — rebuilding now.");
            BuildHashMap();
        }

        string cleanKey = key.Trim();
        AudioClip clip = _sfxMap.Get(cleanKey);
        if (clip == null)
        {
            Debug.LogWarning($"[SFXManager] Play: key '{cleanKey}' not found. " +
                             $"Registered keys: {string.Join(", ", GetAllKeys())}");
            return;
        }

        float volume = _volumeLookup.ContainsKey(cleanKey) ? _volumeLookup[cleanKey] : 1f;

        if (audioSource != null)
            audioSource.PlayOneShot(clip, volume);
        else
            AudioSource.PlayClipAtPoint(clip,
                Camera.main != null ? Camera.main.transform.position : Vector3.zero,
                volume);
    }

    public void PlayAtPosition(string key, Vector3 position)
    {
        if (!_built) BuildHashMap();

        string cleanKey = key.Trim();
        AudioClip clip = _sfxMap.Get(cleanKey);
        if (clip == null) return;
        float volume = _volumeLookup.ContainsKey(cleanKey) ? _volumeLookup[cleanKey] : 1f;
        AudioSource.PlayClipAtPoint(clip, position, volume);
    }

    public bool HasSound(string key)
    {
        if (!_built) BuildHashMap();
        return _sfxMap.ContainsKey(key.Trim());
    }

    private List<string> GetAllKeys()
    {
        var keys = new List<string>(_volumeLookup.Keys);
        return keys;
    }
}