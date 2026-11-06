using UnityEditor;
using UnityEngine;

/// <summary>
/// Custom ShaderGUI for Custom/SpriteLitTransparent.
/// Shows foldout sections similar to the URP Sprite-Lit inspector:
///   Surface Inputs / Normal Map / Emission / Backlight / Advanced
/// </summary>
public class SpriteLitTransparentGUI : ShaderGUI
{
    // Foldout state — static so it persists while the Inspector stays open
    static bool s_SurfaceOpen    = true;
    static bool s_NormalOpen     = true;
    static bool s_EmissionOpen   = true;
    static bool s_BacklightOpen  = true;
    static bool s_AdvancedOpen   = false;

    // ── Lifecycle ────────────────────────────────────────────────────────────

    public override void AssignNewShaderToMaterial(Material material, Shader oldShader, Shader newShader)
    {
        base.AssignNewShaderToMaterial(material, oldShader, newShader);
        SyncKeywords(material);
    }

    public override void ValidateMaterial(Material material)
    {
        SyncKeywords(material);
    }

    // ── Inspector GUI ────────────────────────────────────────────────────────

    public override void OnGUI(MaterialEditor editor, MaterialProperty[] props)
    {
        var material = (Material)editor.target;

        EditorGUILayout.Space(2);

        // ── Surface Inputs ───────────────────────────────────────────────────
        s_SurfaceOpen = EditorGUILayout.BeginFoldoutHeaderGroup(s_SurfaceOpen, "Surface Inputs");
        if (s_SurfaceOpen)
        {
            EditorGUI.indentLevel++;

            var mainTex    = FindProperty("_MainTex",    props);
            var color      = FindProperty("_Color",      props);
            var metallic   = FindProperty("_Metallic",   props);
            var smoothness = FindProperty("_Smoothness", props);

            // _MainTex is [PerRendererData]: SpriteRenderer always overrides it at
            // runtime via MaterialPropertyBlock using the assigned Sprite's texture.
            // A texture set here acts as a fallback / material-preview only.
            bool spriteTexMissing = mainTex.textureValue == null;

            editor.TexturePropertySingleLine(
                new GUIContent("Sprite Texture",
                    spriteTexMissing
                        ? "No texture assigned — SpriteRenderer will supply the sprite texture at runtime via MaterialPropertyBlock."
                        : "Main sprite texture. Alpha controls transparency.\nSpriteRenderer overrides this at runtime with the assigned Sprite."),
                mainTex, color);

            if (spriteTexMissing)
            {
                var style = new GUIStyle(EditorStyles.miniLabel) { wordWrap = true };
                style.normal.textColor = new Color(0.6f, 0.8f, 1f);
                EditorGUILayout.LabelField(
                    "Sprite texture is provided by SpriteRenderer at runtime.",
                    style);
            }

            EditorGUI.indentLevel++;
            editor.TextureScaleOffsetProperty(mainTex);
            EditorGUI.indentLevel--;

            editor.ShaderProperty(metallic,   new GUIContent("Metallic",   "Metallic value (0 = dielectric, 1 = metal)."));
            editor.ShaderProperty(smoothness, new GUIContent("Smoothness", "Surface smoothness / glossiness."));

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // ── Normal Map ───────────────────────────────────────────────────────
        s_NormalOpen = EditorGUILayout.BeginFoldoutHeaderGroup(s_NormalOpen, "Normal Map");
        if (s_NormalOpen)
        {
            EditorGUI.indentLevel++;

            var useProp   = FindProperty("_UseNormalMap", props);
            var bumpMap   = FindProperty("_BumpMap",      props);
            var bumpScale = FindProperty("_BumpScale",    props);

            EditorGUI.BeginChangeCheck();
            bool enabled = EditorGUILayout.Toggle("Enable", useProp.floatValue > 0.5f);
            if (EditorGUI.EndChangeCheck())
            {
                useProp.floatValue = enabled ? 1f : 0f;
                SetKeyword(material, "_NORMALMAP", enabled);
            }

            using (new EditorGUI.DisabledScope(!enabled))
            {
                editor.TexturePropertySingleLine(
                    new GUIContent("Normal Map", "Tangent-space normal map. Scale controls intensity."),
                    bumpMap, enabled ? bumpScale : null);
            }

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // ── Emission ─────────────────────────────────────────────────────────
        s_EmissionOpen = EditorGUILayout.BeginFoldoutHeaderGroup(s_EmissionOpen, "Emission");
        if (s_EmissionOpen)
        {
            EditorGUI.indentLevel++;

            var useProp      = FindProperty("_UseEmission",   props);
            var emissionMap  = FindProperty("_EmissionMap",   props);
            var emissionColor = FindProperty("_EmissionColor", props);

            EditorGUI.BeginChangeCheck();
            bool enabled = EditorGUILayout.Toggle("Enable", useProp.floatValue > 0.5f);
            if (EditorGUI.EndChangeCheck())
            {
                useProp.floatValue = enabled ? 1f : 0f;
                SetKeyword(material, "_EMISSION", enabled);

                // Let GI system know whether emission contributes
                material.globalIlluminationFlags = enabled
                    ? material.globalIlluminationFlags & ~MaterialGlobalIlluminationFlags.EmissiveIsBlack
                    : material.globalIlluminationFlags |  MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            using (new EditorGUI.DisabledScope(!enabled))
            {
                editor.TexturePropertyWithHDRColor(
                    new GUIContent("Emission Map", "Emission texture multiplied by the HDR colour below."),
                    emissionMap, emissionColor, false);

                if (enabled)
                    editor.LightmapEmissionProperty(2);
            }

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // ── Backlight ────────────────────────────────────────────────────────
        s_BacklightOpen = EditorGUILayout.BeginFoldoutHeaderGroup(s_BacklightOpen, "Backlight (from behind)");
        if (s_BacklightOpen)
        {
            EditorGUI.indentLevel++;

            var edgeWidth = FindProperty("_BacklightEdgeWidth", props);
            editor.ShaderProperty(edgeWidth,
                new GUIContent("Edge Width",
                    "How far (in screen pixels) the backlight halo extends into opaque areas\n" +
                    "around transparent parts of the sprite.\n" +
                    "0 = only the transparent pixels glow.\n" +
                    "Higher values = wider, softer rim on the sprite edge."));

            EditorGUILayout.HelpBox(
                "When a 3D light hits the back of the sprite, only transparent pixels and " +
                "a soft border around them are illuminated. The opaque body stays dark.",
                MessageType.None);

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // ── Advanced ─────────────────────────────────────────────────────────
        s_AdvancedOpen = EditorGUILayout.BeginFoldoutHeaderGroup(s_AdvancedOpen, "Advanced");
        if (s_AdvancedOpen)
        {
            EditorGUI.indentLevel++;

            var cutoff = FindProperty("_Cutoff", props);
            editor.ShaderProperty(cutoff,
                new GUIContent("Shadow Alpha Cutoff",
                    "Minimum alpha for a pixel to cast a shadow.\n" +
                    "Pixels below this value are transparent to light."));

            EditorGUILayout.Space(6);

            editor.EnableInstancingField();
            editor.DoubleSidedGIField();
            editor.RenderQueueField();

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // Always show instancing when Advanced is collapsed
        if (!s_AdvancedOpen)
        {
            EditorGUILayout.Space(4);
            editor.EnableInstancingField();
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    static void SyncKeywords(Material material)
    {
        if (material.HasProperty("_UseNormalMap"))
            SetKeyword(material, "_NORMALMAP", material.GetFloat("_UseNormalMap") > 0.5f);

        if (material.HasProperty("_UseEmission"))
        {
            bool emissionOn = material.GetFloat("_UseEmission") > 0.5f;
            SetKeyword(material, "_EMISSION", emissionOn);
            material.globalIlluminationFlags = emissionOn
                ? material.globalIlluminationFlags & ~MaterialGlobalIlluminationFlags.EmissiveIsBlack
                : material.globalIlluminationFlags |  MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
    }

    static void SetKeyword(Material material, string keyword, bool on)
    {
        if (on) material.EnableKeyword(keyword);
        else    material.DisableKeyword(keyword);
    }
}
