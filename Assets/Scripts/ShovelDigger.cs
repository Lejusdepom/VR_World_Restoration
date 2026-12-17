using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRGrabInteractable))]
public class ShovelDigger : MonoBehaviour
{
    const string DiggingSoundPath = "Audio/ShovelDig";

    [Tooltip("Empty child at the edge/tip of the blade")]
    public Transform bladeTip;
    public Terrain terrain;
    public GameObject holePrefab;
    public int requiredStrokes = 3;
    [Tooltip("Strokes within this distance count for the same hole")]
    public float clusterRadius = 0.6f;
    [Tooltip("How far below the surface the tip must be to count as inside dirt")]
    public float minDepth = 0.03f;
    [Min(0.01f)]
    [Tooltip("Minimum horizontal displacement of the blade while it is in the dirt")]
    public float minScoopDistance = 0.15f;
    [Range(0f, 1f)] public float hapticAmplitude = 0.5f;
    public float hapticInterval = 0.05f;

    XRGrabInteractable grab;
    bool inDirt;
    bool readyForStroke;
    Vector3 strokeCenter;
    Vector3 strokeEntry;
    Vector3 entrySum;
    bool reachedScoopDistance;
    int strokes;
    float nextHaptic;
    readonly List<Vector3> holes = new List<Vector3>();
    AudioSource diggingAudio;
    AudioClip diggingSound;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        if (terrain == null) terrain = Terrain.activeTerrain;

        diggingSound = Resources.Load<AudioClip>(DiggingSoundPath);
        if (diggingSound == null)
            Debug.LogError($"ShovelDigger: missing Resources/{DiggingSoundPath} audio clip.", this);

        diggingAudio = gameObject.AddComponent<AudioSource>();
        diggingAudio.playOnAwake = false;
        diggingAudio.spatialBlend = 1f;
        diggingAudio.minDistance = 0.5f;
        diggingAudio.maxDistance = 12f;
        diggingAudio.volume = 0.75f;
    }

    void Update()
    {
        if (bladeTip == null || terrain == null || !grab.isSelected)
        {
            inDirt = false;
            readyForStroke = false;
            return;
        }

        Vector3 p = bladeTip.position;
        bool insideTerrain = IsInsideTerrainXZ(p);
        if (!insideTerrain)
        {
            inDirt = false;
            readyForStroke = false;
            return;
        }

        float surface = terrain.SampleHeight(p) + terrain.transform.position.y;
        bool now = p.y < surface - minDepth;
        if (now)
        {
            if (!inDirt && readyForStroke)
            {
                BeginStroke(p);
                inDirt = true;
                readyForStroke = false;
            }
            if (inDirt && Flat(p - strokeEntry).sqrMagnitude >= minScoopDistance * minScoopDistance)
                reachedScoopDistance = true;

            if (Time.time >= nextHaptic)
            {
                SendHaptic();
                nextHaptic = Time.time + hapticInterval;
            }
        }
        else
        {
            if (inDirt) EndStroke();
            inDirt = false;
            readyForStroke = true;
        }
    }

    bool IsInsideTerrainXZ(Vector3 p)
    {
        Vector3 l = p - terrain.transform.position;
        Vector3 s = terrain.terrainData.size;
        return l.x >= 0 && l.z >= 0 && l.x <= s.x && l.z <= s.z;
    }

    void BeginStroke(Vector3 p)
    {
        strokeEntry = p;
        reachedScoopDistance = false;
    }

    void EndStroke()
    {
        if (!reachedScoopDistance) return;
        if (diggingSound != null) diggingAudio.PlayOneShot(diggingSound);

        if (strokes == 0 || Flat(strokeEntry - strokeCenter).magnitude > clusterRadius)
        {
            strokes = 0;
            entrySum = Vector3.zero;
            strokeCenter = strokeEntry;
        }

        entrySum += strokeEntry;
        strokes++;
        if (strokes < requiredStrokes) return;

        Vector3 holePosition = entrySum / strokes;
        strokes = 0;
        entrySum = Vector3.zero;
        SpawnHole(holePosition);
    }

    void SpawnHole(Vector3 pos)
    {
        foreach (var h in holes)
            if (Flat(h - pos).magnitude < clusterRadius) return;

        pos.y = terrain.SampleHeight(pos) + terrain.transform.position.y;
        Vector3 normal = terrain.terrainData.GetInterpolatedNormal(
            (pos.x - terrain.transform.position.x) / terrain.terrainData.size.x,
            (pos.z - terrain.transform.position.z) / terrain.terrainData.size.z);
        Quaternion rot = Quaternion.FromToRotation(Vector3.up, normal);
        if (holePrefab == null)
        {
            Debug.LogError("ShovelDigger requires a hole prefab.", this);
            return;
        }

        Instantiate(holePrefab, pos, rot);
        holes.Add(pos);
    }

    void SendHaptic()
    {
        foreach (var interactor in grab.interactorsSelecting)
        {
            if (interactor is IXRSelectInteractor si && si is Component c)
            {
                var player = c.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics.HapticImpulsePlayer>();
                if (player != null) player.SendHapticImpulse(hapticAmplitude, hapticInterval * 2f);
            }
        }
    }

    static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
}
