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
                    // The mesh knows the place of every point in the lattice of facets: two whole-number axes at 60 degrees.
                    // The nearest whole place is the middle of the facet the point is in.
                    float2 h = input.uv;
                    float3 cube = float3(h, -h.x - h.y);
                    float3 near = round(cube);
                    float3 off = abs(near - cube);
                    if (off.x > off.y && off.x > off.z) near.x = -near.y - near.z;
                    else if (off.y > off.z) near.y = -near.x - near.z;
                    float2 d = h - near.xy;
                    float2 p = float2(d.x + 0.5 * d.y, 0.8660254 * d.y);
                    float edge = 2.0 * max(abs(p.x), max(abs(dot(p, float2(0.5, 0.8660254))), abs(dot(p, float2(-0.5, 0.8660254)))));
                    // Seen from farther off, the facets run together into an even sheen.
                    float2 plane = float2(h.x + 0.5 * h.y, 0.8660254 * h.y);
                    float2 acrossX = ddx(plane);
                    float2 acrossY = ddy(plane);
                    float facets = saturate(1.5 - max(length(acrossX), length(acrossY)) * 2.6);
                    // Every facet is a lens: the surface tilts away from its middle. Which way the lattice runs in the
                    // world comes from how both change over the picture.
                    float3 stepX = ddx(input.positionWS);
                    float3 stepY = ddy(input.positionWS);
                    float3 u = cross(stepY, o.normalWS);
                    float3 v = cross(o.normalWS, stepX);
                    float3 alongX = u * acrossX.x + v * acrossY.x;
                    float3 alongY = u * acrossX.y + v * acrossY.y;
                    float3 tilt = (alongX * p.x + alongY * p.y) * rsqrt(max(1e-12, max(dot(alongX, alongX), dot(alongY, alongY))));
                    float groove = smoothstep(0.80, 1.0, edge);
                    // The pseudopupil: where the facets look straight back, their dark insides show.
                    float facing = saturate(dot(normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS)));
                    float pupil = 0.55 * smoothstep(0.955, 0.995, facing);
                    float3 colour = lerp(_BaseColor.rgb, _SecondColor.rgb, pupil);
                    o.albedo = colour * lerp(0.88, lerp(1.06, 0.42, groove), facets);
                    o.smoothness = lerp(0.60, lerp(0.80, 0.30, groove), facets);
                    o.normalWS = SWNormalizeOr(o.normalWS + tilt * (0.95 * facets), o.normalWS);
                    o.emission = _BaseColor.rgb * 0.05;
                }
                else
                {
                    if (pattern == 2)
                    {
                        o.albedo = _BaseColor.rgb;
                        o.smoothness = _Smoothness;
                        return;
                    }

                    // Cuticle: red of the vertex colour is dark pigment, green is thin pale skin that light gets into; uv is
                    // how far inside a dark band and inside pale skin the point lies, in widths of their edge. The pattern
                    // sits in the body's own frame, so it goes with the animal.
                    float mottle = SWFbm(q * 14.0, 3);
                    float skin = smoothstep(-1.0, 1.0, input.uv.y);
                    float pale = max(input.color.g, skin);
                    float band = smoothstep(-2.5, 2.5, input.uv.x + (mottle - 0.5) * 3.0);
                    float dark = saturate(max(input.color.r, band * (1.0 - skin) * (1.0 - 0.3 * input.color.g)));
                    float down = SWCells(q * 60.0);
                    float3 col = lerp(_BaseColor.rgb * (0.82 + mottle * 0.36), _ThirdColor.rgb, pale * 0.75);
                    col = lerp(col, _SecondColor.rgb, smoothstep(0.02, 0.95, dark));
                    o.albedo = col;
                    o.smoothness = _Smoothness * (1.0 - 0.35 * pale);
                    o.translucency = 0.35 * pale * (1.0 - dark);
                    // The finest down of the cuticle breaks the shine up.
                    float close = saturate(1.5 - length(fwidth(q)) * 60.0);
                    o.normalWS = SWBumpNormal(input.positionWS, o.normalWS, down * 0.0004 * close + mottle * 0.0006, 1.0);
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
