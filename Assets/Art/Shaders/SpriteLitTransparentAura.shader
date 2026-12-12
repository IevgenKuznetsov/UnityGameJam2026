// Variant of Custom/SpriteLitTransparent with animated magic aura on sprite edges.
// Adds a coloured, noise-modulated glow around the opaque/transparent boundary.
// All base features (PBR lighting, normal map, emission, backlight) are preserved.
Shader "Custom/SpriteLitTransparentAura"
{
    Properties
    {
        // ── Main Surface ────────────────────────────────────────────────
        [PerRendererData] [MainTexture] _MainTex ("Sprite Texture", 2D) = "white" {}
        [MainColor]   _Color        ("Tint Color", Color)     = (1,1,1,1)

        // ── Normal Map ──────────────────────────────────────────────────
        [Toggle(_NORMALMAP)]  _UseNormalMap ("Enable Normal Map", Float)   = 0
        [Normal][NoScaleOffset] _BumpMap    ("Normal Map", 2D)             = "bump" {}
        _BumpScale                          ("Normal Scale", Range(0,2))   = 1

        // ── Emission ────────────────────────────────────────────────────
        [Toggle(_EMISSION)]  _UseEmission  ("Enable Emission", Float)      = 0
        [NoScaleOffset]      _EmissionMap  ("Emission Map", 2D)            = "white" {}
        [HDR]                _EmissionColor("Emission Color", Color)       = (0,0,0,1)

        // ── Surface Properties ──────────────────────────────────────────
        _Metallic   ("Metallic",   Range(0,1)) = 0
        _Smoothness ("Smoothness", Range(0,1)) = 0.5

        // ── Backlight ───────────────────────────────────────────────────
        _BacklightEdgeWidth ("Backlight Edge Width", Range(0, 30)) = 8

        // ── Magic Aura ──────────────────────────────────────────────────
        [HDR]  _AuraColor     ("Aura Color",      Color)        = (0.5, 0.2, 1.0, 1)
        _AuraWidth            ("Aura Width",       Range(0, 40)) = 12
        _AuraNoiseScale       ("Noise Scale",      Range(0.5, 20)) = 4
        _AuraSpeed            ("Noise Speed",      Range(0, 5))  = 1.0
        _AuraIntensity        ("Intensity",        Range(0, 5))  = 1.5
        _AuraSoftness         ("Softness",         Range(0.01, 2)) = 0.5
        _AuraNoiseContrast    ("Noise Contrast",   Range(0, 3))  = 1.2
        _AuraPulseSpeed       ("Pulse Speed",      Range(0, 10)) = 2.0
        _AuraPulseMin         ("Pulse Min",        Range(0, 1))  = 0.3
        _AuraPulseMax         ("Pulse Max",        Range(0, 2))  = 1.0

        // ── Shadow ──────────────────────────────────────────────────────
        _Cutoff ("Shadow Alpha Cutoff", Range(0,1)) = 0.1

        // ── Sprite Renderer internal (set via MaterialPropertyBlock) ────
        [PerRendererData] _RendererColor      ("Renderer Color",        Color) = (1,1,1,1)
        [PerRendererData] _AlphaTex           ("External Alpha",        2D)    = "white" {}
        [PerRendererData] _EnableExternalAlpha("Enable External Alpha", Float) = 0
        [HideInInspector] _Flip               ("Flip",                  Vector)= (1,1,1,1)
    }

    SubShader
    {
        Tags
        {
            "RenderType"      = "Transparent"
            "Queue"           = "Transparent"
            "RenderPipeline"  = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull  Off
        ZWrite Off
        ZTest LEqual

        // ════════════════════════════════════════════════════════════════
        // ForwardLit — main lighting pass + aura
        // ════════════════════════════════════════════════════════════════
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex   vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            // URP lighting variants — kept minimal for WebGL compatibility
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            // Material feature keywords
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _EMISSION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // ── Textures ─────────────────────────────────────────────────
            TEXTURE2D(_MainTex);     SAMPLER(sampler_MainTex);
            TEXTURE2D(_BumpMap);     SAMPLER(sampler_BumpMap);
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
            TEXTURE2D(_AlphaTex);    SAMPLER(sampler_AlphaTex);

            // ── Per-material constants ────────────────────────────────────
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _Color;
                half4  _RendererColor;
                float4 _Flip;
                half   _BumpScale;
                half4  _EmissionColor;
                float  _EnableExternalAlpha;
                half   _Cutoff;
                half   _BacklightEdgeWidth;
                half   _Metallic;
                half   _Smoothness;
                half4  _AuraColor;
                half   _AuraWidth;
                half   _AuraNoiseScale;
                half   _AuraSpeed;
                half   _AuraIntensity;
                half   _AuraSoftness;
                half   _AuraNoiseContrast;
                half   _AuraPulseSpeed;
                half   _AuraPulseMin;
                half   _AuraPulseMax;
            CBUFFER_END

            // ── Procedural noise ─────────────────────────────────────────
            // Hash-based 2D value noise — no texture needed.
            float hash21(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f); // smoothstep interpolation

                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Fractional Brownian Motion — 3 octaves for organic look
            float fbm(float2 p)
            {
                float value     = 0.0;
                float amplitude = 0.5;
                float frequency = 1.0;

                for (int oct = 0; oct < 3; oct++)
                {
                    value     += amplitude * valueNoise(p * frequency);
                    frequency *= 2.17;
                    amplitude *= 0.48;
                }
                return value;
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float2 uv          : TEXCOORD0;
                half4  color       : TEXCOORD1;
                float3 positionWS  : TEXCOORD2;
                float3 normalWS    : TEXCOORD3;
                #ifdef _NORMALMAP
                float4 tangentWS   : TEXCOORD4;  // xyz = tangent, w = sign
                #endif
                float4 shadowCoord : TEXCOORD5;
                float3 viewDirWS   : TEXCOORD6;
                float  fogFactor   : TEXCOORD7;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                // Sprite flip support
                i.positionOS.xy *= _Flip.xy;

                VertexPositionInputs vpi = GetVertexPositionInputs(i.positionOS.xyz);
                VertexNormalInputs   vni = GetVertexNormalInputs(i.normalOS, i.tangentOS);

                o.positionCS  = vpi.positionCS;
                o.positionWS  = vpi.positionWS;
                o.uv          = TRANSFORM_TEX(i.uv, _MainTex);
                o.color       = i.color * _Color * _RendererColor;
                o.normalWS    = vni.normalWS;
                o.viewDirWS   = GetWorldSpaceViewDir(vpi.positionWS);
                o.shadowCoord = GetShadowCoord(vpi);
                o.fogFactor   = ComputeFogFactor(vpi.positionCS.z);

                #ifdef _NORMALMAP
                o.tangentWS = float4(vni.tangentWS, i.tangentOS.w * GetOddNegativeScale());
                #endif

                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                // ── Albedo ───────────────────────────────────────────────
                half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);

                // Split-alpha external texture (sprite atlas)
                UNITY_BRANCH
                if (_EnableExternalAlpha > 0.5h)
                    albedo.a *= SAMPLE_TEXTURE2D(_AlphaTex, sampler_AlphaTex, i.uv).r;

                albedo *= i.color;

                // ── Magic Aura ───────────────────────────────────────────
                // Detect alpha edge via screen-space gradient, then modulate
                // with animated procedural noise for an organic glow.
                half  auraOut = 0.0h;
                half3 auraRGB = half3(0, 0, 0);
                {
                    // Edge gradient: how fast alpha changes per screen pixel
                    half edgeGrad = (half)length(float2(ddx(albedo.a), ddy(albedo.a)));

                    // Raw edge mask — _AuraWidth controls reach into opaque area
                    half edgeMask = saturate(edgeGrad * _AuraWidth);

                    // Also include near-transparent pixels so the aura can bleed
                    // outward into the transparent fringe of the mesh geometry
                    half transContrib = saturate(1.0h - albedo.a * 4.0h);
                    edgeMask = saturate(edgeMask + transContrib * edgeGrad * _AuraWidth * 0.5h);

                    // Procedural noise — animated in world XY + time
                    float  t     = _Time.y * _AuraSpeed;
                    float2 noiseUV = i.positionWS.xy * _AuraNoiseScale;

                    // Two shifted FBM layers for richer movement
                    float n1 = fbm(noiseUV + float2(t * 0.6, t * 0.35));
                    float n2 = fbm(noiseUV * 1.4 + float2(-t * 0.45, t * 0.7));
                    float noise = (n1 + n2) * 0.5; // 0..1

                    // Contrast boost — push toward 0/1 for sharper tendrils
                    noise = saturate((noise - 0.5) * _AuraNoiseContrast + 0.5);

                    // Combine edge mask with noise
                    half auraMask = edgeMask * (half)noise;

                    // Smooth power falloff for soft glow
                    auraMask = pow(auraMask, _AuraSoftness);

                    // Pulse: sinusoidal breathing that oscillates intensity
                    // between _AuraPulseMin and _AuraPulseMax over time.
                    half pulse = lerp(_AuraPulseMin, _AuraPulseMax,
                                      (sin(_Time.y * _AuraPulseSpeed) * 0.5h + 0.5h));

                    auraOut = auraMask * _AuraIntensity * pulse;
                    auraRGB = _AuraColor.rgb * auraOut;
                }

                // Don't clip if aura is visible — aura can shine on transparent
                // edge pixels that would normally be discarded.
                clip(max(albedo.a, auraOut) - 0.001h);

                // ── Normal ───────────────────────────────────────────────
                float3 normalWS;
                #ifdef _NORMALMAP
                float3 bitangentWS = cross(i.normalWS, i.tangentWS.xyz) * i.tangentWS.w;
                float3x3 TBN       = float3x3(i.tangentWS.xyz, bitangentWS, i.normalWS);
                half3 normalTS     = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                normalWS = normalize(mul(normalTS, TBN));
                #else
                normalWS = normalize(i.normalWS);
                #endif

                // ── Two-sided normal flip ────────────────────────────────
                float3 viewDir = normalize(i.viewDirWS);
                normalWS = normalWS * (dot(normalWS, viewDir) >= 0.0 ? 1.0 : -1.0);

                // ── URP InputData ────────────────────────────────────────
                InputData lightData = (InputData)0;
                lightData.positionWS              = i.positionWS;
                lightData.positionCS              = i.positionCS;
                lightData.normalWS                = normalWS;
                lightData.viewDirectionWS         = normalize(i.viewDirWS);
                lightData.shadowCoord             = i.shadowCoord;
                lightData.fogCoord                = i.fogFactor;
                lightData.vertexLighting          = half3(0, 0, 0);
                lightData.bakedGI                 = SampleSH(normalWS);
                lightData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                lightData.shadowMask              = half4(1, 1, 1, 1);

                // ── URP SurfaceData ──────────────────────────────────────
                SurfaceData surf = (SurfaceData)0;
                surf.albedo     = albedo.rgb;
                surf.metallic   = _Metallic;
                surf.specular   = half3(0, 0, 0);
                surf.smoothness = _Smoothness;
                surf.occlusion  = 1;
                surf.normalTS   = half3(0, 0, 1);
                surf.alpha      = albedo.a;

                #ifdef _EMISSION
                surf.emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb
                              * _EmissionColor.rgb;
                #endif

                // ── PBR Lighting ─────────────────────────────────────────
                half4 color = UniversalFragmentPBR(lightData, surf);
                color.a = albedo.a;

                // ── Selective Backlight ───────────────────────────────────
                {
                    half transMask = 1.0h - albedo.a;
                    half edgeGrad  = (half)length(float2(ddx(albedo.a), ddy(albedo.a)));
                    half edgeHalo  = saturate(edgeGrad * _BacklightEdgeWidth);
                    half backlightMask = saturate(transMask + edgeHalo);

                    half3 backlight = half3(0, 0, 0);

                    {
                        Light ml    = GetMainLight(lightData.shadowCoord);
                        half  NdotL = dot(normalWS, ml.direction);
                        backlight  += ml.color * (saturate(-NdotL) * ml.distanceAttenuation);
                    }

                    #if defined(_ADDITIONAL_LIGHTS)
                    {
                        uint addCount = GetAdditionalLightsCount();
                        for (uint li = 0u; li < addCount; ++li)
                        {
                            Light al    = GetAdditionalLight(li, lightData.positionWS,
                                                             lightData.shadowMask);
                            half  NdotL = dot(normalWS, al.direction);
                            backlight  += al.color * (saturate(-NdotL) * al.distanceAttenuation);
                        }
                    }
                    #endif

                    color.rgb += backlight * backlightMask * albedo.rgb;
                }

                // ── Apply Aura Glow ──────────────────────────────────────
                // Additive blend: the aura shines on top of the lit surface.
                // For transparent edge pixels, the aura IS the visible content.
                color.rgb += auraRGB;
                color.a    = saturate(color.a + auraOut);

                color.rgb = MixFog(color.rgb, i.fogFactor);
                return color;
            }
            ENDHLSL
        }

        // ════════════════════════════════════════════════════════════════
        // ShadowCaster — alpha-aware: transparent pixels cast no shadow
        // ════════════════════════════════════════════════════════════════
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite    On
            ZTest     LEqual
            ColorMask 0
            Cull      Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex   shadowVert
            #pragma fragment shadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            TEXTURE2D(_MainTex);  SAMPLER(sampler_MainTex);
            TEXTURE2D(_AlphaTex); SAMPLER(sampler_AlphaTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _Color;
                half4  _RendererColor;
                float4 _Flip;
                half   _BumpScale;
                half4  _EmissionColor;
                float  _EnableExternalAlpha;
                half   _Cutoff;
                half   _BacklightEdgeWidth;
                half   _Metallic;
                half   _Smoothness;
                half4  _AuraColor;
                half   _AuraWidth;
                half   _AuraNoiseScale;
                half   _AuraSpeed;
                half   _AuraIntensity;
                half   _AuraSoftness;
                half   _AuraNoiseContrast;
                half   _AuraPulseSpeed;
                half   _AuraPulseMin;
                half   _AuraPulseMax;
            CBUFFER_END

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttribs
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            ShadowVaryings shadowVert(ShadowAttribs i)
            {
                ShadowVaryings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                i.positionOS.xy *= _Flip.xy;

                float3 posWS  = TransformObjectToWorld(i.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(i.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDir = normalize(_LightPosition - posWS);
                #else
                float3 lightDir = _LightDirection;
                #endif

                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, lightDir));

                #if UNITY_REVERSED_Z
                posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                o.positionCS = posCS;
                o.uv         = TRANSFORM_TEX(i.uv, _MainTex);
                o.color      = i.color * _Color * _RendererColor;
                return o;
            }

            half4 shadowFrag(ShadowVaryings i) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;

                UNITY_BRANCH
                if (_EnableExternalAlpha > 0.5h)
                    albedo.a *= SAMPLE_TEXTURE2D(_AlphaTex, sampler_AlphaTex, i.uv).r;

                clip(albedo.a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        // ════════════════════════════════════════════════════════════════
        // DepthOnly — needed for depth prepass and depth-texture effects
        // ════════════════════════════════════════════════════════════════
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite    On
            ColorMask R
            Cull      Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex   depthVert
            #pragma fragment depthFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _Color;
                half4  _RendererColor;
                float4 _Flip;
                half   _BumpScale;
                half4  _EmissionColor;
                float  _EnableExternalAlpha;
                half   _Cutoff;
                half   _BacklightEdgeWidth;
                half   _Metallic;
                half   _Smoothness;
                half4  _AuraColor;
                half   _AuraWidth;
                half   _AuraNoiseScale;
                half   _AuraSpeed;
                half   _AuraIntensity;
                half   _AuraSoftness;
                half   _AuraNoiseContrast;
                half   _AuraPulseSpeed;
                half   _AuraPulseMin;
                half   _AuraPulseMax;
            CBUFFER_END

            struct DepthAttribs
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            DepthVaryings depthVert(DepthAttribs i)
            {
                DepthVaryings o = (DepthVaryings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                i.positionOS.xy *= _Flip.xy;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv         = TRANSFORM_TEX(i.uv, _MainTex);
                o.color      = i.color * _Color * _RendererColor;
                return o;
            }

            half4 depthFrag(DepthVaryings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                clip(albedo.a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }

    CustomEditor "SpriteLitTransparentAuraGUI"
    FallBack "Sprites/Default"
}
