// Opaque arthropod surfaces: sclerotised cuticle with segment banding and the compound eye, whose hexagonal facets
// and dark pseudopupil (the ommatidia that look straight back at the viewer) are computed per pixel.
Shader "SynapseWorld/Creature"
{
    Properties
    {
        [Enum(Cuticle,0,CompoundEye,1,Plain,2)] _Pattern ("Pattern", Float) = 0
        _BaseColor ("Base", Color) = (0.62, 0.48, 0.30, 1)
        _SecondColor ("Bands", Color) = (0.18, 0.12, 0.08, 1)
        _ThirdColor ("Highlight", Color) = (0.85, 0.75, 0.55, 1)
        _BandFrequency ("Bands per mm", Float) = 0
        _BandSharpness ("Band sharpness", Float) = 6
        _FacetDensity ("Facets across", Float) = 30
        _Smoothness ("Smoothness", Range(0, 1)) = 0.45
        _BumpStrength ("Bump", Float) = 0.4
        [HideInInspector] _Tail ("Bend of the tail", Vector) = (0, 0, 0, 0)
        [HideInInspector] _InParts ("Made of parts", Float) = 0
        [HideInInspector] _Laid ("Laid on the ground, no part of an animal", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        // Every pass of an animal: it is the subject of the cutaway and the ghost, never what is cut.
        #define SW_ORGANISM 1
        #define SW_IS_ANIMAL (_Laid < 0.5)
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Pattern;
            float4 _BaseColor;
            float4 _SecondColor;
            float4 _ThirdColor;
            float _BandFrequency;
            float _BandSharpness;
            float _FacetDensity;
            float _Smoothness;
            float _BumpStrength;
            float4 _Tail;
            float _InParts;
            float _Laid;
        CBUFFER_END

        UNITY_INSTANCING_BUFFER_START(SWInstance)
            UNITY_DEFINE_INSTANCED_PROP(float4, _InstanceColor)
            UNITY_DEFINE_INSTANCED_PROP(float4, _InstanceParams)
        UNITY_INSTANCING_BUFFER_END(SWInstance)

        #include "Include/SWCommon.hlsl"
        #include "Include/SWInstances.hlsl"
        #include "Include/SWTail.hlsl"
        #include "Include/SWParts.hlsl"

        void SWDeform(inout float3 positionOS, inout float3 normalOS, float4 color, float4 instanceParams)
        {
            SWBendTail(positionOS, normalOS);
            SWPlacePart(positionOS, normalOS, color);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SWForwardVertex
            #pragma fragment SWForwardFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_instancing
            // The lamp always has the softest shadows, and where no occlusion is drawn URP gives it no weight. As keywords
            // the two would have the browser make this shader twice over, half a second each time.
            #define _SHADOWS_SOFT_HIGH 1
            #define _SCREEN_SPACE_OCCLUSION 1
            #include "Include/SWLitPasses.hlsl"

            void SWSurface(Varyings input, inout SWSurfaceOutput o)
            {
                float3 q = input.positionOS;
                int pattern = (int)_Pattern;
                if (pattern == 1)
                {
                    // Facets on a hexagonal lattice over the eye's angular coordinates.
                    float3 dir = normalize(q);
                    float2 a = float2(atan2(dir.x, dir.z), asin(clamp(dir.y, -1, 1))) * _FacetDensity / 3.14159;
                    float2 h = float2(a.x + a.y * 0.57735, a.y * 1.1547);
                    float2 cell = floor(h);
                    float2 f = frac(h);
                    float2 centre = (f.x + f.y > 1.0) ? cell + 0.6667 : cell + 0.3333;
                    float edge = length(h - centre);
                    float lens = 1.0 - smoothstep(0.32, 0.47, edge);
                    float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                    float facing = saturate(dot(normalize(input.normalWS), viewDir));
                    float pupil = smoothstep(0.93, 0.985, facing);
                    float3 col = lerp(_BaseColor.rgb, _SecondColor.rgb, pupil);
                    col *= lerp(0.55, 1.0, lens);
                    o.albedo = col;
                    // Seen from farther off, the facets run together into an even sheen.
                    float facets = saturate(1.6 - length(fwidth(h)) * 3.0);
                    col = lerp(lerp(_BaseColor.rgb, _SecondColor.rgb, pupil) * 0.85, col, facets);
                    o.albedo = col;
                    o.smoothness = lerp(0.62, lerp(0.35, 0.82, lens), facets);
                    o.normalWS = SWBumpNormal(input.positionWS, o.normalWS, lens * 0.004 * facets, 1.0);
                    o.emission = _BaseColor.rgb * 0.06 * lens;
                }
                else
                {
                    if (pattern == 2)
                    {
                        o.albedo = _BaseColor.rgb;
                        o.smoothness = _Smoothness;
                        return;
                    }

                    // Cuticle: red of the vertex colour is dark pigment, green is thin pale skin that light gets into. The
                    // pattern sits in the body's own frame, so it goes with the animal.
                    float dark = saturate(input.color.r);
                    float pale = saturate(input.color.g);
                    float mottle = SWFbm(q * 14.0, 3);
                    float down = SWCells(q * 60.0);
                    float3 col = lerp(_BaseColor.rgb * (0.82 + mottle * 0.36), _ThirdColor.rgb, pale * 0.75);
                    col = lerp(col, _SecondColor.rgb, smoothstep(0.02, 0.95, dark));
                    o.albedo = col;
                    o.smoothness = _Smoothness * (1.0 - 0.35 * pale);
                    o.translucency = 0.35 * pale * (1.0 - dark);
                    // The finest down of the cuticle breaks the shine up.
                    float close = saturate(1.5 - length(fwidth(q)) * 60.0);
                    o.normalWS = SWBumpNormal(input.positionWS, o.normalWS, down * 0.0016 * close + mottle * 0.0014, 1.0);
                }
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SWShadowVertex
            #pragma fragment SWShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Include/SWLitPasses.hlsl"
            void SWSurface(Varyings input, inout SWSurfaceOutput o) {}
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SWForwardVertex
            #pragma fragment SWDepthFragment
            #pragma multi_compile_instancing
            #include "Include/SWLitPasses.hlsl"
            void SWSurface(Varyings input, inout SWSurfaceOutput o) {}
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SWForwardVertex
            #pragma fragment SWDepthNormalsFragment
            #pragma multi_compile_instancing
            #include "Include/SWLitPasses.hlsl"
            void SWSurface(Varyings input, inout SWSurfaceOutput o) {}
            ENDHLSL
        }
    }
}
