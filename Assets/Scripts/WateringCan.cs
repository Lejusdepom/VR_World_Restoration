using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable))]
public class WateringCan : MonoBehaviour
{
    public Transform spout;
    public Transform uprightReference;
    public ParticleSystem waterParticles;
    public LayerMask waterableLayer;
    public float tiltAngle = 45f;
    public float waterDistance = 0.9f;

    XRGrabInteractable grab;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();

        if (spout == null || uprightReference == null || waterParticles == null)
        {
            Debug.LogError("WateringCan: assign the spout, upright reference and particles.", this);
            enabled = false;
        }
    }

    void Update()
    {
        bool pouring = grab.isSelected &&
            Vector3.Angle(uprightReference.up, Vector3.up) >= tiltAngle;

        if (!pouring)
        {
            if (waterParticles.isPlaying)
                waterParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            return;
        }

        waterParticles.transform.rotation = Quaternion.LookRotation(Vector3.down);
        if (!waterParticles.isPlaying)
            waterParticles.Play();

        if (Physics.Raycast(spout.position, Vector3.down, out RaycastHit hit,
                waterDistance, waterableLayer, QueryTriggerInteraction.Collide))
        {
            WaterableHole hole = hit.collider.GetComponentInParent<WaterableHole>();
            if (hole != null)
                hole.AddWater(Time.deltaTime);
        }
    }

    void OnDisable()
    {
        if (waterParticles != null)
            waterParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}