using UnityEngine;

[ExecuteAlways]
public class CloudController : MonoBehaviour
{
    private const float RainCloudColorMultiplier = 0.75f;

    public Material cloudMaterial;

    [Tooltip("Controls the displacement of the cloud mesh.")]
    public float vertexOffset;

    [Range(0f, 100f)]
    [Tooltip("Cloud cover as a percentage (the current value; it moves towards the target in play mode).")]
    public float cloudCover;

    [Min(0f)]
    [Tooltip("Wind speed in km/h.")]
    public float windSpeed;

    [Range(0f, 360f)]
    [Tooltip("Wind direction in degrees.")]
    public float windDirection;

    [Min(0f)]
    [Tooltip("Seconds for clouds to fully form or fade away when the weather changes. 0 = instant.")]
    public float cloudTransitionSeconds = 12f;

    [Range(0f, 100f)]
    [Tooltip("Cloud cover used for a Clear Sky, so the sky isn't completely empty. 0 = no clouds at all.")]
    public float clearSkyCloudCover = 0f;

    private float reportAt;
    private int lastVisible = -1;
    private Renderer cloudRenderer;
    private MaterialPropertyBlock cloudProperties;
    private bool warnedAboutSetup;
    private bool rainySky;
    private float targetCloudCover;
    private float rainBlend;
    private bool initialized;

    /// <summary>Current cloud cover from 0 to 1 (the clouds as they look right now).</summary>
    public float CloudCoverNormalized => Mathf.Clamp01(cloudCover / 100f);

    void OnEnable()
    {
        cloudRenderer = GetComponent<Renderer>();
        cloudProperties = new MaterialPropertyBlock();
        targetCloudCover = cloudCover;
        rainBlend = rainySky ? 1f : 0f;
        UpdateCloudShader();
    }

    void OnValidate()
    {
        targetCloudCover = cloudCover;
    }

    void Update()
    {
        if (Application.isPlaying) Advance(Time.deltaTime);
        else targetCloudCover = cloudCover;

        UpdateCloudShader();

        if (Application.isPlaying && reportAt > 0f && Time.time >= reportAt)
        {
            reportAt = 0f;
            Report();
        }

        TrackVisibility();
    }

    // Logged a few seconds after every weather change, so you can see why clouds are or aren't visible.
    void Report()
    {
        if (cloudRenderer == null)
        {
            Debug.Log("CloudController: no Renderer on this object, so no clouds can be drawn.", this);
            return;
        }

        Debug.Log($"CloudController: cover {cloudCover:F0}%, renderer {(cloudRenderer.enabled ? "on" : "OFF")}, " +
                  $"layer '{LayerMask.LayerToName(gameObject.layer)}', in view now: {cloudRenderer.isVisible}.", this);

        Camera cam = Camera.main;
        if (cam == null) return;

        Bounds b = cloudRenderer.bounds;
        float dist = Mathf.Sqrt(b.SqrDistance(cam.transform.position));
        bool layerSeen = (cam.cullingMask & (1 << gameObject.layer)) != 0;
        Debug.Log($"CloudController: nearest cloud point {dist:F0} m away (camera far clip {cam.farClipPlane:F0} m), " +
                  $"camera draws this layer: {layerSeen}, cloud height {b.center.y:F0} m, size {b.size.x:F0} x {b.size.z:F0} m.", this);
    }

    // Logs when the clouds enter or leave the view, so you can look around and see if they are ever seen.
    void TrackVisibility()
    {
        if (!Application.isPlaying || cloudRenderer == null || cloudCover <= 1f) return;

        int visible = cloudRenderer.isVisible ? 1 : 0;
        if (visible == lastVisible) return;
        lastVisible = visible;
        Debug.Log(visible == 1 ? "CloudController: the clouds are now in view." : "CloudController: the clouds are out of view.", this);
    }

