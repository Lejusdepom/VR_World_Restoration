using UnityEngine;

/// <summary>
/// Paints terrain detail (grass) around every planted TreeGrowth. The patch grows each day
/// as the tree grows, and the grass prototype's colour shifts from dead to lush as total
/// coverage increases.
///
/// Setup: add a grass prototype to the Terrain (Paint Details tool > Edit Details) and set
/// Detail Layer to its index here.
/// </summary>
public class GrassRestorer : MonoBehaviour
{
    public Terrain terrain;
    [Min(0)] [Tooltip("Index of the terrain detail prototype to paint.")]
    public int detailLayer;
    [Range(1, 16)] public int maxDensity = 8;
    [Min(0.01f)] public float noiseScale = 0.4f;
    [Range(0f, 1f)] [Tooltip("Grass chance at the very edge of a patch (centre is always 100%).")]
    public float edgeChance = 0.15f;

    [Header("Greenness")]
    [Min(1f)] [Tooltip("Grass area (m²) at which the grass is fully lush.")]
    public float fullGreenArea = 600f;
    public Color deadHealthy = new Color(0.45f, 0.5f, 0.35f);
    public Color deadDry = new Color(0.5f, 0.45f, 0.35f);
    public Color aliveHealthy = new Color(0.25f, 0.7f, 0.2f);
    public Color aliveDry = new Color(0.55f, 0.7f, 0.25f);

    TerrainData data;
    int res;
    Vector3 size;
    float cellArea;
    bool[,] painted;
    int paintedCount;
    float noiseOffset;

    void Awake()
    {
        if (terrain == null) terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.LogError("GrassRestorer needs a Terrain.", this);
            enabled = false;
            return;
        }

#if UNITY_EDITOR
        // Work on a copy so play mode doesn't permanently edit the TerrainData asset.
        TerrainData copy = Instantiate(terrain.terrainData);
        terrain.terrainData = copy;
        TerrainCollider col = terrain.GetComponent<TerrainCollider>();
        if (col != null) col.terrainData = copy;
#endif

        data = terrain.terrainData;
        res = data.detailResolution;
        size = data.size;
        cellArea = (size.x / res) * (size.z / res);
        painted = new bool[res, res];
        noiseOffset = Random.Range(0f, 1000f);

        if (detailLayer >= data.detailPrototypes.Length)
        {
            Debug.LogError("GrassRestorer: Detail Layer index doesn't exist on this terrain.", this);
            enabled = false;
        }
    }

    void OnEnable()
    {
        DayManager.DayChanged += OnDayChanged;
        TreeGrowth.Planted += OnPlanted;
    }

    void OnDisable()
    {
        DayManager.DayChanged -= OnDayChanged;
        TreeGrowth.Planted -= OnPlanted;
    }

    void Start() => RepaintAll();

    void OnDayChanged(int day) => RepaintAll();

    void OnPlanted(TreeGrowth tree)
    {
        Paint(tree.transform.position, tree.GrassRadius);
        UpdateColor();
    }

    void RepaintAll()
    {
        foreach (TreeGrowth tree in TreeGrowth.Active)
            if (tree.IsPlanted)
                Paint(tree.transform.position, tree.GrassRadius);
        UpdateColor();
    }

    void Paint(Vector3 center, float radius)
    {
        Vector3 origin = terrain.transform.position;
        float cx = (center.x - origin.x) / size.x * res;
        float cz = (center.z - origin.z) / size.z * res;
        int rx = Mathf.CeilToInt(radius / size.x * res);
        int rz = Mathf.CeilToInt(radius / size.z * res);

        int x0 = Mathf.Clamp(Mathf.FloorToInt(cx) - rx, 0, res - 1);
        int z0 = Mathf.Clamp(Mathf.FloorToInt(cz) - rz, 0, res - 1);
        int x1 = Mathf.Clamp(Mathf.FloorToInt(cx) + rx, 0, res - 1);
        int z1 = Mathf.Clamp(Mathf.FloorToInt(cz) + rz, 0, res - 1);
        int w = x1 - x0 + 1;
        int h = z1 - z0 + 1;
        if (w <= 0 || h <= 0) return;

        int[,] layer = data.GetDetailLayer(x0, z0, w, h, detailLayer);

        for (int j = 0; j < h; j++)
        {
            for (int i = 0; i < w; i++)
            {
                float wx = (x0 + i + 0.5f) / res * size.x + origin.x;
                float wz = (z0 + j + 0.5f) / res * size.z + origin.z;
                float d = Mathf.Sqrt((wx - center.x) * (wx - center.x) + (wz - center.z) * (wz - center.z)) / radius;
                if (d > 1f) continue;

                // Fixed noise field: patches only ever grow outward, never flicker.
                float chance = Mathf.Lerp(1f, edgeChance, d);
                float n = Mathf.PerlinNoise(wx * noiseScale + noiseOffset, wz * noiseScale + noiseOffset);
                if (n > chance) continue;

                int value = Mathf.Max(1, Mathf.RoundToInt(maxDensity * Mathf.Lerp(1f, 0.4f, d)));
                if (value > layer[j, i]) layer[j, i] = value;

                if (!painted[z0 + j, x0 + i])
                {
                    painted[z0 + j, x0 + i] = true;
                    paintedCount++;
                }
            }
        }

        data.SetDetailLayer(x0, z0, detailLayer, layer);
    }

    void UpdateColor()
    {
        float coverage = Mathf.Clamp01(paintedCount * cellArea / fullGreenArea);

        DetailPrototype[] prototypes = data.detailPrototypes;
        DetailPrototype p = prototypes[detailLayer];
        p.healthyColor = Color.Lerp(deadHealthy, aliveHealthy, coverage);
        p.dryColor = Color.Lerp(deadDry, aliveDry, coverage);
        data.detailPrototypes = prototypes;
        data.RefreshPrototypes();
    }
}
