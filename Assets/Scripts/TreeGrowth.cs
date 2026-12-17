using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Put on a tree (or sapling prefab). Stage 1 can be this object's own mesh (First Stage Is This Object);
/// the Stages list holds the later stages (child objects), in order up to the full tree.
/// Any number of stages works; they are spread evenly over Days To Fully Grow.
/// </summary>
public class TreeGrowth : MonoBehaviour
{
    public static readonly List<TreeGrowth> Active = new List<TreeGrowth>();
    public static event Action<TreeGrowth> Planted;

    [Serializable]
    public class Stage
    {
        public string name;
        [Tooltip("Child object (or any object) shown during this stage. Customize it freely.")]
        public GameObject model;
    }

    [Tooltip("The object's own Mesh Renderer is the first stage. 'Stages' then lists the stages after it.")]
    public bool firstStageIsThisObject = true;
    public List<Stage> stages = new List<Stage>();

    [Min(1)] public int daysToFullyGrow = 5;
    [Tooltip("Pre-placed stumps: on. Saplings you spawn and plant: OFF (PlantableSapling calls Plant()).")]
    public bool startPlanted = true;

    [Header("Grass around this tree")]
    [Min(0f)] public float grassStartRadius = 1.5f;
    [Min(0f)] public float grassMaxRadius = 8f;

    [Header("Growth 'pop' when a stage changes")]
    [Min(0f)] public float popDuration = 1.5f;
    [Range(0.1f, 1f)] public float popStartScale = 0.8f;

    bool isPlanted;
    int growthDays;
    WaterableHole wateringHole;
    int currentStage = -1;
    Vector3[] baseScales;
    Renderer selfRenderer;

    int StageCount => stages.Count + (firstStageIsThisObject ? 1 : 0);

    public bool IsPlanted => isPlanted;
    public float Progress => !isPlanted ? 0f
        : Mathf.Clamp01(growthDays / (float)Mathf.Max(1, daysToFullyGrow));
    public float GrassRadius => Mathf.Lerp(grassStartRadius, grassMaxRadius, Progress);

    void Awake()
    {
        isPlanted = startPlanted;

        if (firstStageIsThisObject)
        {
            selfRenderer = GetComponent<Renderer>();
            if (selfRenderer == null)
                Debug.LogWarning("TreeGrowth: 'First Stage Is This Object' needs a Mesh Renderer on this same object. " +
                                 "If the sapling mesh is on a child, turn the option off and add that child as a stage.", this);
        }

        // Stages may reference prefab assets from the Project window: spawn them as children.
        foreach (Stage stage in stages)
        {
            if (stage.model != null && !stage.model.scene.IsValid())
                stage.model = Instantiate(stage.model, transform);
        }

        baseScales = new Vector3[StageCount];
        for (int i = 0; i < baseScales.Length; i++)
        {
            Transform t = TransformAt(i);
            if (t != null) baseScales[i] = t.localScale;
        }
    }

    void OnEnable()
    {
        Active.Add(this);
        DayManager.DayChanged += OnDayChanged;
        ApplyStage(false);
    }

    void OnDisable()
    {
        Active.Remove(this);
        DayManager.DayChanged -= OnDayChanged;
    }

    public void Plant()
    {
        if (isPlanted) return;
        isPlanted = true;
        growthDays = 0;
        ApplyStage(false);
        SafeEvents.Invoke(Planted, this);
    }

    public void SetWateringHole(WaterableHole hole)
    {
        wateringHole = hole;
    }

    /// <summary>Makes a tree that was marked planted (Start Planted) count as not planted again.</summary>
    public void ForceUnplanted()
    {
        if (!isPlanted) return;
        isPlanted = false;
        currentStage = -1;
        ApplyStage(false);
    }

    void OnDayChanged(int day)
    {
        StartCoroutine(EvaluateGrowthForDay(day));
    }

    IEnumerator EvaluateGrowthForDay(int day)
    {
        yield return new WaitForEndOfFrame();
        if (!isPlanted) yield break;

        int completedDay = day - 1;
        bool manuallyWatered = wateringHole != null && wateringHole.WasWateredOnDay(completedDay);
        bool naturallyWatered = RainController.WasRainingOnDay(completedDay);

        if (manuallyWatered || naturallyWatered)
        {
            growthDays = Mathf.Min(growthDays + 1, Mathf.Max(1, daysToFullyGrow));
            Debug.Log($"TreeGrowth '{name}': watered on day {day}; growth progress {growthDays}/{daysToFullyGrow}.", this);
        }
        else
        {
            Debug.Log($"TreeGrowth '{name}': not watered on day {day}; growth paused.", this);
        }

        ApplyStage(true);
    }

    bool IsSelfStage(int i) => firstStageIsThisObject && i == 0;

    GameObject ModelAt(int i)
    {
        int listIndex = firstStageIsThisObject ? i - 1 : i;
        return stages[listIndex].model;
    }

    // The root for the self stage, otherwise the stage's model.
    Transform TransformAt(int i)
    {
        if (IsSelfStage(i)) return transform;
        GameObject model = ModelAt(i);
        return model != null ? model.transform : null;
    }

    void SetStageVisible(int i, bool visible)
    {
        if (IsSelfStage(i))
        {
            if (selfRenderer != null) selfRenderer.enabled = visible;
            return;
        }

        GameObject model = ModelAt(i);
        if (model != null) model.SetActive(visible);
    }

    void ApplyStage(bool animate)
    {
        int count = StageCount;
        if (count == 0) return;

        int index = Mathf.Clamp(Mathf.RoundToInt(Progress * (count - 1)), 0, count - 1);
        if (index == currentStage) return;

        StopAllCoroutines();
        for (int i = 0; i < count; i++)
        {
            Transform t = TransformAt(i);
            if (t != null) t.localScale = baseScales[i];
            SetStageVisible(i, i == index);
        }

        bool changedFromBefore = currentStage >= 0;
        currentStage = index;
        if (changedFromBefore)
            Debug.Log($"TreeGrowth '{name}': day {DayManager.CurrentDay}, now stage {index + 1} of {count}.", this);

        Transform active = TransformAt(index);
        if (animate && changedFromBefore && popDuration > 0f && active != null)
            StartCoroutine(Pop(active, baseScales[index]));
    }

    IEnumerator Pop(Transform target, Vector3 finalScale)
    {
        for (float t = 0f; t < popDuration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / popDuration);
            target.localScale = finalScale * Mathf.Lerp(popStartScale, 1f, k);
            yield return null;
        }
        target.localScale = finalScale;
    }
}
