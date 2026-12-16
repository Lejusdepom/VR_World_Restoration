using System.Collections;
using UnityEngine;

/// <summary>
/// VR-safe fade: a big quad parented just in front of the headset camera
/// (screen-space overlays don't work properly in VR). Created automatically.
/// </summary>
public class ScreenFader : MonoBehaviour
{
    [Tooltip("Optional. Needs a _BaseColor or _Color property and a transparent blend mode. Defaults to Sprites/Default.")]
    public Material fadeMaterial;
    public Color color = Color.black;

    Renderer quadRenderer;
    Material material;
    float alpha;

    public IEnumerator FadeTo(float target, float duration)
    {
        if (!EnsureQuad()) yield break;

        float start = alpha;
        if (duration <= 0f)
        {
            SetAlpha(target);
            yield break;
        }

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            SetAlpha(Mathf.Lerp(start, target, t / duration));
            yield return null;
        }
        SetAlpha(target);
    }

    bool EnsureQuad()
    {
        if (quadRenderer != null) return true;

        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError("ScreenFader needs a camera tagged MainCamera.", this);
            return false;
        }

        float z = cam.nearClipPlane + 0.05f;

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Screen Fade";
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(cam.transform, false);
        quad.transform.localPosition = new Vector3(0f, 0f, z);
        quad.transform.localScale = Vector3.one * z * 12f;

        quadRenderer = quad.GetComponent<Renderer>();
        quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quadRenderer.receiveShadows = false;

        material = fadeMaterial != null ? new Material(fadeMaterial) : new Material(Shader.Find("Sprites/Default"));
        material.renderQueue = 3999;
        quadRenderer.sharedMaterial = material;

        SetAlpha(alpha);
        return true;
    }

    void SetAlpha(float a)
    {
        alpha = a;
        Color c = color;
        c.a = a;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", c);
        if (material.HasProperty("_Color")) material.SetColor("_Color", c);
        quadRenderer.enabled = a > 0.001f;
    }
}
