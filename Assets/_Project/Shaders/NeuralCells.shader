Shader "SynapseWorld/NeuralCells"
{
    Properties
    {
        _PointSize ("Cell size (mm)", Float) = 0.004
        _LineWidth ("Neurite width (mm)", Float) = 0.0015
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay" }
        Blend One One
        BlendOp Max
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "Cells"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Include/SWNeural.hlsl"

            Varyings Vertex(uint vertexId : SV_VertexID)
            {
                static const float2 corners[6] = { float2(-1,-1), float2(1,-1), float2(1,1), float2(-1,-1), float2(1,1), float2(-1,1) };
                uint cell = vertexId / 6 * _Every;
                float2 corner = corners[vertexId % 6];
                float4 data = _Cells[cell];
                float3 centre = InWorld(data.xyz);
                float a = _Activity[cell + _ActivityOffset].z;
                float size = _PointSize * (1.0 + saturate(a * _ActivityScale) * _Swelling);
                size = max(size, LEAST * PixelAt(centre));
                Varyings v;
                v.positionCS = TransformWorldToHClip(centre + (UNITY_MATRIX_V[0].xyz * corner.x + UNITY_MATRIX_V[1].xyz * corner.y) * size);
                v.local = corner;
                v.colour = Indicator(a, data.w);
                return v;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                float disc = saturate(1.0 - dot(i.local, i.local));
                return half4(i.colour * disc, 1);
            }
            ENDHLSL
        }
    }
}
