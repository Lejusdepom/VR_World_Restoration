using System.Collections.Generic;
using UnityEngine;

/// <summary>Add to the hole prefab that ShovelDigger spawns. Marks a spot where a sapling can be planted.</summary>
public class PlantingHole : MonoBehaviour
{
    public static readonly List<PlantingHole> All = new List<PlantingHole>();

    public bool IsUsed { get; set; }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public static PlantingHole FindNearest(Vector3 position, float maxDistance)
    {
        PlantingHole best = null;
        float bestSqr = maxDistance * maxDistance;
        foreach (PlantingHole hole in All)
        {
            if (hole.IsUsed) continue;
            Vector3 d = hole.transform.position - position;
            d.y = 0f; // ignore height so a sapling held above the hole still counts
            float sqr = d.sqrMagnitude;
            if (sqr <= bestSqr)
            {
                bestSqr = sqr;
                best = hole;
            }
        }
        return best;
    }
}
