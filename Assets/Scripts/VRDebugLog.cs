using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Shows the project's own log messages (PlantableSapling, TreeGrowth, errors from these scripts...)
/// as small floating text in front of the headset, so you can read them in a Quest build.
/// It also logs everything the player grabs ("Grab: ..."), which helps find what is being picked up.
/// Creates itself automatically: no scene setup. Delete this file when you no longer need it.
/// </summary>
public class VRDebugLog : MonoBehaviour
{
    // Make these smaller/larger if the text is hard to read.
    const float FontSize = 1.2f;
    const float TextWidth = 1.6f;
    const float Scale = 0.4f; // overall size of the text panel: lower = smaller
    const int MaxLines = 10;
    const float ShowSeconds = 30f;

    static readonly string[] Tags =
    {
        "PlantableSapling", "PlantingHole", "TreeGrowth", "GrassRestorer", "SkyRestorer",
        "EnvironmentHealth", "WeatherRandomizer", "VolumetricFogRestorer", "CloudController", "DayManager", "ScreenFader", "TentSleepPrompt", "SafeEvents", "Grab:"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        GameObject go = new GameObject("VR Debug Log");
        DontDestroyOnLoad(go);
        go.AddComponent<VRDebugLog>();
    }

    readonly List<string> lines = new List<string>();
    readonly HashSet<XRBaseInteractor> watched = new HashSet<XRBaseInteractor>();
    TextMeshPro label;
    GameObject background;
    float hideAt;
    float nextScan;
    bool dirty;
    string lastMessage;

    void OnEnable() => Application.logMessageReceived += OnLog;
    void OnDisable() => Application.logMessageReceived -= OnLog;

    void OnLog(string message, string stackTrace, LogType type)
    {
        bool ours = false;
        foreach (string tag in Tags)
        {
            if (message.Contains(tag) || (stackTrace != null && stackTrace.Contains(tag)))
            {
                ours = true;
                break;
            }
        }
        if (!ours) return;
        if (message == lastMessage) return;
        lastMessage = message;

        string firstLine = message.Split('\n')[0];
        if (firstLine.Length > 200) firstLine = firstLine.Substring(0, 200);

        string color = type == LogType.Log ? "#FFFFFF"
            : type == LogType.Warning ? "#FFD34D"
            : "#FF6B6B";
        lines.Add($"<color={color}>{firstLine}</color>");
        while (lines.Count > MaxLines) lines.RemoveAt(0);

        hideAt = Time.unscaledTime + ShowSeconds;
        dirty = true;
    }

    void WatchInteractors()
    {
        watched.RemoveWhere(i => i == null);
        foreach (XRBaseInteractor interactor in FindObjectsByType<XRBaseInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!watched.Add(interactor)) continue;
            string who = interactor.name;
            interactor.selectEntered.AddListener(args =>
            {
                Transform t = args.interactableObject.transform;
                bool sapling = t.GetComponentInParent<PlantableSapling>() != null;
                TreeGrowth tree = t.GetComponentInParent<TreeGrowth>();
                string planted = tree != null ? $", tree planted: {tree.IsPlanted}" : "";
                Debug.Log($"Grab: {who} grabbed '{t.name}' #{t.GetInstanceID()} (sapling: {sapling}{planted}).");
            });
        }
    }

    void LateUpdate()
    {
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 2f;
            WatchInteractors();
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        if (label == null)
        {
            GameObject go = new GameObject("Log Text");
            label = go.AddComponent<TextMeshPro>();
            label.fontSize = FontSize;
            label.alignment = TextAlignmentOptions.TopLeft;
            label.enableWordWrapping = true;
            label.richText = true;
            label.outlineWidth = 0.2f;
            label.outlineColor = Color.black;
            label.rectTransform.sizeDelta = new Vector2(TextWidth / Scale, 0.6f / Scale);

            // dark panel behind the text so it is readable against any sky
            background = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(background.GetComponent<Collider>());
            background.transform.SetParent(label.transform, false);
            background.transform.localPosition = new Vector3(0f, 0f, 0.05f);
            background.transform.localScale = new Vector3(TextWidth / Scale, 0.6f / Scale, 1f);
            Renderer panel = background.GetComponent<Renderer>();
            panel.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            panel.material = new Material(Shader.Find("Sprites/Default")) { color = new Color(0f, 0f, 0f, 0.7f) };
        }

        if (label.transform.parent != cam.transform)
        {
            label.transform.SetParent(cam.transform, false);
            label.transform.localPosition = new Vector3(0f, -0.2f, 1.2f);
            label.transform.localRotation = Quaternion.identity;
            label.transform.localScale = Vector3.one * Scale;
        }

        if (dirty)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string line in lines) sb.AppendLine(line);
            label.text = sb.ToString();
            dirty = false;
        }

        bool show = Time.unscaledTime < hideAt;
        label.enabled = show;
        if (background != null) background.SetActive(show);
    }
}
