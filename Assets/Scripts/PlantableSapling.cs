using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Put on the sapling prefab (next to XR Grab Interactable and TreeGrowth, with Start Planted off).
/// When the player lets go within Plant Distance of an unused hole, the sapling snaps into it,
/// becomes ungrabbable and starts growing.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable), typeof(TreeGrowth))]
public class PlantableSapling : MonoBehaviour
{
    [Min(0.1f)] public float plantDistance = 0.6f;

    XRGrabInteractable grab;
    TreeGrowth growth;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        growth = GetComponent<TreeGrowth>();
    }

    void OnEnable() => grab.selectExited.AddListener(OnReleased);
    void OnDisable() => grab.selectExited.RemoveListener(OnReleased);

    void OnReleased(SelectExitEventArgs args)
    {
        if (growth.IsPlanted) return;

        PlantingHole hole = PlantingHole.FindNearest(transform.position, plantDistance);
        if (hole == null) return;

        hole.IsUsed = true;
        transform.SetPositionAndRotation(hole.transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));

        if (TryGetComponent(out Rigidbody body))
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
        }

        growth.Plant();
        grab.enabled = false;
    }
}