    void Advance(float deltaTime)
    {
        float step = cloudTransitionSeconds > 0f ? deltaTime / cloudTransitionSeconds : 1f;
        cloudCover = Mathf.MoveTowards(cloudCover, targetCloudCover, step * 100f);
        rainBlend = Mathf.MoveTowards(rainBlend, rainySky ? 1f : 0f, step);
    }

    void OnDisable()
    {
        StopCloudMotion();
    }

    void StopCloudMotion()
    {
        if (cloudRenderer == null || cloudProperties == null)
        {
            return;
        }

        cloudRenderer.GetPropertyBlock(cloudProperties);
        cloudProperties.SetVector("_CloudSpeed", Vector2.zero);
        cloudProperties.SetVector("_DistortSpeed", Vector2.zero);
        cloudRenderer.SetPropertyBlock(cloudProperties);
    }

    void UpdateCloudShader()
    {
        if (cloudMaterial == null || cloudRenderer == null || cloudRenderer.sharedMaterial != cloudMaterial)
        {
            if (!warnedAboutSetup)
            {
                StopCloudMotion();
                Debug.LogWarning("CloudController: assign the same cloud material to the Cloud Controller and the object's Renderer.", this);
                warnedAboutSetup = true;
            }
            return;
        }

        warnedAboutSetup = false;
        cloudRenderer.GetPropertyBlock(cloudProperties);

        float normalizedCloudCover = Mathf.Clamp01(cloudCover / 100f);
        float cloudAlpha = normalizedCloudCover > 0f ? Mathf.Lerp(0.5f, 6f, normalizedCloudCover) : 0f;
        float alphaClip = normalizedCloudCover > 0f ? Mathf.Lerp(0.3f, 0f, normalizedCloudCover) : 1f;

        // Rain clouds are darker; the shader also derives opacity from cloud color, so compensate.
        float colorMultiplier = Mathf.Lerp(1f, RainCloudColorMultiplier, rainBlend);
        cloudAlpha /= colorMultiplier;

        cloudProperties.SetFloat("_CloudAlpha", cloudAlpha);
        cloudProperties.SetFloat("_Alpha_clip", alphaClip);
        cloudProperties.SetFloat("_VertexOffset", vertexOffset);

        Color cloudColor = cloudMaterial.GetColor("_CloudsColor");
        cloudColor.r *= colorMultiplier;
        cloudColor.g *= colorMultiplier;
        cloudColor.b *= colorMultiplier;
        cloudProperties.SetColor("_CloudsColor", cloudColor);

        float windRad = (90f - windDirection) * Mathf.Deg2Rad;
        Vector2 windDir = Application.IsPlaying(gameObject)
            ? new Vector2(Mathf.Cos(windRad), Mathf.Sin(windRad)) * windSpeed * 0.01f
            : Vector2.zero;

        cloudProperties.SetVector("_CloudSpeed", windDir);
        cloudProperties.SetVector("_DistortSpeed", windDir * 0.2f);
        cloudRenderer.SetPropertyBlock(cloudProperties);
    }

    public void SetClouds(float new_cloud_cover, float new_wind_speed, float new_wind_direction)
    {
        targetCloudCover = new_cloud_cover;
        windSpeed = new_wind_speed;
        windDirection = new_wind_direction;

        // First call (game start), edit mode, or no transition: jump straight to the target.
        if (!Application.isPlaying || cloudTransitionSeconds <= 0f || !initialized)
        {
            cloudCover = new_cloud_cover;
            rainBlend = rainySky ? 1f : 0f;
        }

        initialized = true;
        reportAt = Time.time + 3f;
        UpdateCloudShader();
    }

    public void SetClearSky()
    {
        rainySky = false;
        SetClouds(clearSkyCloudCover, windSpeed, windDirection);
    }

    public void SetPartlyCloudySky()
    {
        rainySky = false;
        SetClouds(15f, windSpeed, windDirection);
    }

    public void SetCloudySky()
    {
        rainySky = false;
        SetClouds(100f, windSpeed, windDirection);
    }

    public void SetRainySky()
    {
        rainySky = true;
        SetClouds(100f, windSpeed, windDirection);
    }
}
