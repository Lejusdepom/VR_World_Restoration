using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EnvironmentMusicController : MonoBehaviour
{
    const string StormClipPath = "Audio/StormAmbience";
    const string ForestClipPath = "Audio/ForestBirdsong";
    const float RestoredHealthThreshold = 0.6f;
    const float CrossfadeDuration = 4f;
    const float MusicVolume = 0.45f;

    static EnvironmentMusicController instance;

    readonly AudioSource[] sources = new AudioSource[2];
    AudioClip stormClip;
    AudioClip forestClip;
    int activeSource = -1;
    int activeTrack = -1;
    Coroutine crossfade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateIfNeeded()
    {
        if (instance != null) return;

        GameObject controller = new GameObject(nameof(EnvironmentMusicController));
        controller.AddComponent<EnvironmentMusicController>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        stormClip = Resources.Load<AudioClip>(StormClipPath);
        forestClip = Resources.Load<AudioClip>(ForestClipPath);

        if (stormClip == null)
            Debug.LogError($"EnvironmentMusicController: missing Resources/{StormClipPath} audio clip.", this);
        if (forestClip == null)
            Debug.LogError($"EnvironmentMusicController: missing Resources/{ForestClipPath} audio clip.", this);

        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            sources[i] = source;
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnvironmentHealth.Changed += OnEnvironmentHealthChanged;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        EnvironmentHealth.Changed -= OnEnvironmentHealthChanged;
    }

    void Start() => UpdateTrackForScene(SceneManager.GetActiveScene());

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => UpdateTrackForScene(scene);

    void OnEnvironmentHealthChanged(float health)
    {
        if (!IsMenuScene(SceneManager.GetActiveScene().name))
            SetTrack(health >= RestoredHealthThreshold ? 1 : 0);
    }

    void UpdateTrackForScene(Scene scene)
    {
        bool menu = IsMenuScene(scene.name);
        SetTrack(menu || EnvironmentHealth.Value >= RestoredHealthThreshold ? 1 : 0);
    }

    static bool IsMenuScene(string sceneName)
        => sceneName.IndexOf("menu", StringComparison.OrdinalIgnoreCase) >= 0;

    void SetTrack(int track)
    {
        AudioClip clip = track == 0 ? stormClip : forestClip;
        if (clip == null) return;
        if (track == activeTrack && activeSource >= 0 && sources[activeSource].isPlaying) return;

        int nextSourceIndex = activeSource == 0 ? 1 : 0;
        AudioSource next = sources[nextSourceIndex];
        AudioSource previous = activeSource >= 0 ? sources[activeSource] : null;

        if (crossfade != null)
            StopCoroutine(crossfade);

        next.Stop();
        next.clip = clip;
        next.volume = 0f;
        next.Play();

        activeSource = nextSourceIndex;
        activeTrack = track;
        crossfade = StartCoroutine(Crossfade(previous, next));
    }

    IEnumerator Crossfade(AudioSource previous, AudioSource next)
    {
        float previousVolume = previous != null ? previous.volume : 0f;
        if (CrossfadeDuration <= 0f)
        {
            next.volume = MusicVolume;
            if (previous != null) previous.Stop();
            yield break;
        }

        for (float elapsed = 0f; elapsed < CrossfadeDuration; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / CrossfadeDuration);
            next.volume = MusicVolume * t;
            if (previous != null) previous.volume = previousVolume * (1f - t);
            yield return null;
        }

        next.volume = MusicVolume;
        if (previous != null)
        {
            previous.Stop();
            previous.clip = null;
            previous.volume = 0f;
        }

        crossfade = null;
    }
}
