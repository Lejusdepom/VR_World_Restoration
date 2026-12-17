using UnityEngine;

public class WaterableHole : MonoBehaviour
{
    public Renderer dirtRenderer;
    public float secondsToWater = 2f;

    float wateredSeconds;
    bool watered;
    public bool IsWatered => watered;

    public void AddWater(float seconds)
    {
        if (watered) return;

        wateredSeconds += seconds;
        if (wateredSeconds < secondsToWater) return;

        if (dirtRenderer == null)
        {
            Debug.LogError("WaterableHole: assign the DirtDisc renderer.", this);
            return;
        }

        Material material = dirtRenderer.sharedMaterial;
        if (material == null || !material.HasProperty("_BaseColor"))
        {
            Debug.LogError("WaterableHole: dirt material needs a Base Color property.", this);
            return;
        }

        Color color = material.GetColor("_BaseColor");
        color.r *= 0.5f;
        color.g *= 0.5f;
        color.b *= 0.5f;

        var properties = new MaterialPropertyBlock();
        dirtRenderer.GetPropertyBlock(properties);
        properties.SetColor("_BaseColor", color);
        dirtRenderer.SetPropertyBlock(properties);

        watered = true;
        Debug.Log("WaterableHole: watered.", this);
    }
}