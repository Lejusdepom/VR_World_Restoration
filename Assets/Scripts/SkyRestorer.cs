using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Shifts the sky, fog, ambient light and sun from a dead/grey look to a blue/alive look
/// as DayManager.Progress goes 0 -> 1. The change eases in over Transition Duration.
/// </summary>
public class SkyRestorer : MonoBehaviour
{
    [Serializable]
    public class SkyColor
    {
        [Tooltip("Material colour property, e.g. _SkyTint (Procedural), _Tint (Cubemap/6 Sided), _SkyColor...")]
        public string property = "_SkyTint";
        public Color dead = new Color(0.5f, 0.5f, 0.53f);
        public Color alive = new Color(0.35f, 0.6f, 0.95f);
    }

    [Tooltip("Defaults to the scene's skybox. A copy is made, so the asset isn't modified.")]
    public Material skybox;
    public SkyColor[] skyColors = { new SkyColor() };

    [Header("Fog")]
    public bool controlFog = true;
    public Color fogDead = new Color(0.55f, 0.56f, 0.58f);
    public Color fogAlive = new Color(0.7f, 0.82f, 0.95f);

    [Header("Ambient (Environment Lighting Source must be Color)")]
    public bool controlAmbient = false;
    public Color ambientDead = new Color(0.4f, 0.4f, 0.42f);
    public Color ambientAlive = new Color(0.6f, 0.7f, 0.85f);

    [Header("Sun")]
    public Light sun;
    public Color sunDead = new Color(0.75f, 0.75f, 0.78f);
    public Color sunAlive = new Color(1f, 0.96f, 0.86f);
    public float sunIntensityDead = 0.6f;
    public float sunIntensityAlive = 1.2f;

    [Min(0f)] public float transitionDuration = 2f;

    Material skyInstance;
    float shown;

    void Awake()
    {
        Material source = skybox != null ? skybox : RenderSettings.skybox;
        if (source != null)
        {
            skyInstance = new Material(source);
            RenderSettings.skybox = skyInstance;
        }
        else
        {
            Debug.LogWarning("SkyRestorer: no skybox material found. Only fog/ambient/sun will change.", this);
        }
    }

    void OnEnable() => DayManager.DayChanged += OnDayChanged;
    void OnDisable() => DayManager.DayChanged -= OnDayChanged;

    void Start() => Apply(DayManager.Progress);

    void OnDayChanged(int day)
    {
        StopAllCoroutines();
        StartCoroutine(Transition(DayManager.Progress));
    }

    IEnumerator Transition(float target)
    {
        float start = shown;
        for (float t = 0f; t < transitionDuration; t += Time.deltaTime)
        {
            Apply(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / transitionDuration)));
            yield return null;
        }
        Apply(target);
    }

    void Apply(float t)
    {
        shown = t;

        if (skyInstance != null)
        {
            foreach (SkyColor c in skyColors)
            {
                if (skyInstance.HasProperty(c.property))
                    skyInstance.SetColor(c.property, Color.Lerp(c.dead, c.alive, t));
            }
        }

        if (controlFog) RenderSettings.fogColor = Color.Lerp(fogDead, fogAlive, t);
        if (controlAmbient) RenderSettings.ambientLight = Color.Lerp(ambientDead, ambientAlive, t);

        if (sun != null)
        {
            sun.color = Color.Lerp(sunDead, sunAlive, t);
            sun.intensity = Mathf.Lerp(sunIntensityDead, sunIntensityAlive, t);
        }
    }
}
