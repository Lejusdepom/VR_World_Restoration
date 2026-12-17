using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Restores the terrain around planted trees:
///  - paints grass (terrain detail) around every planted TreeGrowth, spreading as the tree grows;
///  - shifts ALL grass colours from how they look now (health 0) to livelier colours (health 1);
///  - makes the ground texture itself greener as health grows, by building a tinted copy of each
///    ground layer's texture (works with any terrain shader). Needs GroundTint.shader in a Resources folder.
///
/// Setup: add the grass prototype to the Terrain (Paint Details > Edit Details) and set Detail Layer to its index.
/// </summary>
public class GrassRestorer : MonoBehaviour
{
    public Terrain terrain;
    [Min(0)]
    [Tooltip("Index of the terrain detail prototype to paint.")]
    public int detailLayer;
    [Range(1, 16)] public int maxDensity = 8;
    [Min(0.01f)] public float noiseScale = 0.4f;
    [Range(0f, 1f)]
    [Tooltip("Grass chance at the very edge of a patch (centre is always 100%).")]
    public float edgeChance = 0.15f;

    [System.Serializable]
    public class HealthDetail
    {
        [Min(0)]
        [Tooltip("Terrain detail index (not the grass one).")]
        public int detailIndex = 1;
        [Range(0f, 1f)]
        [Tooltip("Appears once health reaches this. 0.5 = 50%.")]
        public float appearsAtHealth = 0.5f;
        [Tooltip("Also spawn it around planted trees. Anything hand-painted on the terrain appears either way.")]
        public bool spawnAroundTrees = true;
        [Range(1, 16)] public int density = 3;
        [Range(0f, 1f)]
        [Tooltip("How much of each tree patch it can cover. Lower = sparser.")]
        public float coverage = 0.5f;

        [System.NonSerialized] public int[,] painted;
        [System.NonSerialized] public bool shown;
    }

    [Header("Details unlocked by health (flowers, bushes, etc.)")]
    public HealthDetail[] healthDetails = { };

    [Header("Grass wind (calms the waving and the light/dark shimmer in the grass)")]
    [Tooltip("Overrides the Terrain's wind settings for the grass.")]
    public bool overrideWind = true;
    [Range(0f, 1f)]
    [Tooltip("Terrain Settings > Wind Settings for Grass > Bending. 0 = grass doesn't bend or shimmer.")]
    public float windBending = 0.15f;
    [Range(0f, 1f)] public float windSpeed = 0.2f;
    [Range(0f, 1f)] public float windSize = 0.2f;

    [Header("Grass colours at full health (at zero health the grass keeps its current colours)")]
    public Color aliveHealthy = new Color(0.25f, 0.7f, 0.2f);
    public Color aliveDry = new Color(0.55f, 0.7f, 0.25f);

    [Header("Ground texture at full health")]
    public bool recolorGround = true;
    [Tooltip("Tint every terrain layer. Turn off to tint only the layer below.")]
    public bool recolorAllGroundLayers = true;
    [Min(0)] public int groundLayerIndex = 0;
    [Range(0.3f, 2.5f)]
    [Tooltip("How the ground follows health. 1 = directly (changes from the first tree). Higher = changes later.")]
    public float groundResponse = 1f;
    [Tooltip("Colours of the ground texture are multiplied by this at full health (red, green, blue). Lower red/blue + higher green = greener.")]
    public Vector3 aliveGroundTint = new Vector3(0.7f, 1.2f, 0.5f);
    [Range(0f, 2f)]
    [Tooltip("1 = unchanged colour strength. Above 1 = more vivid.")]
    public float aliveGroundSaturation = 1.3f;
    [Range(256, 2048)]
    [Tooltip("Largest size of the tinted ground textures (lower = less memory).")]
    public int groundTextureMaxSize = 1024;

    TerrainData data;
    int res;
    Vector3 size;
    float noiseOffset;

    Color[] deadHealthy;
    Color[] deadDry;
    TerrainLayer[] layers;
    TerrainLayer[] originalLayers;
    readonly List<int> groundIndices = new List<int>();
    readonly Dictionary<int, Texture2D> tintedTextures = new Dictionary<int, Texture2D>();
    Material tintMaterial;
    bool warnedAboutShader;

    void Awake()
    {
        if (terrain == null) terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.LogError("GrassRestorer needs a Terrain.", this);
            enabled = false;
            return;
        }

