using UnityEngine;
using Unity.XR.CoreUtils;

[DisallowMultipleComponent]
public class XROriginTerrainAligner : MonoBehaviour
{
    void Start()
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.LogError("XROriginTerrainAligner requires an active Terrain.", this);
            return;
        }

        XROrigin xrOrigin = FindFirstObjectByType<XROrigin>();
        if (xrOrigin == null)
        {
            Debug.LogError("XROriginTerrainAligner could not find an active XR Origin.", this);
            return;
        }

        Vector3 position = xrOrigin.transform.position;
        float groundHeight = terrain.SampleHeight(position) + terrain.transform.position.y;
        float previousHeight = position.y;
        position.y = groundHeight;
        xrOrigin.transform.position = position;

        Debug.Log($"Aligned XR Origin to terrain (Y: {previousHeight:F2} -> {groundHeight:F2}).", this);
    }
}
