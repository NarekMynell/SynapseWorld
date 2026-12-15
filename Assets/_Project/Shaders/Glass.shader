// Tank glass: Fresnel reflection, faint green body tint seen at grazing angles, and condensation that beads up on the
// inside when the air is humid.
Shader "SynapseWorld/Glass"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.80, 0.92, 0.88, 1)
        _Condensation ("Condensation", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" }

        Pass
        {
            Name "Glass"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Include/SWCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Condensation;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings Vertex(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 Fragment(Varyings i, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.normalWS) * (isFrontFace ? 1.0 : -1.0);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float ndv = saturate(abs(dot(n, v)));
                float fresnel = 0.04 + 0.96 * pow(1.0 - ndv, 5.0);

                float drops = 1.0 - smoothstep(0.18, 0.32, SWCells(i.positionWS * 0.9));
                float fine = 1.0 - smoothstep(0.1, 0.3, SWCells(i.positionWS * 3.1 + 5.0));
                float wet = _Condensation * saturate(drops + fine * 0.5) * smoothstep(0.0, 40.0, i.positionWS.y);
                float3 dropNormal = normalize(n + (float3(SWValueNoise(i.positionWS * 1.7), 0, SWValueNoise(i.positionWS * 1.7 + 3.0)) - 0.5) * 2.0 * wet);

                float3 reflected = GlossyEnvironmentReflection(reflect(-v, dropNormal), lerp(0.02, 0.2, wet), 1.0);
                Light light = GetMainLight();
                float spec = pow(saturate(dot(reflect(-light.direction, dropNormal), v)), 160.0);
                float3 col = reflected * (fresnel + wet * 0.15) + spec * light.color * (0.6 + wet);
                float alpha = saturate(fresnel * 0.7 + (1.0 - ndv) * 0.04 + wet * 0.25);
                col += _Tint.rgb * (1.0 - ndv) * 0.025 + wet * 0.06;
                return half4(col * lerp(1.0, 0.15, _SW_XRay), alpha * lerp(1.0, 0.3, _SW_XRay));
            }
            ENDHLSL
        }
    }
}
