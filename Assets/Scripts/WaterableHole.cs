using UnityEngine;

public class WaterableHole : MonoBehaviour
{
    public Renderer dirtRenderer;
    public float secondsToWater = 2f;

    float wateredSeconds;
    int wateredDay = -1;
    int wateringProgressDay = -1;
    bool permanentlyWatered;
    public bool IsWatered => IsWateredToday;
    public bool IsWateredToday => wateredDay == DayManager.CurrentDay;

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

        if (!permanentlyWatered)
        {
            if (dirtRenderer == null)
            {
                Debug.LogError("WaterableHole: assign the DirtDisc renderer.", this);
            }
            else
            {
                Material material = dirtRenderer.sharedMaterial;
                if (material == null || !material.HasProperty("_BaseColor"))
                {
                    Debug.LogError("WaterableHole: dirt material needs a Base Color property.", this);
                }
                else
                {
                    Color color = material.GetColor("_BaseColor");
                    color.r *= 0.5f;
                    color.g *= 0.5f;
                    color.b *= 0.5f;

                    var properties = new MaterialPropertyBlock();
                    dirtRenderer.GetPropertyBlock(properties);
                    properties.SetColor("_BaseColor", color);
                    dirtRenderer.SetPropertyBlock(properties);
                }
            }

            permanentlyWatered = true;
        }

        wateredDay = DayManager.CurrentDay;
        Debug.Log("WaterableHole: watered today.", this);
    }
}