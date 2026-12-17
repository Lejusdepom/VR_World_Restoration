using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Put on the sapling prefab (next to XR Grab Interactable and TreeGrowth, with Start Planted OFF).
/// When the player lets go within Plant Distance of an unused hole, the sapling snaps into it,
/// starts growing, and one frame later every interactable and collider on it is destroyed,
/// so it can't be grabbed any more. Messages show in the VR Debug Log.
/// </summary>
[DefaultExecutionOrder(-100)] // runs before TreeGrowth.Awake so Start Planted can be overridden
[RequireComponent(typeof(TreeGrowth))]
public class PlantableSapling : MonoBehaviour, IXRSelectFilter
{
    [Min(0.1f)] public float plantDistance = 1f;
    [Tooltip("Destroy the colliders when planted (the tree then no longer blocks the player). Turn off to keep the trunk solid.")]
    public bool removeCollidersWhenPlanted = true;

    XRGrabInteractable grab;
    TreeGrowth growth;
    bool plantedHere;
    bool locked;
    int lockAtFrame;
    Vector3 plantedPosition;
    float plantedYaw;

    // Select filter: once planted, nothing can select this sapling any more.
    public bool canProcess => isActiveAndEnabled;
    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) => !plantedHere;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        growth = GetComponent<TreeGrowth>();
        growth.startPlanted = false; // a sapling is only planted when it is put in a hole
        if (grab == null)
            Debug.LogError("PlantableSapling: this object has no XR Grab Interactable.", this);
    }

    void Start()
    {
        if (growth.IsPlanted && !plantedHere)
        {
            Debug.LogWarning("PlantableSapling: the tree was marked as planted before being placed (Start Planted). Forcing it off.", this);
            growth.ForceUnplanted();
        }
    }

    void OnEnable()
    {
        if (grab == null) return;
        grab.selectExited.AddListener(OnReleased);
        grab.selectEntered.AddListener(OnSelected);
        grab.selectFilters.Add(this);
    }

    void OnDisable()
    {
        if (grab == null) return; // destroyed when planted
        grab.selectExited.RemoveListener(OnReleased);
        grab.selectEntered.RemoveListener(OnSelected);
        grab.selectFilters.Remove(this);
    }

    void OnSelected(SelectEnterEventArgs args)
    {
        Debug.Log($"PlantableSapling: sapling #{GetInstanceID()} grabbed (planted: {plantedHere}).", this);
        if (plantedHere) CancelSelections();
    }

    void OnReleased(SelectExitEventArgs args)
    {
        Debug.Log($"PlantableSapling: sapling #{GetInstanceID()} released.", this);
        if (plantedHere) return;

        if (growth.IsPlanted)
        {
            Debug.LogWarning("PlantableSapling: Tree Growth has 'Start Planted' ticked, so this sapling counts as " +
                             "planted already and can't be placed. Untick it on the sapling prefab.", this);
            return;
        }

        if (PlantingHole.All.Count == 0)
        {
            Debug.LogWarning("PlantableSapling: there are no holes with a PlantingHole component. " +
                             "Add PlantingHole to the hole prefab that ShovelDigger spawns.", this);
            return;
        }

        PlantingHole hole = PlantingHole.FindNearest(transform.position, plantDistance);
        if (hole == null)
        {
            float nearest = PlantingHole.NearestUnusedDistance(transform.position);
            string detail = nearest < 0f
                ? "every hole already has a tree"
                : $"the nearest free hole is {nearest:F2} m away (Plant Distance is {plantDistance:F2} m)";
            Debug.Log("PlantableSapling: not planted, " + detail + ".", this);
            return;
        }

        if (!DayManager.TryUsePlantingSlot())
        {
            Debug.Log("PlantableSapling: daily limit of 3 trees reached. Sleep to plant more.", this);
            return;
        }

        hole.IsUsed = true;
        plantedHere = true; // the select filter now refuses every grab
        growth.SetWateringHole(hole.GetComponent<WaterableHole>());

        plantedPosition = hole.transform.position;
        plantedYaw = transform.eulerAngles.y;
        transform.SetPositionAndRotation(plantedPosition, Quaternion.Euler(0f, plantedYaw, 0f));

        // The grab interactable finishes its own release (restoring physics, applying the throw)
        // after this event, so the full lock happens a frame later, in Update.
        lockAtFrame = Time.frameCount + 1;

        try
        {
            growth.Plant();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e, this);
        }
    }

    void Update()
    {
        if (plantedHere && !locked && Time.frameCount >= lockAtFrame)
            Lock();
    }

    void Lock()
    {
        locked = true;
        transform.SetPositionAndRotation(plantedPosition, Quaternion.Euler(0f, plantedYaw, 0f));

        CancelSelections();

        int interactableCount = 0;
        foreach (XRBaseInteractable interactable in GetComponentsInChildren<XRBaseInteractable>(true))
        {
            interactable.enabled = false;
            Destroy(interactable);
            interactableCount++;
        }

        int colliderCount = 0;
        if (removeCollidersWhenPlanted)
        {
            foreach (Collider c in GetComponentsInChildren<Collider>(true))
            {
                c.enabled = false;
                Destroy(c);
                colliderCount++;
            }
        }

        if (TryGetComponent(out Rigidbody body))
        {
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            body.isKinematic = true;
        }

        Debug.Log($"PlantableSapling: sapling #{GetInstanceID()} planted and locked " +
                  $"({interactableCount} interactable(s), {colliderCount} collider(s) removed).", this);
    }

    void CancelSelections()
    {
        foreach (XRBaseInteractable interactable in GetComponentsInChildren<XRBaseInteractable>(true))
        {
            try
            {
                if (interactable.isSelected && interactable.interactionManager != null)
                    interactable.interactionManager.CancelInteractableSelection((IXRSelectInteractable)interactable);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e, this);
            }
        }
    }
}
