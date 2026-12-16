// Translucent living tissue: the nematode with its organs inside it, larval skin, beating cilia, insect wing membranes
// with thin-film interference colours, and drops of liquid.
// The bodies are blended, but drawn at the very end of the opaque queue, after the scenery behind them has its
// colour. That gives them what a transparent surface never gets: a place in the depth prepass, so the lens can focus
// on them and ambient occlusion sees them, a shadow, and a place in the picture the water surface refracts.
Shader "SynapseWorld/Translucent"
{
    Properties
    {
        [Enum(Nematode,0,Larva,1,Wing,2,Cilia,3,Liquid,4,Film,5)] _Pattern ("Pattern", Float) = 0
        _BaseColor ("Tissue", Color) = (0.86, 0.84, 0.78, 0.35)
        _SecondColor ("Interior", Color) = (0.45, 0.33, 0.22, 1)
        _RimColor ("Rim", Color) = (0.95, 0.97, 1.0, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.45
        _CiliaSpeed ("Cilia beat (Hz)", Float) = 12
        _CiliaActivity ("Cilia activity", Range(0, 1)) = 1
        _Male ("Nematode: male", Range(0, 1)) = 0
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
            float _Male;
            float _Cull;
        CBUFFER_END

        TEXTURE2D(_DetailMap);
        SAMPLER(sampler_DetailMap);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 tangentOS : TANGENT;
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
            float4 tangentWS : TEXCOORD5;
        };

        // A cilium beats like an oar: a fast stroke toward the tail, a slow curl back. Neighbours are a little out of step,
        // so waves run round the band. Arrested, the cilia lie pressed forward.
        float3 Beat(float3 positionOS, float3 normalOS, float along, float around)
        {
            float phase = frac(_Time.y * _CiliaSpeed - around * 9.0);
            float stroke = phase < 0.35 ? smoothstep(0.0, 0.35, phase) : 1.0 - smoothstep(0.35, 1.0, phase);
            float swing = lerp(-0.75, lerp(-0.55, 0.85, stroke), _CiliaActivity);
            return positionOS + float3(0.0, 0.0, -1.0) * (swing * along * along * 0.014);
        }

        Varyings Vertex(Attributes input)
        {
            Varyings o;
            if (_Pattern > 2.5 && _Pattern < 3.5) input.positionOS.xyz = Beat(input.positionOS.xyz, input.normalOS, input.color.r, input.color.g);
            o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(input.normalOS);
            o.uv = input.uv;
            o.color = input.color;
            o.positionOS = input.positionOS.xyz;
            o.tangentWS = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w);
            return o;
        }

        // ---- The organs of the nematode --------------------------------------------------------------------------------
        // The body is a clear tube, and each organ a smaller tube or an ellipsoid inside it. The line of sight is bent at the
        // cuticle and followed through the body, so the organs have depth: they shift against the outline as one looks round
        // the animal, and those in front hide those behind. Lengths across are in body radii, along in body lengths (0 nose,
        // 1 tail); positions after WormAtlas (adult hermaphrodite).
        struct Passage
        {
            float2 from;      // where the line enters, across the body (x dorsal, y left)
            float2 way;       // its direction across the body, unit
            float along;      // how far along the body it enters
            float drift;      // change along the body per unit of way
        };

        // Adds one organ: front to back, what is nearer covers what is farther.
        void Cover(inout float3 seen, inout float clear, float3 colour, float density)
        {
            seen += clear * density * colour;
            clear *= 1.0 - density;
        }

        // Passes through a tube of radius r about c: how much of it lies on the way, and where the way meets it.
        bool ThroughTube(Passage p, float2 c, float r, out float chord, out float meets)
        {
            float2 m = c - p.from;
            meets = dot(m, p.way);
            float off = dot(m, m) - meets * meets;
            float h = r * r - off;
            chord = h > 0.0 ? 2.0 * sqrt(h) : 0.0;
            meets -= chord * 0.5;
            return h > 0.0;
        }

        bool ThroughEgg(Passage p, float2 c, float at, float r, float halfLength, out float meets, out float rim)
        {
            float3 a = float3((p.from - c) / r, (p.along - at) / halfLength);
            float3 b = float3(p.way / r, p.drift / halfLength);
            float A = dot(b, b);
            float B = dot(a, b);
            float D = B * B - A * (dot(a, a) - 1.0);
            meets = (-B - sqrt(max(D, 0.0))) / A;
            rim = 1.0 - saturate(D / max(A, 1e-5));
            return D > 0.0 && meets > 0.0;
        }

        float Bump(float x, float at, float width)
        {
            float d = (x - at) / width;
            return exp(-d * d);
        }

        float4 Nematode(Passage p, float thickness)
        {
            float3 seen = 0.0;
            float clear = 1.0;
            float middle = p.along + p.drift * thickness * 0.5;
            float s = saturate(middle);

            // The gut lies a little to one side of the gonad and changes side at mid-body.
            float side = lerp(0.2, -0.2, smoothstep(0.42, 0.58, s));
            float2 gutAt = float2(0.16, side) * smoothstep(0.17, 0.24, s) * (1.0 - smoothstep(0.8, 0.92, s));
            float gutSize = 0.5 * smoothstep(0.165, 0.19, s) * (1.0 - smoothstep(0.88, 0.945, s));
            // The pharynx: two bulbs on a slender tube, and the grinder in the second.
            float pharynxSize = (0.3 + 0.28 * Bump(s, 0.088, 0.016) - 0.1 * Bump(s, 0.122, 0.018) + 0.4 * Bump(s, 0.152, 0.0145)) * smoothstep(0.008, 0.03, s) * (1.0 - smoothstep(0.164, 0.172, s));

            float gutChord, gutMeets, pharynxChord, pharynxMeets;
            bool gut = ThroughTube(p, gutAt, gutSize, gutChord, gutMeets) && gutSize > 0.02;
            bool pharynx = ThroughTube(p, 0.0, pharynxSize, pharynxChord, pharynxMeets) && pharynxSize > 0.02;

            // The gonad folds back on itself, one arm before and one behind the middle: clear, with rows of oocytes.
            float2 gonadAt = float2(-0.3, -side * 1.3);
            float gonadSize = 0.36 * smoothstep(0.27, 0.33, s) * (1.0 - smoothstep(lerp(0.7, 0.88, _Male), lerp(0.76, 0.93, _Male), s));
            float gonadChord, gonadMeets;
            bool gonad = ThroughTube(p, gonadAt, gonadSize, gonadChord, gonadMeets) && gonadSize > 0.02;

            // Eggs wait in the uterus, either side of the vulva, in a loose double file.
            float eggMeets = 1e5;
            float eggRim = 0.0;
            [unroll] for (int row = 0; row < 2; row++)
            {
                float spacing = 0.056;
                float start = 0.40 + row * 0.028;
                float k = clamp(round((s - start) / spacing), 0.0, 3.0);
                float at = start + k * spacing + 0.006 * sin(k * 5.1 + row * 2.0);
                float meets, rim;
                if (_Male < 0.5 && ThroughEgg(p, float2(-0.28 + 0.1 * sin(k * 3.7 + row), row == 0 ? -0.34 : 0.3), at, 0.39, 0.0265, meets, rim) && meets < eggMeets)
                {
                    eggMeets = meets;
                    eggRim = rim;
                }
            }

            float grains = SWFbm(float3(s * 150.0, atan2(p.from.y, p.from.x) * 2.0, 1.0), 3);
            float lumps = SWFbm(float3(s * 46.0, atan2(p.from.y, p.from.x) * 1.2, 4.0), 2);
            float3 gutColour = lerp(_SecondColor.rgb, _SecondColor.rgb * 2.1, lumps) * (0.55 + grains * 0.9);
            float gutDensity = gut ? saturate(1.0 - exp(-gutChord * (1.1 + grains * 1.2))) : 0.0;
            // Muscle of the pharynx is clear; the cuticle that lines it, and the grinder's teeth, are dark.
            float lining = Bump(length(p.from + p.way * max(0.0, dot(-p.from, p.way))), 0.0, 0.07) * 0.5 + Bump(s, 0.153, 0.004) * Bump(length(p.from + p.way * max(0.0, dot(-p.from, p.way))), 0.0, 0.2);
            float3 pharynxColour = lerp(float3(0.80, 0.78, 0.68), float3(0.20, 0.15, 0.10), saturate(lining));
            float pharynxDensity = pharynx ? saturate(1.0 - exp(-pharynxChord * 0.75)) : 0.0;
            float cellLines = 0.5 + 0.5 * cos(s * 6.2831853 * 46.0);
            float proximal = smoothstep(0.31, 0.36, s) * (1.0 - smoothstep(0.64, 0.69, s));
            float3 gonadColour = float3(0.86, 0.85, 0.76) * (1.0 - 0.22 * proximal * smoothstep(0.75, 1.0, cellLines));
            float gonadDensity = gonad ? saturate(1.0 - exp(-gonadChord * 0.55)) : 0.0;
            float3 eggColour = lerp(float3(0.90, 0.87, 0.74), float3(0.42, 0.36, 0.25), smoothstep(0.62, 0.98, eggRim)) * (0.9 + 0.2 * grains);
            float eggDensity = eggMeets < 1e4 ? lerp(0.62, 0.9, smoothstep(0.5, 0.95, eggRim)) : 0.0;

            // Front to back. Gut and gonad lie side by side, so whichever the line meets first covers the other.
            if (pharynxDensity > 0.0) Cover(seen, clear, pharynxColour, pharynxDensity);
            float nearest = min(eggMeets, gonad ? gonadMeets : 1e5);
            if (gutDensity > 0.0 && gutMeets <= nearest) Cover(seen, clear, gutColour, gutDensity);
            if (eggDensity > 0.0) Cover(seen, clear, eggColour, eggDensity);
            if (gonadDensity > 0.0) Cover(seen, clear, gonadColour, gonadDensity);
            if (gutDensity > 0.0 && gutMeets > nearest) Cover(seen, clear, gutColour, gutDensity);
            // Muscle and skin round them: a faint milky haze, thicker where the line runs along the wall.
            Cover(seen, clear, _BaseColor.rgb, saturate(1.0 - exp(-thickness * 0.22 * _Opacity * 2.0)));
            return float4(seen, 1.0 - clear);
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
                    // Bend the line of sight into the body and take it apart along the body's own axes.
                    float3 t = SWNormalizeOr(i.tangentWS.xyz, float3(0.0, 0.0, 1.0));
                    float3 round = SWNormalizeOr(cross(t, n), float3(1.0, 0.0, 0.0));
                    float3 into = refract(-v, n, 1.0 / 1.36);
                    float2 across = float2(dot(into, n), dot(into, round));
                    float span = max(length(across), 1e-3);
                    across /= span;
                    float angle = i.uv.x * 6.2831853;
                    float ca = cos(angle);
                    float sa = sin(angle);
                    Passage p;
                    p.from = float2(ca, sa);
                    p.way = float2(across.x * ca - across.y * sa, across.x * sa + across.y * ca);
                    p.along = i.uv.y;
                    // The radius is in millimetres and the animal about one long; toward the head the count goes down.
                    p.drift = -dot(into, t) / span * i.tangentWS.w;
                    float thickness = min(-2.0 * across.x, 2.0);
                    float4 inside = Nematode(p, thickness);
                    float gloss = pow(saturate(dot(reflect(-light.direction, n), v)), 90.0) * light.shadowAttenuation;
                    float wall = fresnel * 0.42;
                    col = inside.rgb * lit * 1.5 * (1.0 - wall) + _RimColor.rgb * (wall * (0.35 + 0.5 * lit) + gloss * 0.7);
                    alpha = saturate(inside.a * (1.0 - wall) + wall + gloss * 0.7);
                    // The colour above is already weighted by how much of it there is.
                    col /= max(alpha, 1e-3);
                }
                else if (pattern == 1)
                {
                    // Clear skin over the organs: thin where it is looked through, denser toward the outline, where the line of
                    // sight runs along it. Green marks the belts of ciliated cells, blue what lies close under the skin.
                    float band = saturate(i.color.g);
                    float close = saturate(i.color.b);
                    float cells = SWCells(i.positionOS * 210.0);
                    float speckle = SWFbm(i.positionOS * 160.0, 3);
                    col = lerp(_BaseColor.rgb, _SecondColor.rgb, saturate(close * (0.5 + speckle * 0.7) + band * 0.35));
                    col *= 0.9 + 0.2 * smoothstep(0.1, 0.6, cells);
                    float gloss = pow(saturate(dot(reflect(-light.direction, n), v)), 60.0) * light.shadowAttenuation;
                    col = col * lit * 1.45 + _RimColor.rgb * (fresnel * 0.28 + gloss * 0.5);
                    alpha = saturate(_Opacity * (0.75 + 0.5 * speckle) + fresnel * 0.5 + band * 0.12 + gloss * 0.5);
                }
                else if (pattern == 3)
                {
                    col = _BaseColor.rgb * lit * 1.5;
                    alpha = _Opacity * (1.0 - 0.5 * saturate(i.color.r));
                }
                else if (pattern == 4)
                {
                    // A drop or a boiled sweet: clear, tinted by how much of it the light has come through, with the sharp
                    // highlight and the bright far edge of a lens.
                    float through = ndv;
                    float3 tint = lerp(float3(1.0, 1.0, 1.0), _BaseColor.rgb, 0.35 + 0.65 * through);
                    float gloss = pow(saturate(dot(reflect(-light.direction, n), v)), 160.0) * light.shadowAttenuation;
                    float far = pow(saturate(dot(refract(-v, n, 0.75), -light.direction) * -1.0), 3.0) * light.shadowAttenuation;
                    col = tint * _BaseColor.rgb * (lit * 0.9 + far * light.color * 0.35) + _RimColor.rgb * (fresnel * 0.35 * ambient + gloss * 2.5 * light.color);
                    alpha = saturate(_Opacity * (0.45 + 0.55 * through) + fresnel * 0.55 + gloss);
                }
                else if (pattern == 5)
                {
                    // A film of bacteria: milky, thicker in heaps, thinning out to nothing at its edge (uv.x = 1).
                    float heaps = SWFbm(i.positionWS * 1.1, 4);
                    float colonies = 1.0 - smoothstep(0.05, 0.5, SWCells(i.positionWS * 3.4));
                    float gloss = pow(saturate(dot(reflect(-light.direction, n), v)), 40.0) * light.shadowAttenuation;
                    col = _BaseColor.rgb * lit * (0.9 + 0.35 * heaps) + gloss * 0.12;
                    float rim = 1.0 - smoothstep(0.72, 1.0, i.uv.x + (heaps - 0.5) * 0.3);
                    alpha = saturate(_Opacity * (0.45 + heaps * 0.9 + colonies * 0.2) * rim);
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
