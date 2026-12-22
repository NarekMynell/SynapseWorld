// Picks things out with a thin line round their silhouette. Their shapes are drawn flat into a mask, the selected one in
// red and the one under the pointer in green, and the line is laid where the mask ends. It has the same width on
// screen at any magnification, and covers nothing of the thing itself.
Shader "SynapseWorld/Outline"
{
    Properties
    {
        _SelectedColor ("Selected", Color) = (0.95, 0.64, 0.24, 1)
        _HoveredColor ("Under the pointer", Color) = (0.92, 0.94, 0.96, 0.75)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always
        ZWrite Off
        Cull Off

        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        float4 _Tail;
        float _InParts;
        #include "Include/SWTail.hlsl"
        #include "Include/SWParts.hlsl"

        struct FlatInput { float4 positionOS : POSITION; float4 color : COLOR; };
        struct FlatOutput { float4 positionCS : SV_POSITION; };

        FlatOutput Flat(FlatInput input)
        {
            FlatOutput o;
            float3 positionOS = input.positionOS.xyz;
            float3 normalOS = 0.0;
            SWBendTail(positionOS, normalOS);
            SWPlacePart(positionOS, normalOS, input.color);
            o.positionCS = TransformObjectToHClip(positionOS);
            return o;
        }

        half4 One(FlatOutput i) : SV_Target { return 1; }
        ENDHLSL

        Pass
        {
            Name "Selected"
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Flat
            #pragma fragment One
            ENDHLSL
        }

        Pass
        {
            Name "Hovered"
            ColorMask G
            HLSLPROGRAM
            #pragma vertex Flat
            #pragma fragment One
            ENDHLSL
        }

        Pass
        {
            Name "Line"
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Line
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _SelectedColor;
                float4 _HoveredColor;
            CBUFFER_END

            half4 Line(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 size = _BlitTexture_TexelSize.zw;
                float width = clamp(size.y / 620.0, 1.4, 3.2);
                float2 inside = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rg;
                float2 near = 0.0;
                [unroll] for (int i = 0; i < 12; i++)
                {
                    float a = i * 0.5235988;
                    float2 step = float2(cos(a), sin(a)) * _BlitTexture_TexelSize.xy * width;
                    near += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + step, 0).rg;
                    near += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + step * 0.5, 0).rg;
                }

                // Two dozen looks around the pixel: how many of them land on the shape tells how near its edge is.
                float2 edge = smoothstep(0.0, 0.3, near / 24.0) * (1.0 - inside);
                float4 chosen = float4(_SelectedColor.rgb, _SelectedColor.a * edge.x);
                float4 offered = float4(_HoveredColor.rgb, _HoveredColor.a * edge.y);
                return chosen.a >= offered.a ? chosen : offered;
            }
            ENDHLSL
        }
    }
}
