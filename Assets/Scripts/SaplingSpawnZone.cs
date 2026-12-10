using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRSimpleInteractable), typeof(BoxCollider))]
public class SaplingSpawnZone : MonoBehaviour, IXRSelectFilter
{
    [SerializeField] XRGrabInteractable saplingPrefab;
    [SerializeField, Min(0f)] float handDetectionMargin = 0.1f;

    XRSimpleInteractable spawnZone;
    BoxCollider triggerZone;
    readonly HashSet<IXRSelectInteractor> blockedInteractors = new HashSet<IXRSelectInteractor>();

    public bool canProcess => isActiveAndEnabled;

    void Awake()
    {
        spawnZone = GetComponent<XRSimpleInteractable>();
        triggerZone = GetComponent<BoxCollider>();
    }

    void OnEnable()
    {
        if (!triggerZone.isTrigger)
        {
            Debug.LogError("SaplingSpawnZone requires its Box Collider to be a trigger.", this);
            enabled = false;
            return;
        }

        if (saplingPrefab == null || !saplingPrefab.gameObject.activeSelf || !saplingPrefab.enabled)
        {
            Debug.LogError("SaplingSpawnZone requires an active sapling prefab with an enabled XR Grab Interactable.", this);
            enabled = false;
            return;
        }

        spawnZone.selectFilters.Add(this);
        spawnZone.selectEntered.AddListener(OnZoneSelected);
    }

    void OnDisable()
    {
        spawnZone.selectEntered.RemoveListener(OnZoneSelected);
        spawnZone.selectFilters.Remove(this);
        StopAllCoroutines();
        blockedInteractors.Clear();
    }

    void Update()
    {
        blockedInteractors.RemoveWhere(interactor =>
            !(interactor is XRBaseInputInteractor input) || input == null ||
            !input.isActiveAndEnabled || !input.isSelectActive);
    }

    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
    {
        if (!(interactor is XRBaseInputInteractor input) || !input.isActiveAndEnabled ||
            blockedInteractors.Contains(interactor))
            return false;

        if (interactor.IsSelecting(spawnZone))
            return true;

        if (interactor.hasSelection)
            return false;

        Transform hand = GetHandTransform(input);
        if (hand == null)
            return false;

        Vector3 closest = triggerZone.ClosestPoint(hand.position);
        return (hand.position - closest).sqrMagnitude <= handDetectionMargin * handDetectionMargin;
    }

    void OnZoneSelected(SelectEnterEventArgs args)
    {
        if (!(args.interactorObject is XRBaseInputInteractor interactor))
            return;

        if (!interactor.keepSelectedTargetValid)
        {
            Debug.LogError("The controller's Keep Selected Target Valid must be enabled to hold spawned saplings.", interactor);
            return;
        }

        StartCoroutine(TransferSelection(args.manager, interactor));
    }

    IEnumerator TransferSelection(XRInteractionManager manager, XRBaseInputInteractor interactor)
    {
        // Wait until the zone's select event has finished before changing selection.
        yield return null;

        if (interactor == null || !interactor.isActiveAndEnabled || !interactor.isSelectActive ||
            !interactor.IsSelecting(spawnZone))
            yield break;

        Transform hand = GetHandTransform(interactor);
        if (hand == null || manager == null)
        {
            Debug.LogError("Cannot spawn a sapling without a controller attach transform and interaction manager.", this);
            yield break;
        }

        XRGrabInteractable sapling = Instantiate(saplingPrefab, hand.position, hand.rotation);
        blockedInteractors.Add(interactor);
        manager.SelectExit((IXRSelectInteractor)interactor, spawnZone);
        manager.SelectEnter((IXRSelectInteractor)interactor, sapling);

        if (!interactor.IsSelecting(sapling))
        {
            Debug.LogError("The controller could not select the spawned sapling. Check its interaction layers and grab settings.", this);
            Destroy(sapling.gameObject);
        }
    }

    static Transform GetHandTransform(XRBaseInputInteractor interactor)
    {
        if (interactor is NearFarInteractor nearFar)
            return nearFar.interactionAttachController?.transformToFollow;

        return interactor.GetAttachTransform(null);
    }
}
