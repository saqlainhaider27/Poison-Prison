using UnityEngine;

public static class VisualUtil {
    private static Shader _transparentShader;

    public static void SetColor(GameObject go, Color color, float emission = 0f, bool transparent = false) {
        Renderer r = go.GetComponent<Renderer>();
        if (r == null) {
            return;
        }
        if (transparent) {
            if (_transparentShader == null) {
                _transparentShader = Shader.Find("Sprites/Default");
            }
            if (_transparentShader != null) {
                r.material = new Material(_transparentShader);
            }
        }
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Material m = r.material;
        m.color = color;
        if (emission > 0f && m.HasProperty("_EmissionColor")) {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * emission);
        }
    }

    public static void SetColor(Renderer r, Color color) {
        if (r != null) {
            r.material.color = color;
        }
    }
}
