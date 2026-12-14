// Unlit helpers drawn over the scene: placement ghosts, selection rings, tool gizmos and field slices.
Shader "SynapseWorld/Overlay"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.55, 0.2, 0.5)
        _MainTex ("Field", 2D) = "white" {}
        _UseTexture ("Use field texture", Float) = 0
        _Rim ("Rim", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+50" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest [_ZTest]
        Cull Off

        Pass
        {
            Name "Overlay"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _MainTex_ST;
                float _UseTexture;
                float _Rim;
                float _ZTest;
            CBUFFER_END
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };

            Varyings Vertex(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = input.uv;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                float4 c = _Color;
                if (_UseTexture > 0.5) c *= SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                if (_Rim > 0.0)
                {
                    float ndv = abs(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.positionWS)));
                    c.a *= lerp(1.0, pow(1.0 - ndv, 2.0) * 2.0, _Rim);
                }
                return c;
            }
            ENDHLSL
        }
    }
}