        // Work on a copy so the TerrainData asset is never edited (hidden details would be lost).
        TerrainData copy = Instantiate(terrain.terrainData);
        terrain.terrainData = copy;
        TerrainCollider col = terrain.GetComponent<TerrainCollider>();
        if (col != null) col.terrainData = copy;

        data = terrain.terrainData;
        res = data.detailResolution;
        size = data.size;
        if (overrideWind)
        {
            data.wavingGrassStrength = windBending;
            data.wavingGrassSpeed = windSpeed;
            data.wavingGrassAmount = windSize;
        }
        noiseOffset = Random.Range(0f, 1000f);

        DetailPrototype[] prototypes = data.detailPrototypes;
        if (detailLayer >= prototypes.Length)
        {
            Debug.LogError("GrassRestorer: Detail Layer index doesn't exist on this terrain.", this);
            enabled = false;
            return;
        }

        // Remember the hand-painted details, then hide them until health is high enough.
        foreach (HealthDetail d in healthDetails)
        {
            if (d.detailIndex >= prototypes.Length || d.detailIndex == detailLayer)
            {
                Debug.LogWarning($"GrassRestorer: detail index {d.detailIndex} is missing or is the grass layer, skipping.", this);
                continue;
            }
            d.painted = data.GetDetailLayer(0, 0, res, res, d.detailIndex);
            data.SetDetailLayer(0, 0, d.detailIndex, new int[res, res]);
        }

        // Remember how the grass looks now: that is the "dead" look.
        deadHealthy = new Color[prototypes.Length];
        deadDry = new Color[prototypes.Length];
        for (int i = 0; i < prototypes.Length; i++)
        {
            deadHealthy[i] = prototypes[i].healthyColor;
            deadDry[i] = prototypes[i].dryColor;
        }

