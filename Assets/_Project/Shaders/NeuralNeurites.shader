Shader "SynapseWorld/NeuralNeurites"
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
            Name "Neurites"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Include/SWNeural.hlsl"

            Varyings Vertex(uint vertexId : SV_VertexID)
            {
                static const float2 corners[6] = { float2(-1,-1), float2(1,-1), float2(1,1), float2(-1,-1), float2(1,1), float2(-1,1) };
                uint segment = vertexId / 6 * _Every;
                float2 corner = corners[vertexId % 6];
                float4 a = _Segments[segment * 2];
                float4 b = _Segments[segment * 2 + 1];
                float3 start = InWorld(a.xyz);
                float3 end = InWorld(b.xyz);
                float3 middle = (start + end) * 0.5;
                float pixel = PixelAt(middle);
                float3 along = (end - start) * 0.5;
                float reach = max(length(along), 1e-7);
                along /= reach;
                float3 side = normalize(cross(along, normalize(GetCameraPositionWS() - middle)) + 1e-6);
                along *= max(reach, LEAST * pixel) * corner.x;
                side *= max(_LineWidth, LEAST * pixel) * corner.y;
                uint cell = (uint)a.w;
                Varyings v;
                v.positionCS = TransformWorldToHClip(middle + along + side);
                v.local = corner;
                v.colour = Indicator(_Activity[cell + _ActivityOffset].z, _Cells[cell].w);
                return v;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                float fade = 1.0 - abs(i.local.y);
                return half4(i.colour * fade, 1);
            }
            ENDHLSL
        }
    }
}
