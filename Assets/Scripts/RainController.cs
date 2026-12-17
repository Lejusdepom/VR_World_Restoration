using System.Collections.Generic;
using UnityEngine;

public class RainController : MonoBehaviour
{
    static readonly HashSet<int> RainyDays = new HashSet<int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsRaining = false;
        RainyDays.Clear();
    }

    public static bool IsRaining { get; private set; }
    public static bool WasRainingOnDay(int day) => RainyDays.Contains(day);

    public ParticleSystem rainSystem;
    public ParticleSystem splashSystem;

    [Tooltip("Rain starts once these clouds have formed. Found automatically if empty.")]
    public CloudController clouds;

    [Range(0f, 1f)]
    [Tooltip("Rain intensity, from off to the maximum emission rate.")]
    public float rainIntensity = 1f;

    [Range(0f, 1f)]
    [Tooltip("Probability of a splash when a raindrop collides.")]
    public float splashIntensity = 1f;

    [Min(0f)]
    [Tooltip("Maximum number of raindrops emitted per second.")]
    public float maxRainEmission = 4000f;

    [Range(0f, 1f)]
    [Tooltip("Cloud cover (0-1) at which rain starts. It reaches full strength at 100% cover. 0 = rain doesn't wait for clouds.")]
    public float cloudCoverToStartRain = 0.6f;

    [Min(0.01f)]
    [Tooltip("Seconds for the rain to build up or die away.")]
    public float rainFadeSeconds = 4f;

    [SerializeField]
    private bool isRaining = true;

    private bool warnedAboutRain;
    private bool warnedAboutSplash;
    private float rainLevel;

    public void SetRaining(bool raining)
    {
        isRaining = raining;
        IsRaining = raining;
        if (raining) RainyDays.Add(DayManager.CurrentDay);
        UpdateRainParticles();
    }

    void Start()
    {
        if (clouds == null) clouds = FindFirstObjectByType<CloudController>();
    }

    void OnEnable()
    {
        UpdateRainParticles();
    }

    void Update()
    {
        if (isRaining) RainyDays.Add(DayManager.CurrentDay);
        float target = isRaining ? CloudFactor() : 0f;
        rainLevel = Mathf.MoveTowards(rainLevel, target, Time.deltaTime / Mathf.Max(0.01f, rainFadeSeconds));
        UpdateRainParticles();
    }

    // 0 until the clouds reach the start level, then rises to 1 as they thicken.
    float CloudFactor()
    {
        if (clouds == null || cloudCoverToStartRain <= 0f) return 1f;
        return Mathf.InverseLerp(cloudCoverToStartRain, 1f, clouds.CloudCoverNormalized);
    }

    void UpdateRainParticles()
    {
        if (rainSystem == null)
        {
            if (!warnedAboutRain)
            {
                Debug.LogWarning("Assign a rain particle system to the Rain Controller.", this);
                warnedAboutRain = true;
            }
            return;
        }

        warnedAboutRain = false;
        var emission = rainSystem.emission;
        float intensity = Mathf.Clamp01(rainIntensity) * rainLevel;
        emission.rateOverTime = Mathf.Max(0f, maxRainEmission) * intensity;

        var subEmitters = rainSystem.subEmitters;
        bool foundSplash = false;
        if (splashSystem != null && subEmitters.enabled)
        {
            for (int i = 0; i < subEmitters.subEmittersCount; i++)
            {
                if (subEmitters.GetSubEmitterSystem(i) == splashSystem)
                {
                    subEmitters.SetSubEmitterEmitProbability(i, Mathf.Clamp01(splashIntensity));
                    foundSplash = true;
                }
            }
        }

        if (!foundSplash && !warnedAboutSplash)
        {
            Debug.LogWarning("Assign a splash particle system configured as a rain sub-emitter.", this);
            warnedAboutSplash = true;
        }
        else if (foundSplash)
        {
            warnedAboutSplash = false;
        }

        if (intensity > 0.001f)
        {
            if (!rainSystem.isPlaying) rainSystem.Play(false);
        }
        else if (!isRaining)
        {
            if (rainSystem.isPlaying || rainSystem.particleCount > 0)
                rainSystem.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (splashSystem != null && splashSystem.particleCount > 0)
                splashSystem.Clear(false);
        }
        else if (rainSystem.isPlaying)
        {
            rainSystem.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
