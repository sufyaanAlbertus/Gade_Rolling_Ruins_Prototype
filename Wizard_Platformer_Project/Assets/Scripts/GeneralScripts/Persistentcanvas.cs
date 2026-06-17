using UnityEngine;

/// <summary>
/// PersistentCanvas: Attach to the Canvas that holds LoadingPanel.
/// Keeps the Canvas alive across all scene loads.
/// Destroys duplicate Canvases if scene reloads create a second one.
///
/// SETUP:
///   1. Attach this to your LoadingCanvas GameObject
///      (the Canvas that contains LoadingPanel)
///   2. That's it — the Canvas now persists across all scenes
/// </summary>
public class PersistentCanvas : MonoBehaviour
{
    private static PersistentCanvas _instance;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }
}