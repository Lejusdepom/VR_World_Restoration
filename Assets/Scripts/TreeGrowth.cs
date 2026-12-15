using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Put on a tree (or sapling prefab). Add one child GameObject per growth stage, in order
/// (stump -> ... -> full tree) and list them in Stages. Any number of stages works;
/// they are spread evenly over Days To Fully Grow. Only one stage is active at a time.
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

    public List<Stage> stages = new List<Stage>();

    [Min(1)] public int daysToFullyGrow = 5;
    [Tooltip("Pre-placed stumps: on. Saplings you spawn and plant: off, then call Plant().")]
    public bool startPlanted = true;

    [Header("Grass around this tree")]
    [Min(0f)] public float grassStartRadius = 1.5f;
    [Min(0f)] public float grassMaxRadius = 8f;

    [Header("Growth 'pop' when a stage changes")]
    [Min(0f)] public float popDuration = 1.5f;
    [Range(0.1f, 1f)] public float popStartScale = 0.8f;

    bool isPlanted;
    int plantedDay;
    int currentStage = -1;
    Vector3[] baseScales;

    public bool IsPlanted => isPlanted;
    public float Progress => !isPlanted ? 0f
        : Mathf.Clamp01((DayManager.CurrentDay - plantedDay) / (float)Mathf.Max(1, daysToFullyGrow));
    public float GrassRadius => Mathf.Lerp(grassStartRadius, grassMaxRadius, Progress);

    void Awake()
    {
        isPlanted = startPlanted;
        plantedDay = DayManager.CurrentDay;

        baseScales = new Vector3[stages.Count];
        for (int i = 0; i < stages.Count; i++)
            if (stages[i].model != null) baseScales[i] = stages[i].model.transform.localScale;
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
        plantedDay = DayManager.CurrentDay;
        ApplyStage(false);
        Planted?.Invoke(this);
    }

    void OnDayChanged(int day) => ApplyStage(true);

    void ApplyStage(bool animate)
    {
        int count = stages.Count;
        if (count == 0) return;

        int index = Mathf.Clamp(Mathf.RoundToInt(Progress * (count - 1)), 0, count - 1);
        if (index == currentStage) return;

        StopAllCoroutines();
        for (int i = 0; i < count; i++)
        {
            GameObject model = stages[i].model;
            if (model == null) continue;
            model.transform.localScale = baseScales[i];
            model.SetActive(i == index);
        }

        bool changedFromBefore = currentStage >= 0;
        currentStage = index;

        GameObject active = stages[index].model;
        if (animate && changedFromBefore && popDuration > 0f && active != null)
            StartCoroutine(Pop(active.transform, baseScales[index]));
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
