// Transparent living tissue seen in transmitted light: nematode cuticle with the gut and pharynx showing through,
// larval epidermis with beating ciliary bands, and insect wing membranes with thin-film interference colours.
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
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "ForwardTranslucent"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_instancing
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
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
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
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;
                o.color = input.color;
                o.positionOS = input.positionOS.xyz;
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float ndv = saturate(dot(n, v));
                float fresnel = pow(1.0 - ndv, 3.0);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float wrap = saturate((dot(n, light.direction) + 0.6) / 1.6);
                float3 ambient = SampleSH(n);
                float3 lit = light.color * wrap * lerp(0.4, 1.0, light.shadowAttenuation) + ambient;
                int pattern = (int)_Pattern;
                float3 col;
                float alpha;

                if (pattern == 0)
                {
                    // uv.y runs head (0) to tail (1). The gut shows through where the tube is seen face on.
                    float core = smoothstep(0.35, 0.95, ndv);
                    float granules = SWFbm(float3(i.uv.y * 140.0, i.uv.x * 6.0, 0), 3);
                    float gut = core * smoothstep(0.17, 0.22, i.uv.y) * (1.0 - smoothstep(0.9, 0.95, i.uv.y));
                    float bulb = core * (1.0 - smoothstep(0.0, 0.018, abs(i.uv.y - 0.12)));
                    float pharynx = core * (1.0 - smoothstep(0.03, 0.13, i.uv.y)) * 0.4;
                    col = _BaseColor.rgb;
                    col = lerp(col, _SecondColor.rgb * (0.7 + granules * 0.6), gut * 0.75);
                    col = lerp(col, _SecondColor.rgb * 1.2, saturate(bulb + pharynx));
                    alpha = saturate(_Opacity + fresnel * 0.5 + gut * 0.35);
                    col = col * lit + _RimColor.rgb * fresnel * 0.35;
                }
                else if (pattern == 1)
                {
                    // Vertex green marks ciliated bands; a metachronal wave travels around them while they beat.
                    float band = i.color.g;
                    float wave = sin((atan2(i.positionOS.x, i.positionOS.y) * 6.0 - _Time.y * _CiliaSpeed * 6.2831));
                    float shimmer = band * _CiliaActivity * (0.5 + 0.5 * wave);
                    float speckle = SWFbm(i.positionWS * 120.0, 3);
                    col = lerp(_BaseColor.rgb, _SecondColor.rgb, i.color.b * (0.7 + speckle * 0.3));
                    col = col * lit + _RimColor.rgb * (fresnel * 0.45 + shimmer * 0.35);
                    alpha = saturate(_Opacity + fresnel * 0.45 + band * 0.25 + i.color.b * 0.3);
                }
                else
                {
                    // Membrane thickness varies across the wing; interference shifts hue with viewing angle.
                    float thickness = 0.55 + SWFbm(float3(i.uv * 6.0, 0), 2) * 0.5;
                    float phase = thickness * (2.2 - ndv * 1.2) * 6.2831;
                    float3 film = 0.5 + 0.5 * cos(phase + float3(0.0, 2.1, 4.2));
                    float veins = 1.0 - smoothstep(0.0, 0.012, min(abs(frac(i.uv.y * 4.0) - 0.5) * 0.25, abs(i.uv.x - 0.5 + 0.18 * sin(i.uv.y * 3.0)) * 0.6));
                    col = lerp(film * 0.35 + 0.08, _SecondColor.rgb, veins);
                    float spec = pow(saturate(dot(reflect(-light.direction, n), v)), 48.0);
                    col = col * (lit * 0.6 + 0.2) + spec * light.color * 0.6;
                    alpha = saturate(_Opacity + veins * 0.6 + fresnel * 0.3);
                }

                col = lerp(col, col * 0.2, _SW_XRay * 0.7);
                alpha *= lerp(1.0, 0.35, _SW_XRay);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
