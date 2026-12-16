using UnityEngine;

public class MenuGrassAppearance : MonoBehaviour
{
    [SerializeField] Terrain[] terrains;
    [SerializeField] Color healthyGrassColor = new Color(0.25f, 0.7f, 0.2f);
    [SerializeField] Color dryGrassColor = new Color(0.55f, 0.7f, 0.25f);
    [SerializeField] Vector4 groundDiffuseRemapMin = new Vector4(0.1f, 0.25f, 0.05f, 0f);
    [SerializeField] Vector4 groundDiffuseRemapMax = new Vector4(0.75f, 1f, 0.45f, 1f);

    TerrainData[] originalTerrainData;
    TerrainData[] menuTerrainData;
    TerrainLayer[] menuGroundLayers;

    void Awake()
    {
        if (terrains == null || terrains.Length == 0)
        {
            Debug.LogError("MenuGrassAppearance needs at least one Terrain.", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < terrains.Length; i++)
        {
            if (terrains[i] == null || terrains[i].terrainData == null)
            {
                Debug.LogError($"MenuGrassAppearance has a missing Terrain or TerrainData at index {i}.", this);
                enabled = false;
                return;
            }
        }

        originalTerrainData = new TerrainData[terrains.Length];
        menuTerrainData = new TerrainData[terrains.Length];
        menuGroundLayers = new TerrainLayer[terrains.Length];

        for (int i = 0; i < terrains.Length; i++)
        {
            Terrain terrain = terrains[i];
            TerrainData original = terrain.terrainData;
            TerrainData copy = Instantiate(original);
            copy.name = $"{original.name} (Main Menu)";

            originalTerrainData[i] = original;
            menuTerrainData[i] = copy;

            terrain.terrainData = copy;
            TerrainCollider terrainCollider = terrain.GetComponent<TerrainCollider>();
            if (terrainCollider != null) terrainCollider.terrainData = copy;

            TerrainLayer[] layers = copy.terrainLayers;
            if (layers.Length == 0)
            {
                Debug.LogWarning("MenuGrassAppearance found no terrain layers to color.", terrain);
            }
            else
            {
                TerrainLayer groundLayer = Instantiate(layers[0]);
                groundLayer.name = $"{layers[0].name} (Main Menu)";
                groundLayer.diffuseRemapMin = groundDiffuseRemapMin;
                groundLayer.diffuseRemapMax = groundDiffuseRemapMax;
                layers[0] = groundLayer;
                copy.terrainLayers = layers;
                menuGroundLayers[i] = groundLayer;
            }

            DetailPrototype[] prototypes = copy.detailPrototypes;
            if (prototypes.Length == 0)
            {
                Debug.LogWarning("MenuGrassAppearance found no terrain detail prototypes to color.", terrain);
                continue;
            }

            prototypes[0].healthyColor = healthyGrassColor;
            prototypes[0].dryColor = dryGrassColor;
            copy.detailPrototypes = prototypes;
            copy.RefreshPrototypes();
        }
    }

    void OnDestroy()
    {
        if (menuTerrainData == null) return;

        for (int i = 0; i < menuTerrainData.Length; i++)
        {
            Terrain terrain = terrains[i];
            if (terrain != null && terrain.terrainData == menuTerrainData[i])
            {
                terrain.terrainData = originalTerrainData[i];
            }

            if (terrain != null)
            {
                TerrainCollider terrainCollider = terrain.GetComponent<TerrainCollider>();
                if (terrainCollider != null && terrainCollider.terrainData == menuTerrainData[i])
                    terrainCollider.terrainData = originalTerrainData[i];
            }

            if (menuTerrainData[i] != null) Destroy(menuTerrainData[i]);
            if (menuGroundLayers[i] != null) Destroy(menuGroundLayers[i]);
        }
    }
}
