using UnityEngine;

public class SnapToTerrain : MonoBehaviour
{
    void Start()
    {
        Terrain t = Terrain.activeTerrain;
        Vector3 p = transform.position;
        p.y = t.SampleHeight(p) + t.transform.position.y;
        transform.position = p;
    }
}