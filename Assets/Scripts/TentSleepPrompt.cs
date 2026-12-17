using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Put this on a World Space canvas next to the tent. The panel fades in when the player
/// is close, turns to face them, and its button skips the day.
/// Shows the day and how many trees are planted / fully grown.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class TentSleepPrompt : MonoBehaviour
{
    public DayManager dayManager;
    public Button sleepButton;
    [Tooltip("Shows the day (and the tree count too, if Tree Count Label is empty).")]
    public TMP_Text dayLabel;
    [Tooltip("Optional separate label for the tree count.")]
    public TMP_Text treeCountLabel;

    [Min(0f)] public float showDistance = 4f;
    [Min(0f)] public float hideDistance = 5f;
    [Min(0.1f)] public float fadeSpeed = 6f;
    public bool faceViewer = true;

    CanvasGroup group;
    Transform viewer;
    bool visible;

    int shownDay = -1, shownPlanted = -1, shownGrown = -1, shownHealth = -1, shownToday = -1;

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
        UpdateLabels();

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
    }

    void UpdateLabels()
    {
        int planted = 0, grown = 0;
        foreach (TreeGrowth tree in TreeGrowth.Active)
        {
            if (!tree.IsPlanted) continue;
            planted++;
            if (tree.Progress >= 1f) grown++;
        }

        int day = DayManager.CurrentDay;
        int health = Mathf.RoundToInt(EnvironmentHealth.Value * 100f);
        int today = DayManager.TreesPlantedToday;
        if (day == shownDay && planted == shownPlanted && grown == shownGrown && health == shownHealth && today == shownToday) return;
        shownHealth = health;
        shownDay = day;
        shownPlanted = planted;
        shownGrown = grown;
        shownToday = today;

        string dayText = $"Day {day + 1}";
        string treeText = $"Trees planted: {planted} (fully grown: {grown})\nPlanted today: {today}/{DayManager.TreesPerDay}\nEnvironment health: {health}%";

        if (treeCountLabel != null)
        {
            if (dayLabel != null) dayLabel.text = dayText;
            treeCountLabel.text = treeText;
        }
        else if (dayLabel != null)
        {
            dayLabel.text = dayText + "\n" + treeText;
        }
    }
}
