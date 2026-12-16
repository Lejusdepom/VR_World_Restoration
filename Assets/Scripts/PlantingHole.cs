using System.Collections.Generic;
using UnityEngine;

/// <summary>Add to the hole prefab that ShovelDigger spawns. Marks a spot where a sapling can be planted.</summary>
public class PlantingHole : MonoBehaviour
{
    public static readonly List<PlantingHole> All = new List<PlantingHole>();

    public bool IsUsed { get; set; }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    /// <summary>Nearest unused hole within maxDistance (horizontal), or null.</summary>
    public static PlantingHole FindNearest(Vector3 position, float maxDistance)
    {
        PlantingHole best = null;
        float bestSqr = maxDistance * maxDistance;
        foreach (PlantingHole hole in All)
        {
            if (hole.IsUsed) continue;
            float sqr = HorizontalSqr(hole.transform.position - position);
            if (sqr <= bestSqr)
            {
                bestSqr = sqr;
                best = hole;
            }
        }
        return best;
    }

    /// <summary>Horizontal distance to the nearest unused hole, or -1 if there is none.</summary>
    public static float NearestUnusedDistance(Vector3 position)
    {
        float best = float.MaxValue;
        foreach (PlantingHole hole in All)
        {
            if (hole.IsUsed) continue;
            best = Mathf.Min(best, HorizontalSqr(hole.transform.position - position));
        }
        return best == float.MaxValue ? -1f : Mathf.Sqrt(best);
    }

    static float HorizontalSqr(Vector3 d)
    {
        d.y = 0f;
        return d.sqrMagnitude;
    }
}
