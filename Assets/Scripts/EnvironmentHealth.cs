using System;
using UnityEngine;

/// <summary>
/// Environment health (0..1) is not stored: it is calculated from the trees.
/// Each tree adds its growth progress (0 when just planted, 1 when fully grown),
/// and the total is divided by Trees For Full Restoration.
/// Add one of these to the scene. Sky (and anything else) reads EnvironmentHealth.Value.
/// </summary>
public class EnvironmentHealth : MonoBehaviour
{
    public static EnvironmentHealth Instance { get; private set; }
    public static event Action<float> Changed;

    static float treesForFull = 10f;

    [Min(1f)] [Tooltip("How many fully grown trees give 100% health.")]
    public float treesForFullRestoration = 10f;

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
    }

    void Awake()
    {
        Instance = this;
        treesForFull = treesForFullRestoration;
    }

    void OnValidate() => treesForFull = Mathf.Max(1f, treesForFullRestoration);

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

    void OnDayChanged(int day) => Changed?.Invoke(Value);
    void OnPlanted(TreeGrowth tree) => Changed?.Invoke(Value);
}
