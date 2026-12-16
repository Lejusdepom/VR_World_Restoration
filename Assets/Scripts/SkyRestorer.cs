using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Shifts the sky, fog, ambient light and sun from a dead/grey look to a lush/blue look
/// as EnvironmentHealth.Value goes 0 -> 1. The change eases in over Transition Duration.
///
/// Skybox/Cubemap skies work automatically: a copy using the same cubemap but with a Saturation
/// control is created at runtime (CubemapDesaturate.shader must be inside a folder named Resources).
/// Other skybox shaders can be driven through the Sky Colors / Sky Floats lists.
/// </summary>
public class SkyRestorer : MonoBehaviour
{
    [Serializable]
    public class SkyColor
    {
        public string property = "_SkyTint";
        public Color dead = new Color(0.5f, 0.5f, 0.5f);
        public Color alive = new Color(0.5f, 0.5f, 0.5f);
    }

    [Serializable]
    public class SkyFloat
    {
        public string property = "_Exposure";
        public float dead = 0.8f;
        public float alive = 1f;
    }

    [Tooltip("Defaults to the scene's skybox. A copy is made, so the asset isn't modified.")]
    public Material skybox;
    [Tooltip("Optional. Found automatically in a Resources folder if empty.")]
    public Shader desaturateShader;

    [Header("Cubemap sky (automatic)")]
    [Range(0f, 1f)] public float deadSaturation = 0.05f;
    [Range(0f, 1f)] public float aliveSaturation = 1f;
    public float deadExposure = 0.8f;
    public float aliveExposure = 1f;

    [Header("Other skybox shaders (ignored for cubemap skies)")]
    public SkyColor[] skyColors = { };
    public SkyFloat[] skyFloats = { };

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
    bool cubemapMode;
    float shown;
    readonly System.Collections.Generic.HashSet<string> warned = new System.Collections.Generic.HashSet<string>();

    void Awake()
    {
        Material source = skybox != null ? skybox : RenderSettings.skybox;
        if (source == null)
        {
            Debug.LogWarning("SkyRestorer: no skybox material found (Window > Rendering > Lighting > Environment). " +
                             "Only fog/ambient/sun will change.", this);
            return;
        }

        if (source.shader.name == "Skybox/Cubemap")
        {
            Shader shader = desaturateShader != null ? desaturateShader : Resources.Load<Shader>("CubemapDesaturate");
            if (shader != null)
            {
                skyInstance = new Material(shader);
                skyInstance.SetTexture("_Tex", source.GetTexture("_Tex"));
                skyInstance.SetColor("_Tint", source.GetColor("_Tint"));
                skyInstance.SetFloat("_Exposure", source.GetFloat("_Exposure"));
                skyInstance.SetFloat("_Rotation", source.GetFloat("_Rotation"));
                Debug.Log("SkyRestorer: made a grey-capable copy of the cubemap sky.", this);
            }
            else
            {
                Debug.LogWarning("SkyRestorer: put CubemapDesaturate.shader inside a folder named 'Resources' " +
                                 "(Assets/Resources) so the sky can go grey.", this);
                skyInstance = new Material(source);
            }
        }
        else
        {
            skyInstance = new Material(source);
        }

        cubemapMode = skyInstance.HasProperty("_Saturation");
        RenderSettings.skybox = skyInstance;
    }

    void OnEnable() => EnvironmentHealth.Changed += OnHealthChanged;
    void OnDisable() => EnvironmentHealth.Changed -= OnHealthChanged;

    void Start()
    {
        if (EnvironmentHealth.Instance == null)
            Debug.LogWarning("SkyRestorer: add an EnvironmentHealth component to the scene, or the sky will never update.", this);
        Apply(EnvironmentHealth.Value);
    }

    void OnHealthChanged(float health)
    {
        StopAllCoroutines();
        StartCoroutine(Transition(health));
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
            if (cubemapMode)
            {
                skyInstance.SetFloat("_Saturation", Mathf.Lerp(deadSaturation, aliveSaturation, t));
                skyInstance.SetFloat("_Exposure", Mathf.Lerp(deadExposure, aliveExposure, t));
            }
            else
            {
                foreach (SkyColor c in skyColors)
                {
                    if (skyInstance.HasProperty(c.property))
                        skyInstance.SetColor(c.property, Color.Lerp(c.dead, c.alive, t));
                    else WarnMissing(c.property);
                }
                foreach (SkyFloat f in skyFloats)
                {
                    if (skyInstance.HasProperty(f.property))
                        skyInstance.SetFloat(f.property, Mathf.Lerp(f.dead, f.alive, t));
                    else WarnMissing(f.property);
                }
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

    void WarnMissing(string property)
    {
        if (!warned.Add(property)) return;
        Debug.LogWarning($"SkyRestorer: skybox material '{skyInstance.name}' (shader '{skyInstance.shader.name}') " +
                         $"has no property '{property}'.", this);
    }
}