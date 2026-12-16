// Translucent living tissue: nematode cuticle with the gut and pharynx showing through, larval epidermis with
// beating ciliary bands, and insect wing membranes with thin-film interference colours.
// The bodies are blended, but drawn at the very end of the opaque queue, after the scenery behind them has its
// colour. That gives them what a transparent surface never gets: a place in the depth prepass, so the lens can focus
// on them and ambient occlusion sees them, a shadow, and a place in the picture the water surface refracts.
Shader "SynapseWorld/Translucent"
{
    Properties
    {
        [Enum(Nematode,0,Larva,1,Wing,2)] _Pattern ("Pattern", Float) = 0
        _BaseColor ("Tissue", Color) = (0.86, 0.84, 0.78, 0.35)
        _SecondColor ("Interior", Color) = (0.45, 0.33, 0.22, 1)
        _RimColor ("Rim", Color) = (0.95, 0.97, 1.0, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.45
        _CiliaSpeed ("Cilia beat (Hz)", Float) = 12
        _CiliaActivity ("Cilia activity", Range(0, 1)) = 1
        _DetailMap ("Wing: veins in red, membrane thickness in green", 2D) = "black" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+50" }

        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Include/SWCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Pattern;
            float4 _BaseColor;
            float4 _SecondColor;
            float4 _RimColor;
            float _Opacity;
            float _CiliaSpeed;
            float _CiliaActivity;
            float _Cull;
        CBUFFER_END

        TEXTURE2D(_DetailMap);
        SAMPLER(sampler_DetailMap);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            float4 color : COLOR;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
            float4 color : TEXCOORD3;
            float3 positionOS : TEXCOORD4;
        };

        Varyings Vertex(Attributes input)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(input.normalOS);
            o.uv = input.uv;
            o.color = input.color;
            o.positionOS = input.positionOS.xyz;
            return o;
        }

        float3 _LightDirection;
        float3 _LightPosition;

        Varyings ShadowVertex(Attributes input)
        {
            Varyings o = Vertex(input);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirection = normalize(_LightPosition - o.positionWS);
            #else
                float3 lightDirection = _LightDirection;
            #endif
            o.positionCS = TransformWorldToHClip(ApplyShadowBias(o.positionWS, o.normalWS, lightDirection));
            #if UNITY_REVERSED_Z
                o.positionCS.z = min(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                o.positionCS.z = max(o.positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardTranslucent"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            half4 Fragment(Varyings i, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                float3 n = SWNormalizeOr(i.normalWS, float3(0.0, 1.0, 0.0)) * (isFrontFace ? 1.0 : -1.0);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float ndv = saturate(dot(n, v));
                float fresnel = pow(1.0 - ndv, 3.0);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float wrap = saturate((dot(n, light.direction) + 0.6) / 1.6);
                float3 ambient = SampleSH(n);
                float3 lit = light.color * wrap * lerp(0.4, 1.0, light.shadowAttenuation) + ambient;
                // Tissue scatters light inside itself instead of throwing it all back: it never burns out to white.
                lit = lit / (1.0 + dot(lit, float3(0.3, 0.45, 0.25)));
                int pattern = (int)_Pattern;
                float3 col;
                float alpha;

                if (pattern == 0)
                {
                    // uv.y runs head (0) to tail (1). Organs show through where the body is seen face on: the pharynx
                    // with its two bulbs, the granular intestine behind it, and the row of eggs at mid-body.
                    float y = i.uv.y;
                    float core = smoothstep(0.3, 0.95, ndv);
                    float granules = SWFbm(float3(y * 140.0, i.uv.x * 6.0, 0), 3);
                    float gut = core * smoothstep(0.175, 0.2, y) * (1.0 - smoothstep(0.9, 0.94, y));
                    float bulbs = core * saturate((1.0 - smoothstep(0.0, 0.016, abs(y - 0.095))) + (1.0 - smoothstep(0.0, 0.02, abs(y - 0.155))));
                    float pharynx = core * (1.0 - smoothstep(0.02, 0.17, y)) * 0.35;
                    // Eggs lie in the uterus as two staggered rows of ovals either side of the gut, not as stripes.
                    float yy = (y - 0.40) / 0.22;
                    float lateral = cos(i.uv.x * 6.2831853);
                    float egg = 0.0;
                    [unroll] for (int r = 0; r < 2; r++)
                    {
                        float along = (frac(yy * 7.0 + 0.5 * r) - 0.5) / 0.4;
                        float across = (lateral - (r == 0 ? -0.46 : 0.46)) / 0.3;
                        egg = max(egg, 1.0 - smoothstep(0.55, 1.0, length(float2(along, across))));
                    }
                    float eggs = core * step(0.0, yy) * step(yy, 1.0) * egg;
                    col = _BaseColor.rgb;
                    col = lerp(col, _SecondColor.rgb * (0.6 + granules * 0.7), gut * 0.8);
                    col = lerp(col, float3(0.93, 0.9, 0.8), eggs * 0.55);
                    col = lerp(col, _SecondColor.rgb * 1.15 + 0.06, saturate(bulbs * 0.85 + pharynx));
                    alpha = saturate(_Opacity + fresnel * 0.5 + gut * 0.35 + bulbs * 0.3);
                    col = col * lit * 1.5 + _RimColor.rgb * fresnel * 0.22;
                }
                else if (pattern == 1)
                {
                    // Vertex green marks ciliated bands; a metachronal wave travels around them while they beat.
                    float band = i.color.g;
                    float wave = sin((atan2(i.positionOS.x, i.positionOS.y) * 6.0 - _Time.y * _CiliaSpeed * 6.2831));
                    float shimmer = band * _CiliaActivity * (0.5 + 0.5 * wave);
                    float speckle = SWFbm(i.positionWS * 120.0, 3);
                    col = lerp(_BaseColor.rgb, _SecondColor.rgb, i.color.b * (0.7 + speckle * 0.3));
                    col = col * lit * 1.6 + _RimColor.rgb * (fresnel * 0.3 + shimmer * 0.35);
                    alpha = saturate(_Opacity + fresnel * 0.45 + band * 0.25 + i.color.b * 0.3);
                }
                else
                {
                    // A clear membrane with brown veins. Only where it mirrors the light does the thin film show its
                    // colours, which shift with the thickness of the membrane and the angle of view.
                    float4 map = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, i.uv);
                    float phase = (0.7 + map.g * 1.1) * (1.15 + ndv * 0.85) * 6.2831;
                    float3 film = 0.5 + 0.5 * cos(phase + float3(0.0, 2.1, 4.2));
                    float spec = pow(saturate(dot(reflect(-light.direction, n), v)), 26.0);
                    float mirror = saturate(fresnel * 0.55 + spec * 0.8) * (1.0 - map.r);
                    col = lerp(_BaseColor.rgb, _SecondColor.rgb, map.r) * lit;
                    col = lerp(col, lerp(float3(1.0, 1.0, 1.0), film * 1.5, 0.55) * (light.color * 0.5 + ambient * 0.5), mirror);
                    alpha = saturate(_Opacity + map.r * 0.8 + mirror * 0.55);
                }

                col = lerp(col, col * 0.2, _SW_XRay * 0.7);
                alpha *= lerp(1.0, 0.35, _SW_XRay);
                return half4(SWFinite(col), alpha);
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
            #pragma vertex ShadowVertex
            #pragma fragment Fragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            half4 Fragment(Varyings i) : SV_Target { return 0; }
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
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings i, bool isFrontFace : SV_IsFrontFace) : SV_Target { return half4(SWNormalizeOr(i.normalWS, float3(0.0, 1.0, 0.0)) * (isFrontFace ? 1.0 : -1.0), 0); }
            ENDHLSL
        }
    }
}
