// Procedural natural surfaces (soil, sand, rock, leaves, bark, fruit, biofilm). Detail is computed per pixel in world
// millimetres, so it stays sharp at macro magnification. Instanced draws pass a tint and a seed per instance.
Shader "SynapseWorld/Nature"
{
    Properties
    {
        [Enum(Mineral,0,Leaf,1,Bark,2,Fruit,3,Biofilm,4)] _Pattern ("Pattern", Float) = 0
        _BaseColor ("Base", Color) = (0.36, 0.27, 0.19, 1)
        _SecondColor ("Second", Color) = (0.22, 0.16, 0.11, 1)
        _ThirdColor ("Accent", Color) = (0.55, 0.47, 0.38, 1)
        _NoiseScale ("Noise scale (1/mm)", Float) = 0.35
        _GrainScale ("Grain scale (1/mm)", Float) = 3.0
        _Contrast ("Contrast", Float) = 1.6
        _Smoothness ("Smoothness", Range(0, 1)) = 0.15
        _BumpStrength ("Bump", Float) = 1.0
        _MoistureResponse ("Moisture response", Range(0, 1)) = 1
        _Translucency ("Translucency", Range(0, 2)) = 0
        _WindAmplitude ("Wind amplitude (mm)", Float) = 0
        _WindFrequency ("Wind frequency (Hz)", Float) = 0.8
        _Decay ("Decay", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Pattern;
            float4 _BaseColor;
            float4 _SecondColor;
            float4 _ThirdColor;
            float _NoiseScale;
            float _GrainScale;
            float _Contrast;
            float _Smoothness;
            float _BumpStrength;
            float _MoistureResponse;
            float _Translucency;
            float _WindAmplitude;
            float _WindFrequency;
            float _Decay;
            float _Cull;
        CBUFFER_END

        UNITY_INSTANCING_BUFFER_START(SWInstance)
            UNITY_DEFINE_INSTANCED_PROP(float4, _InstanceColor)
            UNITY_DEFINE_INSTANCED_PROP(float4, _InstanceParams)
        UNITY_INSTANCING_BUFFER_END(SWInstance)

        #include "Include/SWCommon.hlsl"

        // Vertex colour red is the bending weight: 0 at the anchored base, 1 at the free tip.
        void SWDeform(inout float3 positionOS, float3 normalOS, float4 color, float4 instanceParams)
        {
            if (_WindAmplitude <= 0.0) return;
            float3 anchorWS = TransformObjectToWorld(float3(0, 0, 0));
            float phase = dot(anchorWS.xz, float2(0.071, 0.053)) + instanceParams.x * 6.2831;
            float t = _Time.y * _WindFrequency * 6.2831;
            float gust = 0.55 + 0.45 * sin(t * 0.23 + anchorWS.x * 0.01);
            float sway = (sin(t + phase) * 0.65 + sin(t * 2.31 + phase * 1.7) * 0.35) * (0.25 + _SW_Wind.w * gust);
            float3 windOS = mul((float3x3)GetWorldToObjectMatrix(), normalize(_SW_Wind.xyz + float3(0.0001, 0, 0)));
            float weight = color.r * color.r;
            positionOS += windOS * sway * _WindAmplitude * weight;
            positionOS.y -= abs(sway) * _WindAmplitude * weight * 0.25;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SWForwardVertex
            #pragma fragment SWForwardFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing

            #include "Include/SWLitPasses.hlsl"

            void SWSurface(Varyings input, inout SWSurfaceOutput o)
            {
                float3 p = input.positionWS;
                float seed = input.instanceParams.x;
                float3 tint = input.instanceColor.a > 0.0 ? input.instanceColor.rgb : float3(1, 1, 1);
                float wet = saturate(_SW_Moisture * _MoistureResponse);
                int pattern = (int)_Pattern;

                if (pattern == 0)
                {
                    // Fade sub-pixel detail so distant surfaces stay calm instead of shimmering.
                    float footprint = length(fwidth(p)) * _GrainScale;
                    float detail = saturate(1.6 - footprint * 2.2);
                    float n = SWFbm(p * _NoiseScale + seed * 13.1, 4);
                    // Crumbs of uneven size and outline: the cell lattice is bent by noise, and each crumb is rough.
                    float3 bent = p * _GrainScale + (SWFbm(p * _GrainScale * 0.6 + 3.7, 3) - 0.5) * 1.4;
                    float cell = SWCells(bent + seed * 7.3);
                    float crumb = 1.0 - smoothstep(0.1, 0.85, cell);
                    float fineDetail = saturate(1.6 - footprint * 6.0);
                    float fine = 1.0 - smoothstep(0.1, 0.8, SWCells(p * _GrainScale * 3.1 + 11.0));
                    float microDetail = saturate(1.6 - footprint * 18.0);
                    float micro = SWFbm(p * _GrainScale * 9.0 + 5.0, 3);
                    float grains = lerp(0.5, crumb, detail) * 0.55 + lerp(0.5, fine, fineDetail) * 0.25 + lerp(0.5, micro, microDetail) * 0.2;
                    float height = n * 0.45 + grains * 0.55;
                    float3 col = lerp(_BaseColor.rgb, _SecondColor.rgb, saturate((n - 0.5) * _Contrast + 0.5));
                    col = lerp(col, _ThirdColor.rgb, smoothstep(0.8, 0.97, SWValueNoise(p * _GrainScale * 0.41 + 3.3)) * 0.55 * detail);
                    col *= tint * lerp(1.0, 0.55, wet);
                    o.albedo = col;
                    // Wet soil glistens in its hollows, where water sits, not on the crumb tops.
                    o.smoothness = lerp(_Smoothness, 0.6, wet * 0.85 * (1.0 - 0.55 * saturate(grains * 1.4 - 0.2)));
                    o.normalWS = SWBumpNormal(p, o.normalWS, height, _BumpStrength * 0.35);
                    o.occlusion = lerp(0.55, 1.0, saturate(grains * 1.3));
                }
                else if (pattern == 1)
                {
                    float2 uv = input.uv;
                    float across = abs(uv.x - 0.5) * 2.0;
                    float veinFade = saturate(1.5 - length(fwidth(uv)) * 40.0);
                    // Mottling in millimetres of leaf, so it has the same grain on a long blade as on a round leaflet.
                    float mottle = SWFbm(input.positionOS * 0.32 + seed * 17.0, 3);
                    float veins;
                    float3 col;
                    if (_Contrast < 0.5)
                    {
                        // Grasses: fine parallel veins that wander a little along the blade, and a midrib.
                        float wander = (SWValueNoise(float3(input.positionOS.y * 0.2, seed * 31.0, 0.5)) - 0.5) * 0.45;
                        float ridge = abs(frac(uv.x * 7.0 + wander) - 0.5) * 2.0;
                        // The veins are hairlines, barely darker than the blade: seen as texture, not as stripes.
                        float fine = (1.0 - smoothstep(0.0, 0.2, ridge)) * veinFade;
                        float midrib = 1.0 - smoothstep(0.0, 0.1, across);
                        veins = saturate(fine * 0.08 + midrib * 0.5);
                        col = lerp(_BaseColor.rgb, _SecondColor.rgb, smoothstep(0.0, 1.0, saturate(uv.y + (mottle - 0.5) * 0.4)));
                        col *= 1.0 - fine * 0.045;
                        col = lerp(col, _ThirdColor.rgb, midrib * 0.22);
                        col *= 1.0 + smoothstep(0.6, 1.0, across) * 0.15;
                    }
                    else
                    {
                        // Broad leaves: a midrib with side veins branching toward the margin.
                        float midrib = 1.0 - smoothstep(0.0, 0.06, across);
                        float lateral = 1.0 - smoothstep(0.0, 0.09, abs(frac(uv.y * 7.0 - across * 0.9) - 0.5) * 2.0 - 0.82);
                        veins = saturate(midrib + lateral * 0.55 * (1.0 - across)) * veinFade;
                        col = lerp(_BaseColor.rgb, _SecondColor.rgb, saturate(uv.y * 0.9 + (mottle - 0.5) * 0.5));
                        col = lerp(col, _ThirdColor.rgb, veins * 0.45);
                    }

                    col = lerp(col, col * float3(0.75, 0.62, 0.35), _Decay * smoothstep(0.35, 0.65, mottle));
                    o.albedo = col * tint;
                    o.smoothness = _Smoothness;
                    o.normalWS = SWBumpNormal(p, o.normalWS, veins * 0.35 + mottle * 0.1, _BumpStrength);
                    o.translucency = _Translucency;
                }
                else if (pattern == 2)
                {
                    float3 q = input.positionOS;
                    float fibres = SWFbm(float3(q.x * 2.2, q.y * 0.18, q.z * 2.2) + seed, 4);
                    float cracks = smoothstep(0.08, 0.0, abs(SWValueNoise(float3(q.x * 0.9, q.y * 0.08, q.z * 0.9)) - 0.5));
                    float3 col = lerp(_BaseColor.rgb, _SecondColor.rgb, fibres);
                    col = lerp(col, _ThirdColor.rgb, cracks * 0.8);
                    o.albedo = col * tint * lerp(1.0, 0.6, wet);
                    o.smoothness = lerp(_Smoothness, 0.5, wet);
                    o.normalWS = SWBumpNormal(p, o.normalWS, fibres - cracks * 0.6, _BumpStrength);
                }
                else if (pattern == 3)
                {
                    float3 q = input.positionOS;
                    float r = length(q.xz);
                    float pulp = SWFbm(p * _NoiseScale + seed, 4);
                    float rot = smoothstep(0.55 - _Decay * 0.5, 0.75 - _Decay * 0.4, SWFbm(p * _NoiseScale * 0.35 + 9.1, 3) + _Decay * 0.35);
                    float seedRing = smoothstep(0.08, 0.0, abs(r - _GrainScale)) * step(0.62, SWValueNoise(float3(atan2(q.z, q.x) * 6.0, 0, seed)));
                    float3 col = lerp(_BaseColor.rgb, _SecondColor.rgb, pulp);
                    col = lerp(col, _ThirdColor.rgb, rot);
                    col = lerp(col, float3(0.08, 0.05, 0.03), seedRing);
                    o.albedo = col * tint;
                    o.smoothness = lerp(0.62, 0.3, rot);
                    o.normalWS = SWBumpNormal(p, o.normalWS, pulp * 0.5 - rot * 0.3, _BumpStrength);
                    o.translucency = _Translucency * (1.0 - rot);
                }
                else
                {
                    float blobs = SWFbm(p * _NoiseScale + seed, 3);
                    float3 col = lerp(_BaseColor.rgb, _SecondColor.rgb, blobs);
                    o.albedo = col * tint;
                    o.smoothness = _Smoothness;
                    o.normalWS = SWBumpNormal(p, o.normalWS, blobs, _BumpStrength);
                    o.translucency = _Translucency;
                }

                float under = SWUnderwater(p);
                if (under > 0.0)
                {
                    float depth = saturate((_SW_WaterLevel - p.y) / 25.0);
                    o.albedo = lerp(o.albedo, o.albedo * float3(0.55, 0.85, 0.82), depth);
                    o.emission += o.albedo * SWCaustics(p) * _SW_Caustics * (1.0 - depth * 0.6);
                    o.smoothness = max(o.smoothness, 0.55);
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
            Cull [_Cull]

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
            Cull [_Cull]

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
            Cull [_Cull]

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
