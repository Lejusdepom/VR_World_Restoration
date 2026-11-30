using UnityEngine;

[ExecuteAlways]
public class CloudController : MonoBehaviour
{
    private const float RainCloudColorMultiplier = 0.75f;

    public Material cloudMaterial;

    [Tooltip("Controls the displacement of the cloud mesh.")]
    public float vertexOffset;

    [Range(0f, 100f)]
    [Tooltip("Cloud cover as a percentage.")]
    public float cloudCover;

    [Min(0f)]
    [Tooltip("Wind speed in km/h.")]
    public float windSpeed;

    [Range(0f, 360f)]
    [Tooltip("Wind direction in degrees.")]
    public float windDirection;

    private Renderer cloudRenderer;
    private MaterialPropertyBlock cloudProperties;
    private bool warnedAboutSetup;
    private bool rainySky;

    void OnEnable()
    {
        cloudRenderer = GetComponent<Renderer>();
        cloudProperties = new MaterialPropertyBlock();
        UpdateCloudShader();
    }

    void Update()
    {
        UpdateCloudShader();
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
                Debug.LogWarning("Assign the same cloud material to the Cloud Controller and the object's Renderer.", this);
                warnedAboutSetup = true;
            }
            return;
        }

        warnedAboutSetup = false;
        cloudRenderer.GetPropertyBlock(cloudProperties);

        float normalizedCloudCover = Mathf.Clamp01(cloudCover / 100f);
        float cloudAlpha = normalizedCloudCover > 0f ? Mathf.Lerp(0.5f, 6f, normalizedCloudCover) : 0f;
        float alphaClip = normalizedCloudCover > 0f ? Mathf.Lerp(0.3f, 0f, normalizedCloudCover) : 1f;

        // The shader also derives opacity from cloud color.
        if (rainySky) cloudAlpha /= RainCloudColorMultiplier;

        cloudProperties.SetFloat("_CloudAlpha", cloudAlpha);
        cloudProperties.SetFloat("_Alpha_clip", alphaClip);
        cloudProperties.SetFloat("_VertexOffset", vertexOffset);

        Color cloudColor = cloudMaterial.GetColor("_CloudsColor");
        if (rainySky)
        {
            cloudColor.r *= RainCloudColorMultiplier;
            cloudColor.g *= RainCloudColorMultiplier;
            cloudColor.b *= RainCloudColorMultiplier;
        }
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
        cloudCover = new_cloud_cover;
        windSpeed = new_wind_speed;
        windDirection = new_wind_direction;
        UpdateCloudShader();
    }

    public void SetClearSky()
    {
        rainySky = false;
        SetClouds(0f, windSpeed, windDirection);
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
