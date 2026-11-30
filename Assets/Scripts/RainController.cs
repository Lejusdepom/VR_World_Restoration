using UnityEngine;

public class RainController : MonoBehaviour
{
    public ParticleSystem rainSystem;
    public ParticleSystem splashSystem;

    [Range(0f, 1f)]
    [Tooltip("Rain intensity, from off to the maximum emission rate.")]
    public float rainIntensity = 1f;

    [Range(0f, 1f)]
    [Tooltip("Probability of a splash when a raindrop collides.")]
    public float splashIntensity = 1f;

    [Min(0f)]
    [Tooltip("Maximum number of raindrops emitted per second.")]
    public float maxRainEmission = 4000f;

    [SerializeField]
    private bool isRaining = true;

    private bool warnedAboutRain;
    private bool warnedAboutSplash;

    public void SetRaining(bool raining)
    {
        isRaining = raining;
        UpdateRainParticles();
    }

    void OnEnable()
    {
        UpdateRainParticles();
    }

    void Update()
    {
        UpdateRainParticles();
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
        float intensity = isRaining ? Mathf.Clamp01(rainIntensity) : 0f;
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

        if (intensity > 0f)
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
