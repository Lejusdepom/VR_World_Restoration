using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shifts the sky, fog, ambient light and sun from a dead/grey look to a lush/blue look
/// as EnvironmentHealth.Visual goes 0 -> 1. The change eases in over Transition Duration.
///
/// Skybox/Cubemap skies work automatically: a copy using the same cubemap but with a Saturation
/// control is created at runtime (CubemapDesaturate.shader must be inside a folder named Resources).
/// The fog colour is read from the real sky at the horizon, so fog and sky always match.
/// The fog gets thinner and the sun fades in as health grows.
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

    /// <summary>The health value the sky is currently showing (0..1), including the ease-in.</summary>
    public static float ShownHealth { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => ShownHealth = 0f;

    [Tooltip("Defaults to the scene's skybox. A copy is made, so the asset isn't modified.")]
    public Material skybox;
    [Tooltip("Optional. Found automatically in a Resources folder if empty.")]
    public Shader desaturateShader;

    [Header("Cubemap sky (automatic)")]
    [Range(0f, 2f)] public float deadSaturation = 0.05f;
    [Range(0f, 2f)] [Tooltip("Above 1 makes the healed sky more vivid than the cubemap itself.")]
    public float aliveSaturation = 1.2f;
    public float deadExposure = 0.8f;
    public float aliveExposure = 1.1f;
    [Tooltip("Tint the sky when it is healed. Grey (0.5) leaves the cubemap unchanged, bluer = a bluer sky.")]
    public bool tintSkyWhenHealed = true;
    public Color aliveTint = new Color(0.4f, 0.62f, 1f);

    [Header("Other skybox shaders (ignored for cubemap skies)")]
    public SkyColor[] skyColors = { };
    public SkyFloat[] skyFloats = { };

    [Header("Fog colour")]
    public bool controlFog = true;
    [Tooltip("Colour the fog from the real sky near the horizon, so fog and sky always match (recommended).")]
    public bool matchFogToSky = true;
    [Range(0f, 2f)] [Tooltip("Multiplies the matched fog colour. Lower = darker fog, higher = lighter.")]
    public float fogBrightness = 1f;
    [Range(0f, 40f)] [Tooltip("Where the sky is sampled for the fog colour: degrees above the horizon.")]
    public float sampleAboveHorizonDegrees = 8f;
    [Tooltip("Used only if Match Fog To Sky is off, or the sky can't be sampled.")]
    public Color fogDead = new Color(0.55f, 0.56f, 0.58f);
    public Color fogAlive = new Color(0.7f, 0.82f, 0.95f);

    [Header("Fog thickness")]
    [Tooltip("The scene fog gets thinner as health grows.")]
    public bool thinFogWhenHealed = true;
    [Range(0.05f, 1f)] [Tooltip("How strong the fog is at full health compared to now. 0.3 = 30% as thick.")]
    public float healedFogStrength = 0.15f;
    [Range(0.2f, 2f)] [Tooltip("How fast the fog thins as health grows. Below 1 = thins early (before the sky changes much).")]
    public float fogResponse = 0.6f;

    [Header("Ambient (Environment Lighting Source must be Color)")]
    public bool controlAmbient = false;
    public Color ambientDead = new Color(0.4f, 0.4f, 0.42f);
    public Color ambientAlive = new Color(0.6f, 0.7f, 0.85f);

    [Header("Sun (fades in as the land heals)")]
    [Tooltip("The directional light. Found automatically if empty. Its current settings are the healed look.")]
    public Light sun;
    [Range(0f, 1f)] [Tooltip("Sun brightness at zero health, compared to its healed brightness.")]
    public float deadSunIntensity = 0.1f;
    [Range(0f, 0.9f)] [Tooltip("The sun starts to appear once health passes this level, and is full at 100%.")]
    public float sunAppearsAtHealth = 0.2f;
    public Color sunDeadColor = new Color(0.75f, 0.75f, 0.78f);

    [Header("Visible sun in the sky (cubemap sky only)")]
    [Tooltip("Draws a sun disc with a glow in the sky, in the direction the sun light shines from. It fades in with the sun.")]
    public bool showSunInSky = true;
    [Range(0.5f, 12f)] [Tooltip("Apparent size of the sun disc, in degrees.")]
    public float sunDiscSize = 3f;
    [Range(0f, 2f)] public float sunGlow = 0.8f;
    public Color sunDiscColor = new Color(1f, 0.96f, 0.8f);

    [Min(0f)] public float transitionDuration = 2f;

    const int FogSamples = 6;

    Material skyInstance;
    bool cubemapMode;
    Color deadTint = new Color(0.5f, 0.5f, 0.5f);
    float shown;
    Color[] fogSamples;
    readonly HashSet<string> warned = new HashSet<string>();

    // as authored in the scene
    FogMode baseFogMode;
    float baseFogDensity, baseFogStart, baseFogEnd;
    Color healedSunColor;
    float healedSunIntensity, healedSunShadow;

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
                deadTint = source.GetColor("_Tint");
                skyInstance.SetColor("_Tint", deadTint);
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

        Camera cam = Camera.main;
        if (cam != null && cam.clearFlags != CameraClearFlags.Skybox)
            Debug.LogWarning($"SkyRestorer: the Main Camera's Background Type is '{cam.clearFlags}', not Skybox, " +
                             "so the skybox is never drawn. Set it to Skybox (Main Camera > Environment).", this);

        // Remember the fog and sun as authored: that is the starting (fog) and healed (sun) look.
        baseFogMode = RenderSettings.fogMode;
        baseFogDensity = RenderSettings.fogDensity;
        baseFogStart = RenderSettings.fogStartDistance;
        baseFogEnd = RenderSettings.fogEndDistance;

        FindSun();
        if (sun != null)
        {
            healedSunColor = sun.color;
            healedSunIntensity = sun.intensity;
            healedSunShadow = sun.shadowStrength;
        }

        BakeFogFromSky();
        Apply(EnvironmentHealth.Visual);
    }

    void FindSun()
    {
        if (sun != null) return;
        sun = RenderSettings.sun;
        if (sun != null) return;

        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional)
            {
                sun = l;
                return;
            }
        }
        Debug.LogWarning("SkyRestorer: no directional light found, the sun won't fade in.", this);
    }

    void OnHealthChanged(float health)
    {
        StopAllCoroutines();
        StartCoroutine(Transition(EnvironmentHealth.Visual));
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
        ShownHealth = t;
        ApplySkyMaterial(t);

        if (controlFog) RenderSettings.fogColor = FogColorAt(t);
        if (thinFogWhenHealed) ApplyFogThickness(t);
        if (controlAmbient) RenderSettings.ambientLight = Color.Lerp(ambientDead, ambientAlive, t);

        if (sun != null)
        {
            float s = Mathf.InverseLerp(sunAppearsAtHealth, 1f, t);
            s = s * s * (3f - 2f * s); // smooth
            sun.intensity = Mathf.Lerp(healedSunIntensity * deadSunIntensity, healedSunIntensity, s);
            sun.color = Color.Lerp(sunDeadColor, healedSunColor, s);
            sun.shadowStrength = Mathf.Lerp(healedSunShadow * 0.2f, healedSunShadow, s);
            SetSkySun(s);
        }
    }

    void SetSkySun(float amount)
    {
        if (skyInstance == null || !cubemapMode) return;

        if (!skyInstance.HasProperty("_SunAmount"))
        {
            WarnMissing("_SunAmount (replace CubemapDesaturate.shader in Resources with the new version)");
            return;
        }

        skyInstance.SetVector("_SunDirection", -sun.transform.forward); // towards the sun
        skyInstance.SetColor("_SunColor", sunDiscColor);
        skyInstance.SetFloat("_SunSize", sunDiscSize);
        skyInstance.SetFloat("_SunGlow", sunGlow);
        skyInstance.SetFloat("_SunAmount", showSunInSky ? amount : 0f);
    }

    void ApplyFogThickness(float t)
    {
        float strength = Mathf.Lerp(1f, healedFogStrength, EnvironmentHealth.Reshape(t, fogResponse));
        if (baseFogMode == FogMode.Linear)
        {
            RenderSettings.fogStartDistance = baseFogStart / strength;
            RenderSettings.fogEndDistance = baseFogEnd / strength;
        }
        else
        {
            RenderSettings.fogDensity = baseFogDensity * strength;
        }
    }

    void ApplySkyMaterial(float t)
    {
        if (skyInstance == null) return;

        if (cubemapMode)
        {
            skyInstance.SetFloat("_Saturation", Mathf.Lerp(deadSaturation, aliveSaturation, t));
            skyInstance.SetFloat("_Exposure", Mathf.Lerp(deadExposure, aliveExposure, t));
            if (tintSkyWhenHealed)
                skyInstance.SetColor("_Tint", Color.Lerp(deadTint, aliveTint, t));
            return;
        }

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

    Color FogColorAt(float t)
    {
        if (fogSamples == null) return Color.Lerp(fogDead, fogAlive, t);

        float f = Mathf.Clamp01(t) * (fogSamples.Length - 1);
        int i = Mathf.Min(Mathf.FloorToInt(f), fogSamples.Length - 2);
        Color c = Color.Lerp(fogSamples[i], fogSamples[i + 1], f - i);
        return new Color(c.r * fogBrightness, c.g * fogBrightness, c.b * fogBrightness, 1f);
    }

    // Looks at the real sky just above the horizon, at a few health levels, and remembers
    // the colours. The fog then uses exactly the colour the player sees in the sky.
    void BakeFogFromSky()
    {
        fogSamples = null;
        if (!controlFog || !matchFogToSky || skyInstance == null) return;

        const int size = 16;
        GameObject go = new GameObject("Fog Bake Camera") { hideFlags = HideFlags.HideAndDontSave };
        RenderTexture rt = RenderTexture.GetTemporary(size, size, 16, RenderTextureFormat.ARGB32);
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        RenderTexture previous = RenderTexture.active;

        try
        {
            Camera cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.cullingMask = 0;
            cam.fieldOfView = 20f;
            cam.stereoTargetEye = StereoTargetEyeMask.None;
            cam.targetTexture = rt;

            Color[] result = new Color[FogSamples];
            float brightest = 0f;

            for (int i = 0; i < FogSamples; i++)
            {
                ApplySkyMaterial(i / (float)(FogSamples - 1));

                Color sum = Color.black;
                int count = 0;
                for (int yaw = 0; yaw < 360; yaw += 90)
                {
                    cam.transform.rotation = Quaternion.Euler(-sampleAboveHorizonDegrees, yaw, 0f);
                    cam.Render();

                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                    foreach (Color p in tex.GetPixels())
                    {
                        sum += p;
                        count++;
                    }
                }

                Color average = sum / count;
                average.a = 1f;
                result[i] = average;
                brightest = Mathf.Max(brightest, average.r, average.g, average.b);
            }

            if (brightest > 0.01f)
            {
                fogSamples = result;
                Debug.Log("SkyRestorer: fog colour now follows the sky.", this);
            }
            else
            {
                Debug.LogWarning("SkyRestorer: couldn't read the sky colour, using the Fog Dead/Alive colours instead.", this);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("SkyRestorer: couldn't match the fog to the sky (" + e.Message + "). Using the Fog Dead/Alive colours.", this);
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            Destroy(tex);
            Destroy(go);
            ApplySkyMaterial(shown);
        }
    }

    void WarnMissing(string property)
    {
        if (!warned.Add(property)) return;
        Debug.LogWarning($"SkyRestorer: skybox material '{skyInstance.name}' (shader '{skyInstance.shader.name}') " +
                         $"has no property '{property}'.", this);
    }
}
