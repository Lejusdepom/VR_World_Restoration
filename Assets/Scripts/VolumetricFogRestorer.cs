using System;
using System.Text;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class FogColorEvent : UnityEvent<Color> { }

/// <summary>
/// Makes volumetric fog follow the scene fog colour, which SkyRestorer shifts from grey to the sky's colour
/// as health grows, and makes it more transparent as the land heals.
/// Works with fog that is a mesh/plane material, a particle system, or any asset through the event
/// (the colour passed to the event has its alpha set to the current fog strength).
/// </summary>
public class VolumetricFogRestorer : MonoBehaviour
{
    [Serializable]
    public class MaterialTarget
    {
        public Renderer renderer;
        [Tooltip("Colour property of the fog material, e.g. _Color, _BaseColor, _FogColor, _TintColor.")]
        public string colorProperty = "_Color";
        [NonSerialized] public float alpha = 1f;
        [NonSerialized] public bool ready;
    }

    public MaterialTarget[] materialTargets = { };
    public ParticleSystem[] particleTargets = { };

    [Tooltip("Hook up any fog asset here: pick its colour setter (a property or method that takes a Color).")]
    public FogColorEvent onFogColorChanged;

    [Range(0f, 2f)] [Tooltip("Multiplies the colour. Lower it if the fog looks too bright.")]
    public float brightness = 1f;

    [Range(0f, 1f)] [Tooltip("How visible the fog is at full health compared to now. 0.3 = 30% as strong.")]
    public float healedOpacity = 0.01f;

    MaterialPropertyBlock block;
    float[] particleAlpha;
    Color last = new Color(-1f, -1f, -1f, -1f);
    float lastStrength = -1f;

    void Awake()
    {
        block = new MaterialPropertyBlock();

        foreach (MaterialTarget target in materialTargets)
        {
            if (target.renderer == null) continue;
            Material material = target.renderer.sharedMaterial;
            if (material != null && material.HasProperty(target.colorProperty))
            {
                target.alpha = material.GetColor(target.colorProperty).a;
                target.ready = true;
            }
            else
            {
                Debug.LogWarning($"VolumetricFogRestorer: '{target.renderer.name}' has no colour property " +
                                 $"'{target.colorProperty}'. Available colour properties: {ListColorProperties(material)}", this);
            }
        }

        particleAlpha = new float[particleTargets.Length];
        for (int i = 0; i < particleTargets.Length; i++)
            if (particleTargets[i] != null)
                particleAlpha[i] = particleTargets[i].main.startColor.color.a;
    }

    void LateUpdate()
    {
        Color c = RenderSettings.fogColor;
        float strength = Mathf.Lerp(1f, healedOpacity, SkyRestorer.ShownHealth);

        bool sameColor = Mathf.Approximately(c.r, last.r) && Mathf.Approximately(c.g, last.g) && Mathf.Approximately(c.b, last.b);
        if (sameColor && Mathf.Approximately(strength, lastStrength)) return;

        last = c;
        lastStrength = strength;
        Apply(c, strength);
    }

    void Apply(Color fog, float strength)
    {
        Color tint = new Color(fog.r * brightness, fog.g * brightness, fog.b * brightness, strength);

        foreach (MaterialTarget target in materialTargets)
        {
            if (target.renderer == null || !target.ready) continue;
            target.renderer.GetPropertyBlock(block);
            block.SetColor(target.colorProperty, new Color(tint.r, tint.g, tint.b, target.alpha * strength));
            target.renderer.SetPropertyBlock(block);
        }

        for (int i = 0; i < particleTargets.Length; i++)
        {
            if (particleTargets[i] == null) continue;
            ParticleSystem.MainModule main = particleTargets[i].main;
            main.startColor = new Color(tint.r, tint.g, tint.b, particleAlpha[i] * strength);
        }

        onFogColorChanged?.Invoke(tint);
    }

    static string ListColorProperties(Material material)
    {
        if (material == null) return "(no material)";
        StringBuilder sb = new StringBuilder();
        Shader shader = material.shader;
        for (int i = 0; i < shader.GetPropertyCount(); i++)
        {
            if (shader.GetPropertyType(i) == UnityEngine.Rendering.ShaderPropertyType.Color)
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(shader.GetPropertyName(i));
            }
        }
        return sb.Length > 0 ? sb.ToString() : "(none)";
    }
}
