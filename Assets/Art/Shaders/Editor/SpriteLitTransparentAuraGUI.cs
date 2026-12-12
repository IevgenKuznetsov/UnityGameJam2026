using UnityEditor;
using UnityEngine;

/// <summary>
/// Custom ShaderGUI for Custom/SpriteLitTransparentAura.
/// Extends the base SpriteLitTransparent inspector with a Magic Aura section.
/// </summary>
public class SpriteLitTransparentAuraGUI : ShaderGUI
{
    static bool s_SurfaceOpen    = true;
    static bool s_NormalOpen     = true;
    static bool s_EmissionOpen   = true;
    static bool s_AuraOpen       = true;
    static bool s_BacklightOpen  = true;
    static bool s_AdvancedOpen   = false;

    public override void AssignNewShaderToMaterial(Material material, Shader oldShader, Shader newShader)
    {
        base.AssignNewShaderToMaterial(material, oldShader, newShader);
        SyncKeywords(material);
    }

    public override void ValidateMaterial(Material material)
    {
        SyncKeywords(material);
    }

    public override void OnGUI(MaterialEditor editor, MaterialProperty[] props)
    {
        var material = (Material)editor.target;

        EditorGUILayout.Space(2);

        // ── Surface Inputs ───────────────────────────────────────────────
        s_SurfaceOpen = EditorGUILayout.BeginFoldoutHeaderGroup(s_SurfaceOpen, "Surface Inputs");
        if (s_SurfaceOpen)
        {
            EditorGUI.indentLevel++;

            var mainTex    = FindProperty("_MainTex",    props);
            var color      = FindProperty("_Color",      props);
            var metallic   = FindProperty("_Metallic",   props);
            var smoothness = FindProperty("_Smoothness", props);

            bool spriteTexMissing = mainTex.textureValue == null;

            editor.TexturePropertySingleLine(
                new GUIContent("Sprite Texture",
                    spriteTexMissing
                        ? "No texture assigned — SpriteRenderer will supply the sprite texture at runtime."
                        : "Main sprite texture. SpriteRenderer overrides this at runtime."),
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

            editor.ShaderProperty(metallic,   new GUIContent("Metallic"));
            editor.ShaderProperty(smoothness, new GUIContent("Smoothness"));

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // ── Normal Map ───────────────────────────────────────────────────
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
                    new GUIContent("Normal Map"), bumpMap, enabled ? bumpScale : null);
            }

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // ── Emission ─────────────────────────────────────────────────────
        s_EmissionOpen = EditorGUILayout.BeginFoldoutHeaderGroup(s_EmissionOpen, "Emission");
        if (s_EmissionOpen)
        {
            EditorGUI.indentLevel++;

            var useProp       = FindProperty("_UseEmission",   props);
            var emissionMap   = FindProperty("_EmissionMap",   props);
            var emissionColor = FindProperty("_EmissionColor", props);

            EditorGUI.BeginChangeCheck();
            bool enabled = EditorGUILayout.Toggle("Enable", useProp.floatValue > 0.5f);
            if (EditorGUI.EndChangeCheck())
            {
                useProp.floatValue = enabled ? 1f : 0f;
                SetKeyword(material, "_EMISSION", enabled);

                material.globalIlluminationFlags = enabled
                    ? material.globalIlluminationFlags & ~MaterialGlobalIlluminationFlags.EmissiveIsBlack
                    : material.globalIlluminationFlags |  MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            using (new EditorGUI.DisabledScope(!enabled))
            {
                editor.TexturePropertyWithHDRColor(
                    new GUIContent("Emission Map"), emissionMap, emissionColor, false);

                if (enabled)
                    editor.LightmapEmissionProperty(2);
            }

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // ── Magic Aura ───────────────────────────────────────────────────
        s_AuraOpen = EditorGUILayout.BeginFoldoutHeaderGroup(s_AuraOpen, "Magic Aura");
        if (s_AuraOpen)
        {
            EditorGUI.indentLevel++;

            var auraColor    = FindProperty("_AuraColor",         props);
            var auraWidth    = FindProperty("_AuraWidth",         props);
            var auraIntensity= FindProperty("_AuraIntensity",     props);
            var auraSoftness = FindProperty("_AuraSoftness",      props);
            var noiseScale   = FindProperty("_AuraNoiseScale",    props);
            var noiseSpeed   = FindProperty("_AuraSpeed",         props);
            var noiseContrast= FindProperty("_AuraNoiseContrast", props);

            editor.ShaderProperty(auraColor,
                new GUIContent("Glow Color", "HDR colour of the aura glow. Use HDR values (intensity > 1) for bloom."));
            editor.ShaderProperty(auraIntensity,
                new GUIContent("Intensity", "Overall brightness of the aura effect."));
            editor.ShaderProperty(auraWidth,
                new GUIContent("Width", "How far the aura extends from the sprite's opaque edge (in screen pixels)."));
            editor.ShaderProperty(auraSoftness,
                new GUIContent("Softness", "Power-curve falloff. Lower = harder edge, higher = softer glow."));

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Noise", EditorStyles.boldLabel);

            editor.ShaderProperty(noiseScale,
                new GUIContent("Scale", "Size of the noise pattern. Higher = finer detail."));
            editor.ShaderProperty(noiseSpeed,
                new GUIContent("Speed", "Animation speed. 0 = static."));
            editor.ShaderProperty(noiseContrast,
                new GUIContent("Contrast", "Sharpens noise into distinct tendrils. 0 = smooth, 3 = sharp."));

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Pulse", EditorStyles.boldLabel);

            var pulseSpeed = FindProperty("_AuraPulseSpeed", props);
            var pulseMin   = FindProperty("_AuraPulseMin",   props);
            var pulseMax   = FindProperty("_AuraPulseMax",   props);

            editor.ShaderProperty(pulseSpeed,
                new GUIContent("Speed", "Breathing speed. Higher = faster pulsing."));
            editor.ShaderProperty(pulseMin,
                new GUIContent("Min", "Intensity multiplier at the dimmest point of the pulse."));
            editor.ShaderProperty(pulseMax,
                new GUIContent("Max", "Intensity multiplier at the brightest point of the pulse."));

            EditorGUILayout.Space(2);
            EditorGUILayout.HelpBox(
                "The aura adds a noise-modulated glow along the sprite's alpha edge " +
                "with a sinusoidal pulse that breathes the intensity between Min and Max. " +
                "Use HDR colour + bloom post-processing for best results.",
                MessageType.None);

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // ── Backlight ────────────────────────────────────────────────────
        s_BacklightOpen = EditorGUILayout.BeginFoldoutHeaderGroup(s_BacklightOpen, "Backlight (from behind)");
        if (s_BacklightOpen)
        {
            EditorGUI.indentLevel++;

            var edgeWidth = FindProperty("_BacklightEdgeWidth", props);
            editor.ShaderProperty(edgeWidth,
                new GUIContent("Edge Width",
                    "How far the backlight halo extends into opaque areas around transparent parts."));

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // ── Advanced ─────────────────────────────────────────────────────
        s_AdvancedOpen = EditorGUILayout.BeginFoldoutHeaderGroup(s_AdvancedOpen, "Advanced");
        if (s_AdvancedOpen)
        {
            EditorGUI.indentLevel++;

            var cutoff = FindProperty("_Cutoff", props);
            editor.ShaderProperty(cutoff, new GUIContent("Shadow Alpha Cutoff"));

            EditorGUILayout.Space(6);

            editor.EnableInstancingField();
            editor.DoubleSidedGIField();
            editor.RenderQueueField();

            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        if (!s_AdvancedOpen)
        {
            EditorGUILayout.Space(4);
            editor.EnableInstancingField();
        }
    }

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
