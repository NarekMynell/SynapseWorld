// Nervous-system view. Cells are camera-facing discs and neurites are thin ribbons, both expanded in the vertex
// shader from structured buffers. Activity is coloured like a genetically encoded calcium indicator.
Shader "SynapseWorld/NeuralActivity"
{
    Properties
    {
        _PointSize ("Cell size (mm)", Float) = 0.004
        _LineWidth ("Neurite width (mm)", Float) = 0.0015
        _Intensity ("Intensity", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay" }
        Blend One One
        ZWrite Off
        ZTest Always
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        float _PointSize;
        float _LineWidth;
        float _Intensity;
        float4x4 _BodyToWorld;
        StructuredBuffer<float4> _Cells;       // xyz body position, w class
        StructuredBuffer<float> _Activity;     // per cell
        StructuredBuffer<float4> _Segments;    // pairs of points: xyz, w owning cell
        float _ActivityScale;
        int _ActivityOffset;

        float3 ClassColour(float cls)
        {
            int c = (int)cls;
            if (c == 1) return float3(1.00, 0.62, 0.22);   // sensory
            if (c == 3 || c == 6) return float3(0.95, 0.30, 0.35); // motor, descending
            if (c == 4 || c == 5) return float3(0.85, 0.25, 0.25); // muscle, effector
            if (c == 9 || c == 8) return float3(0.35, 0.55, 1.00); // optic lobe, visual projection
            return float3(0.55, 0.62, 0.75);
        }

        float3 Indicator(float a, float cls)
        {
            float on = saturate(a * _ActivityScale);
            float off = saturate(-a * _ActivityScale);
            float3 rest = ClassColour(cls) * 0.06;
            float3 lit = lerp(float3(0.20, 0.85, 0.35), float3(0.92, 1.00, 0.80), on * on);
            return rest + lit * on * 1.6 - rest * off * 0.8 + float3(0.05, 0.12, 0.35) * off * 0.4;
        }

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 local : TEXCOORD0;
            float3 colour : TEXCOORD1;
        };

        Varyings CellVertex(uint vertexId : SV_VertexID)
        {
            uint cell = vertexId / 6;
            uint corner = vertexId % 6;
            float2 offsets[6] = { float2(-1,-1), float2(1,-1), float2(1,1), float2(-1,-1), float2(1,1), float2(-1,1) };
            float4 data = _Cells[cell];
            float3 centre = mul(_BodyToWorld, float4(data.xyz, 1)).xyz;
            float a = _Activity[cell + _ActivityOffset];
            float size = _PointSize * (1.0 + saturate(a * _ActivityScale) * 1.5);
            float3 right = UNITY_MATRIX_V[0].xyz;
            float3 up = UNITY_MATRIX_V[1].xyz;
            float2 o = offsets[corner];
            Varyings v;
            v.positionCS = TransformWorldToHClip(centre + (right * o.x + up * o.y) * size);
            v.local = o;
            v.colour = Indicator(a, data.w);
            return v;
        }

        Varyings SegmentVertex(uint vertexId : SV_VertexID)
        {
            uint segment = vertexId / 6;
            uint corner = vertexId % 6;
            float4 a = _Segments[segment * 2];
            float4 b = _Segments[segment * 2 + 1];
            float3 pa = mul(_BodyToWorld, float4(a.xyz, 1)).xyz;
            float3 pb = mul(_BodyToWorld, float4(b.xyz, 1)).xyz;
            float3 along = pb - pa;
            float3 view = normalize(GetCameraPositionWS() - (pa + pb) * 0.5);
            float3 side = normalize(cross(along, view) + 1e-6) * _LineWidth;
            float2 offsets[6] = { float2(0,-1), float2(1,-1), float2(1,1), float2(0,-1), float2(1,1), float2(0,1) };
            float2 o = offsets[corner];
            uint cell = (uint)a.w;
            Varyings v;
            v.positionCS = TransformWorldToHClip(lerp(pa, pb, o.x) + side * o.y);
            v.local = float2(0, o.y);
            v.colour = Indicator(_Activity[cell + _ActivityOffset], _Cells[cell].w) * 0.55;
            return v;
        }

        half4 CellFragment(Varyings i) : SV_Target
        {
            float r = dot(i.local, i.local);
            float disc = saturate(1.0 - r);
            return half4(i.colour * disc * disc * _Intensity, 1);
        }

        half4 SegmentFragment(Varyings i) : SV_Target
        {
            float fade = 1.0 - abs(i.local.y);
            return half4(i.colour * fade * _Intensity, 1);
        }
        ENDHLSL

        Pass
        {
            Name "Cells"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex CellVertex
            #pragma fragment CellFragment
            ENDHLSL
        }

        Pass
        {
            Name "Neurites"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SegmentVertex
            #pragma fragment SegmentFragment
            ENDHLSL
        }
    }
}
