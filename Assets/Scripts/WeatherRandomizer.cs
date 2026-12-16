using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Picks the weather for each new day (while the screen is black), using weighted pseudo-random choice.
/// Weights shift with environment health: a dead land gets gloomier weather, a healthy one gets clearer skies.
/// Uses your existing SkyDropdownController (0 clear, 1 partly cloudy, 2 cloudy, 3 rainy).
/// </summary>
public class WeatherRandomizer : MonoBehaviour
{
    [Serializable]
    public class WeatherWeight
    {
        public string label;
        [Min(0f)] public float weightWhenDead;
        [Min(0f)] public float weightWhenHealthy;
    }

    [Tooltip("The same component the sky dropdown uses. It owns the cloud and rain controllers.")]
    public SkyDropdownController sky;
    [Tooltip("Optional: the on-screen dropdown, so it shows the weather that was picked.")]
    public TMP_Dropdown tmpDropdown;
    public Dropdown legacyDropdown;

    // Order must match the dropdown / SkyDropdownController options.
    public WeatherWeight[] weights =
    {
        new WeatherWeight { label = "Clear Sky",    weightWhenDead = 1f, weightWhenHealthy = 4f },
        new WeatherWeight { label = "Partly Cloudy", weightWhenDead = 2f, weightWhenHealthy = 3f },
        new WeatherWeight { label = "Cloudy",       weightWhenDead = 4f, weightWhenHealthy = 2f },
        new WeatherWeight { label = "Rainy",        weightWhenDead = 3f, weightWhenHealthy = 1f },
    };

    [Tooltip("The same weather can't happen more than this many days in a row.")]
    [Min(1)] public int maxRepeatsInARow = 2;
    [Tooltip("Same seed = same sequence of weather every playthrough.")]
    public bool useFixedSeed = false;
    public int seed = 12345;

    System.Random rng;
    int lastIndex = -1;
    int repeats;

    void Awake()
    {
        rng = new System.Random(useFixedSeed ? seed : Environment.TickCount);
        if (sky == null) sky = FindFirstObjectByType<SkyDropdownController>();
        if (sky == null)
            Debug.LogWarning("WeatherRandomizer: assign the SkyDropdownController.", this);
    }

    void OnEnable() => DayManager.DayChanged += OnDayChanged;
    void OnDisable() => DayManager.DayChanged -= OnDayChanged;

    void OnDayChanged(int day)
    {
        if (sky == null || weights == null || weights.Length == 0) return;

        int index = Pick();

        repeats = index == lastIndex ? repeats + 1 : 1;
        lastIndex = index;

        sky.OnSkyChanged(index);
        if (tmpDropdown != null) tmpDropdown.SetValueWithoutNotify(index);
        if (legacyDropdown != null) legacyDropdown.SetValueWithoutNotify(index);

        Debug.Log($"WeatherRandomizer: day {day + 1} weather is '{weights[index].label}'.", this);
    }

    int Pick()
    {
        float health = EnvironmentHealth.Value;
        float[] w = new float[weights.Length];
        float total = 0f;

        for (int i = 0; i < w.Length; i++)
        {
            w[i] = Mathf.Max(0f, Mathf.Lerp(weights[i].weightWhenDead, weights[i].weightWhenHealthy, health));
            if (i == lastIndex && repeats >= maxRepeatsInARow) w[i] = 0f;
            total += w[i];
        }

        if (total <= 0f) return 0;

        double roll = rng.NextDouble() * total;
        for (int i = 0; i < w.Length; i++)
        {
            roll -= w[i];
            if (roll < 0.0) return i;
        }
        return w.Length - 1;
    }
}
