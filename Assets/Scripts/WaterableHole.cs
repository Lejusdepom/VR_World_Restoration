using UnityEngine;

public class WaterableHole : MonoBehaviour
{
    public Renderer dirtRenderer;
    public float secondsToWater = 2f;

    float wateredSeconds;
    int wateredDay = -1;
    int wateringProgressDay = -1;
    Color originalDirtColor;
    bool hasOriginalDirtColor;
    public bool IsWatered => IsWateredToday;
    public bool IsWateredToday => wateredDay == DayManager.CurrentDay;

    void OnEnable() => DayManager.DayChanged += OnDayChanged;
    void OnDisable() => DayManager.DayChanged -= OnDayChanged;

    void OnDayChanged(int day)
    {
        wateringProgressDay = -1;
        wateredSeconds = 0f;
        if (hasOriginalDirtColor)
            SetDirtColor(originalDirtColor);
    }

    public void AddWater(float seconds)
    {
        if (IsWateredToday) return;

        if (wateringProgressDay != DayManager.CurrentDay)
        {
            wateringProgressDay = DayManager.CurrentDay;
            wateredSeconds = 0f;
        }
        wateredSeconds += seconds;
        if (wateredSeconds < secondsToWater) return;

        if (!hasOriginalDirtColor && !CacheOriginalDirtColor()) return;

        Color wateredColor = originalDirtColor;
        wateredColor.r *= 0.5f;
        wateredColor.g *= 0.5f;
        wateredColor.b *= 0.5f;
        SetDirtColor(wateredColor);
        wateredDay = DayManager.CurrentDay;
        Debug.Log("WaterableHole: watered today.", this);
    }

    public bool WasWateredOnDay(int day) => wateredDay == day;

    bool CacheOriginalDirtColor()
    {
        if (dirtRenderer == null)
        {
            Debug.LogError("WaterableHole: assign the DirtDisc renderer.", this);
            return false;
        }

        Material material = dirtRenderer.sharedMaterial;
        if (material == null || !material.HasProperty("_BaseColor"))
        {
            Debug.LogError("WaterableHole: dirt material needs a Base Color property.", this);
            return false;
        }

        originalDirtColor = material.GetColor("_BaseColor");
        hasOriginalDirtColor = true;
        return true;
    }

    void SetDirtColor(Color color)
    {
        var properties = new MaterialPropertyBlock();
        dirtRenderer.GetPropertyBlock(properties);
        properties.SetColor("_BaseColor", color);
        dirtRenderer.SetPropertyBlock(properties);
    }
}