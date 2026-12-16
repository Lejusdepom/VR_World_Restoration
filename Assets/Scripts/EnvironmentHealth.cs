using System;
using UnityEngine;

/// <summary>
/// Environment health (0..1) is not stored: it is calculated from the trees.
/// Each tree adds its growth progress (0 when just planted, 1 when fully grown),
/// and the total is divided by Trees For Full Restoration.
/// Add one of these to the scene. Visuals read EnvironmentHealth.Visual (health after the exponent below).
/// </summary>
public class EnvironmentHealth : MonoBehaviour
{
    public static EnvironmentHealth Instance { get; private set; }
    public static event Action<float> Changed;

    static float treesForFull = 10f;
    static float exponent = 1.6f;

    [Min(1f)] [Tooltip("How many fully grown trees give 100% health.")]
    public float treesForFullRestoration = 10f;

    [Min(0.1f)]
    [Tooltip("How the visuals (sky, grass, ground, fog) follow health. 1 = directly. Higher = the land stays dull for longer and blooms near full health.")]
    public float visualExponent = 1.6f;

    /// <summary>Health used for everything the player sees.</summary>
    public static float Visual => Mathf.Pow(Value, exponent);

    /// <summary>Re-shapes a Visual value so it follows health with a different exponent (Value ^ newExponent).</summary>
    public static float Reshape(float visual, float newExponent)
        => Mathf.Pow(Mathf.Clamp01(visual), newExponent / Mathf.Max(0.01f, exponent));

    public static float Value
    {
        get
        {
            float sum = 0f;
            foreach (TreeGrowth tree in TreeGrowth.Active)
                sum += tree.Progress;
            return Mathf.Clamp01(sum / Mathf.Max(1f, treesForFull));
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        Changed = null;
        treesForFull = 10f;
        exponent = 1.6f;
    }

    void Awake()
    {
        Instance = this;
        ApplySettings();
    }

    void OnValidate() => ApplySettings();

    void ApplySettings()
    {
        treesForFull = Mathf.Max(1f, treesForFullRestoration);
        exponent = Mathf.Max(0.1f, visualExponent);
    }

    void OnEnable()
    {
        DayManager.DayChanged += OnDayChanged;
        TreeGrowth.Planted += OnPlanted;
    }

    void OnDisable()
    {
        DayManager.DayChanged -= OnDayChanged;
        TreeGrowth.Planted -= OnPlanted;
    }

    void OnDayChanged(int day) => SafeEvents.Invoke(Changed, Value);
    void OnPlanted(TreeGrowth tree) => SafeEvents.Invoke(Changed, Value);
}
