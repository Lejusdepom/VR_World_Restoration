using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable))]
public class WateringCan : MonoBehaviour
{
    const string WateringSoundPath = "Audio/WateringLoop";

    public Transform spout;
    public Transform uprightReference;
    public ParticleSystem waterParticles;
    public LayerMask waterableLayer;
    public float tiltAngle = 45f;
    public float waterDistance = 0.9f;

    XRGrabInteractable grab;
    AudioSource wateringAudio;
    AudioClip wateringSound;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        wateringSound = Resources.Load<AudioClip>(WateringSoundPath);
        if (wateringSound == null)
            Debug.LogError($"WateringCan: missing Resources/{WateringSoundPath} audio clip.", this);

        wateringAudio = gameObject.AddComponent<AudioSource>();
        wateringAudio.playOnAwake = false;
        wateringAudio.loop = true;
        wateringAudio.spatialBlend = 1f;
        wateringAudio.minDistance = 0.5f;
        wateringAudio.maxDistance = 8f;
        wateringAudio.volume = 0.7f;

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
            StopWateringSound();
            if (waterParticles.isPlaying)
                waterParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            return;
        }

        waterParticles.transform.rotation = Quaternion.LookRotation(Vector3.down);
        if (!waterParticles.isPlaying)
            waterParticles.Play();

        WaterableHole waterableHole = null;
        if (Physics.Raycast(spout.position, Vector3.down, out RaycastHit hit,
                waterDistance, waterableLayer, QueryTriggerInteraction.Collide))
        {
            waterableHole = hit.collider.GetComponentInParent<WaterableHole>();
        }

        if (waterableHole != null && !waterableHole.IsWatered)
        {
            waterableHole.AddWater(Time.deltaTime);
            if (!wateringAudio.isPlaying && wateringSound != null)
                wateringAudio.Play();
        }
        else
        {
            StopWateringSound();
        }
    }

    void OnDisable()
    {
        StopWateringSound();
        if (waterParticles != null)
            waterParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    void StopWateringSound()
    {
        if (wateringAudio != null && wateringAudio.isPlaying)
            wateringAudio.Stop();
    }
}