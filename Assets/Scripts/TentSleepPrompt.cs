using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Put this on a World Space canvas next to the tent. The panel fades in when the player
/// is close, turns to face them, and its button skips the day.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class TentSleepPrompt : MonoBehaviour
{
    public DayManager dayManager;
    public Button sleepButton;
    public TMP_Text dayLabel;

    [Min(0f)] public float showDistance = 4f;
    [Min(0f)] public float hideDistance = 5f;
    [Min(0.1f)] public float fadeSpeed = 6f;
    public bool faceViewer = true;

    CanvasGroup group;
    Transform viewer;
    bool visible;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        if (dayManager == null) dayManager = FindFirstObjectByType<DayManager>();
        if (sleepButton != null) sleepButton.onClick.AddListener(OnSleepPressed);
    }

    void OnDestroy()
    {
        if (sleepButton != null) sleepButton.onClick.RemoveListener(OnSleepPressed);
    }

    void OnSleepPressed()
    {
        if (dayManager != null) dayManager.SkipDay();
    }

    void Update()
    {
        if (viewer == null)
        {
            if (Camera.main == null) return;
            viewer = Camera.main.transform;
        }

        Vector3 offset = transform.position - viewer.position;
        offset.y = 0f;
        float distance = offset.magnitude;

        bool wantVisible = !DayManager.IsSkipping && distance < (visible ? hideDistance : showDistance);
        visible = wantVisible;

        group.alpha = Mathf.MoveTowards(group.alpha, wantVisible ? 1f : 0f, fadeSpeed * Time.deltaTime);
        bool usable = wantVisible && group.alpha > 0.5f;
        group.interactable = usable;
        group.blocksRaycasts = usable;

        if (faceViewer && offset.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(offset.normalized, Vector3.up);

        if (dayLabel != null)
            dayLabel.text = $"Day {DayManager.CurrentDay + 1}";
    }
}
