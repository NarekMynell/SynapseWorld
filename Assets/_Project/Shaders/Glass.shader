// Tank glass. A clean pane is seen almost only by what it reflects, so the reflection carries the look: the lamp as
// a soft box overhead, a window to one side and a dark room, mixed with the scene's own reflection probe. The cut
// edges of each pane glow green as float glass does, dust and faint smears catch the light, and condensation beads up
// on the inside when the air is humid.
Shader "SynapseWorld/Glass"
{
    Properties
    {
        _Tint ("Edge tint", Color) = (0.32, 0.56, 0.47, 1)
        _Condensation ("Condensation", Range(0, 1)) = 0
        _PaneHalfSize ("Pane half size (mm)", Vector) = (100, 75, 1.5, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" }

        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Include/SWCommon.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float _Condensation;
            float4 _PaneHalfSize;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float3 positionOS : TEXCOORD2;
            float3 normalOS : TEXCOORD3;
        };

        Varyings Vertex(Attributes input)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(input.normalOS);
            o.positionOS = input.positionOS.xyz;
            o.normalOS = input.normalOS;
            return o;
        }

        float Panel(float2 p, float2 centre, float2 halfSize, float soft)
        {
            float2 d = abs(p - centre) - halfSize;
            return 1.0 - smoothstep(0.0, soft, max(d.x, d.y));
        }

        // What a pane in a laboratory reflects: the lamp above as a soft box, a tall window to one side, a dark room.
        float3 Studio(float3 d, float3 lamp)
        {
            float3 room = lerp(float3(0.012, 0.013, 0.016), float3(0.045, 0.05, 0.058), saturate(d.y * 0.5 + 0.5));
            float above = d.y > 0.02 ? Panel(d.xz / d.y, float2(0.25, -0.15), float2(0.85, 0.42), 0.25) : 0.0;
            float beside = d.x > 0.02 ? Panel(d.zy / d.x, float2(-0.1, 0.45), float2(0.5, 0.65), 0.2) : 0.0;
            return room + above * lamp * 3.2 + beside * float3(0.55, 0.62, 0.72);
        }

        half4 Shade(Varyings i, float facing)
        {
            float3 n = normalize(i.normalWS) * facing;
            float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
            float ndv = saturate(abs(dot(n, v)));
            float fresnel = 0.04 + 0.96 * pow(1.0 - ndv, 5.0);
            Light light = GetMainLight();

            // The thin axis of the pane; faces along the other two are its cut edges.
            float3 halfSize = max(_PaneHalfSize.xyz, 1e-3);
            float thin = min(halfSize.x, min(halfSize.y, halfSize.z));
            float3 thinAxis = step(halfSize, float3(thin, thin, thin) * 1.001);
            float onFace = saturate(abs(dot(normalize(i.normalOS), thinAxis)));
            float3 toEdge = halfSize - abs(i.positionOS);
            float3 inPlane = lerp(toEdge, float3(1e5, 1e5, 1e5), thinAxis);
            float edge = (1.0 - smoothstep(0.0, 2.2, min(inPlane.x, min(inPlane.y, inPlane.z)))) * onFace;
            float cut = 1.0 - onFace;

            // Drops are worked out only on a pane that has any: a dry one is the same without them.
            float wet = 0.0;
            float3 dropNormal = normalize(n);
            [branch] if (_Condensation > 0.0)
            {
                float drops = 1.0 - smoothstep(0.18, 0.32, SWCells(i.positionWS * 0.9));
                float fine = 1.0 - smoothstep(0.1, 0.3, SWCells(i.positionWS * 3.1 + 5.0));
                wet = _Condensation * saturate(drops + fine * 0.5) * smoothstep(0.0, 40.0, i.positionWS.y) * onFace;
                dropNormal = normalize(n + (float3(SWValueNoise(i.positionWS * 1.7), 0, SWValueNoise(i.positionWS * 1.7 + 3.0)) - 0.5) * 2.0 * wet);
            }

            // Dust motes and the faint film every handled pane carries.
            float smear = SWFbm(i.positionWS * 0.035 + 7.0, 3);
            // Dust is smaller than a pixel from across the room; it only shows close up.
            float close = saturate(1.4 - length(fwidth(i.positionWS)) * 2.5);
            float dust = 0.0;
            [branch] if (close > 0.0) dust = smoothstep(0.93, 1.0, SWValueNoise(i.positionWS * 2.7)) * onFace * close;
            float film = smoothstep(0.45, 0.9, smear) * onFace;

            float3 r = reflect(-v, dropNormal);
            float3 probe = GlossyEnvironmentReflection(r, lerp(0.03, 0.25, saturate(wet + film * 0.4)), 1.0);
            float3 reflected = Studio(r, light.color) + probe * 0.6;
            float spec = pow(saturate(dot(reflect(-light.direction, dropNormal), v)), 220.0);

            float3 glow = _Tint.rgb * (0.05 + 0.22 * saturate(dot(light.color, float3(0.33, 0.33, 0.33))));
            float3 col = reflected * (fresnel + wet * 0.15) + spec * light.color * (0.7 + wet);
            col += glow * (edge * 0.3 + cut * 0.7);
            col += (dust * 0.03 + film * 0.008) * (light.color + 0.05);
            col += wet * 0.05;

            float alpha = saturate(fresnel * 0.75 + 0.012 + edge * 0.06 + cut * 0.45 + dust * 0.03 + film * 0.01 + wet * 0.25);
            return half4(SWFinite(col * lerp(1.0, 0.15, _SW_XRay)), alpha * lerp(1.0, 0.3, _SW_XRay));
        }
        ENDHLSL

        // The far side of each pane first, then the near side, so the two surfaces layer correctly.
        Pass
        {
            Name "GlassBack"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings i) : SV_Target { return Shade(i, -1.0); }
            ENDHLSL
        }

        Pass
        {
            Name "GlassFront"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings i) : SV_Target { return Shade(i, 1.0); }
            ENDHLSL
        }
    }
}
