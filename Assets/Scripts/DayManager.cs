using System;
using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Owns the day counter. SkipDay() fades to black, turns the player away from the tent,
/// advances the day (everything else listens to DayChanged) and fades back in.
/// </summary>
public class DayManager : MonoBehaviour
{
    public static event Action<int> DayChanged;
    public static int CurrentDay { get; private set; }
    public static bool IsSkipping { get; private set; }
    public static int DaysToRestore { get; private set; } = 5;
    public const int TreesPerDay = 3;
    public static int TreesPlantedToday { get; private set; }

    /// <summary>0 on day 0, 1 once DaysToRestore days have passed.</summary>
    public static float Progress => Mathf.Clamp01(CurrentDay / (float)Mathf.Max(1, DaysToRestore));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        CurrentDay = 0;
        IsSkipping = false;
        DaysToRestore = 5;
        TreesPlantedToday = 0;
        DayChanged = null;
    }

    [Min(1)] [Tooltip("Days until sky/world progress reaches 100%.")]
    public int daysToRestore = 5;

    public XROrigin xrOrigin;
    [Tooltip("The player is turned to face directly away from this object.")]
    public Transform tent;
    [Tooltip("Optional. If set, the player wakes up standing here.")]
    public Transform wakeUpPoint;
    public ScreenFader fader;

    [Min(0f)] public float fadeOutDuration = 1f;
    [Min(0f)] public float blackHoldDuration = 1f;
    [Min(0f)] public float fadeInDuration = 1.5f;

    public UnityEvent onSkipStarted;
    public UnityEvent onSkipFinished;

    void Awake()
    {
        DaysToRestore = daysToRestore;
        if (xrOrigin == null) xrOrigin = FindFirstObjectByType<XROrigin>();
        if (fader == null) fader = GetComponent<ScreenFader>();
        if (fader == null) fader = gameObject.AddComponent<ScreenFader>();
    }

    void OnValidate() => DaysToRestore = Mathf.Max(1, daysToRestore);

    public static bool TryUsePlantingSlot()
    {
        if (TreesPlantedToday >= TreesPerDay) return false;
        TreesPlantedToday++;
        return true;
    }

    public void SkipDay()
    {
        if (IsSkipping) return;
        StartCoroutine(SkipRoutine());
    }

    IEnumerator SkipRoutine()
    {
        IsSkipping = true;
        onSkipStarted?.Invoke();

        yield return fader.FadeTo(1f, fadeOutDuration);

        RepositionPlayer();

        CurrentDay++;
        TreesPlantedToday = 0;
        DayChanged?.Invoke(CurrentDay);

        yield return new WaitForSeconds(blackHoldDuration);
        yield return fader.FadeTo(0f, fadeInDuration);

        IsSkipping = false;
        onSkipFinished?.Invoke();
    }

    void RepositionPlayer()
    {
        if (xrOrigin == null || xrOrigin.Camera == null) return;

        if (wakeUpPoint != null)
        {
            xrOrigin.MoveCameraToWorldLocation(wakeUpPoint.position);
            Physics.SyncTransforms(); // CharacterController would otherwise undo the move
        }

        if (tent == null) return;

        Vector3 away = xrOrigin.Camera.transform.position - tent.position;
        away.y = 0f;
        if (away.sqrMagnitude < 0.0001f) away = -tent.forward;

        xrOrigin.MatchOriginUpCameraForward(Vector3.up, away.normalized);
    }
}