        layers = data.terrainLayers;
        originalLayers = (TerrainLayer[])layers.Clone();
        if (recolorGround)
        {
            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i] == null || layers[i].diffuseTexture == null) continue;
                if (!recolorAllGroundLayers && i != groundLayerIndex) continue;
                groundIndices.Add(i);
            }

            if (groundIndices.Count == 0)
                Debug.LogWarning("GrassRestorer: no terrain layers with a diffuse texture found to recolour.", this);
        }
    }

    void OnEnable()
    {
        DayManager.DayChanged += OnDayChanged;
        TreeGrowth.Planted += OnPlanted;
        EnvironmentHealth.Changed += OnHealthChanged;
    }

    void OnDisable()
    {
        DayManager.DayChanged -= OnDayChanged;
        TreeGrowth.Planted -= OnPlanted;
        EnvironmentHealth.Changed -= OnHealthChanged;
    }

    void OnDestroy()
    {
        foreach (Texture2D t in tintedTextures.Values)
            if (t != null) Destroy(t);
        if (tintMaterial != null) Destroy(tintMaterial);
    }

    void Start() => Refresh();
    void OnDayChanged(int day) => Refresh();
    void OnPlanted(TreeGrowth tree) => Refresh();
    void OnHealthChanged(float health) => UpdateHealthDetails();

    // Colours first, then the grass patches, so a colour update can never wipe painted grass.
    void Refresh()
    {
        float grassT = EnvironmentHealth.Visual;
        float groundT = Mathf.Pow(EnvironmentHealth.Value, groundResponse);
        ApplyColors(grassT, groundT);
        Debug.Log($"GrassRestorer: grass at {grassT:P0}, ground at {groundT:P0} ({groundIndices.Count} ground layer(s) tinted).", this);

        foreach (TreeGrowth tree in TreeGrowth.Active)
            if (tree.IsPlanted)
                Paint(tree.transform.position, tree.GrassRadius, detailLayer, maxDensity, 1f);

        UpdateHealthDetails();
    }

    void UpdateHealthDetails()
    {
        foreach (HealthDetail d in healthDetails)
        {
            if (d.painted == null) continue;

            bool unlocked = EnvironmentHealth.Value >= d.appearsAtHealth - 0.0001f;
            if (unlocked != d.shown)
            {
                d.shown = unlocked;
                data.SetDetailLayer(0, 0, d.detailIndex, unlocked ? d.painted : new int[res, res]);
            }

            if (!unlocked || !d.spawnAroundTrees) continue;

            foreach (TreeGrowth tree in TreeGrowth.Active)
                if (tree.IsPlanted)
                    Paint(tree.transform.position, tree.GrassRadius, d.detailIndex, d.density, d.coverage);
        }
    }

    void ApplyColors(float t, float groundT)
    {
        DetailPrototype[] prototypes = data.detailPrototypes;
        for (int i = 0; i < prototypes.Length && i < deadHealthy.Length; i++)
        {
            prototypes[i].healthyColor = Color.Lerp(deadHealthy[i], aliveHealthy, t);
            prototypes[i].dryColor = Color.Lerp(deadDry[i], aliveDry, t);
        }
        data.detailPrototypes = prototypes;
        data.RefreshPrototypes();

        if (groundIndices.Count == 0) return;

        List<Object> toDestroy = new List<Object>();
        foreach (int i in groundIndices)
        {
            if (layers[i] != originalLayers[i]) toDestroy.Add(layers[i]);
            if (tintedTextures.TryGetValue(i, out Texture2D oldTexture))
            {
                toDestroy.Add(oldTexture);
                tintedTextures.Remove(i);
            }

            // A fresh copy of the layer each time, so the terrain definitely notices the change.
            TerrainLayer clone = Instantiate(originalLayers[i]);
            clone.name = originalLayers[i].name + " (Restored)";

            if (groundT > 0.001f)
            {
                Texture2D tinted = BuildTintedTexture(originalLayers[i].diffuseTexture, groundT);
                if (tinted != null)
                {
                    clone.diffuseTexture = tinted;
                    tintedTextures[i] = tinted;
                }
            }
            layers[i] = clone;
        }

        data.terrainLayers = layers;
        terrain.Flush();
        foreach (Object o in toDestroy) Destroy(o);
    }

    Texture2D BuildTintedTexture(Texture source, float t)
    {
        if (tintMaterial == null)
        {
            Shader shader = Resources.Load<Shader>("GroundTint");
            if (shader == null)
            {
                if (!warnedAboutShader)
                {
                    warnedAboutShader = true;
                    Debug.LogWarning("GrassRestorer: put GroundTint.shader inside a folder named 'Resources' " +
                                     "(Assets/Resources) so the ground can turn green.", this);
                }
                return null;
            }
            tintMaterial = new Material(shader);
        }

        Vector3 tint = Vector3.Lerp(Vector3.one, aliveGroundTint, t);
        tintMaterial.SetVector("_Tint", new Vector4(tint.x, tint.y, tint.z, 1f));
        tintMaterial.SetFloat("_Saturation", Mathf.Lerp(1f, aliveGroundSaturation, t));

        int w = Mathf.Min(source.width, groundTextureMaxSize);
        int h = Mathf.Min(source.height, groundTextureMaxSize);
        RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture previous = RenderTexture.active;
        Texture2D result = null;

        try
        {
            Graphics.Blit(source, rt, tintMaterial);
            RenderTexture.active = rt;

            result = new Texture2D(w, h, TextureFormat.RGBA32, true, false);
            result.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            result.wrapMode = source.wrapMode;
            result.filterMode = FilterMode.Bilinear;
            result.anisoLevel = source.anisoLevel;
            result.Apply(true, true); // build mipmaps, then free the CPU copy
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("GrassRestorer: couldn't tint a ground texture: " + e.Message, this);
            if (result != null) Destroy(result);
            result = null;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
        }
        return result;
    }

    void Paint(Vector3 center, float radius, int detailIndex, int density, float coverage)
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

        int[,] layer = data.GetDetailLayer(x0, z0, w, h, detailIndex);

        for (int j = 0; j < h; j++)
        {
            for (int i = 0; i < w; i++)
            {
                float wx = (x0 + i + 0.5f) / res * size.x + origin.x;
                float wz = (z0 + j + 0.5f) / res * size.z + origin.z;
                float d = Mathf.Sqrt((wx - center.x) * (wx - center.x) + (wz - center.z) * (wz - center.z)) / radius;
                if (d > 1f) continue;

                // Fixed noise field: patches only ever grow outward, never flicker.
                float chance = Mathf.Lerp(1f, edgeChance, d) * coverage;
                float offset = noiseOffset + detailIndex * 37.3f; // a different pattern per detail
                float n = Mathf.PerlinNoise(wx * noiseScale + offset, wz * noiseScale + offset);
                if (n > chance) continue;

                int value = Mathf.Max(1, Mathf.RoundToInt(density * Mathf.Lerp(1f, 0.4f, d)));
                if (value > layer[j, i]) layer[j, i] = value;
            }
        }

        data.SetDetailLayer(x0, z0, detailIndex, layer);
    }
}