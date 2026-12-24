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
        _Mirror ("Nematode: which flank the belly is on", Float) = 1
        _Eggs ("Nematode: eggs in the uterus", Float) = 8
        _DetailMap ("Wing: depth in a vein, membrane thickness, share of vein or hair, share of wing", 2D) = "black" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [HideInInspector] _Tail ("Bend of the tail", Vector) = (0, 0, 0, 0)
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
            float _Mirror;
            float _Eggs;
            float _Cull;
            float4 _Tail;
        CBUFFER_END

        #include "Include/SWTail.hlsl"

        // Drops and films lie on the ground.
        #define SW_IS_ANIMAL (_Pattern < 3.5)

        TEXTURE2D(_DetailMap);
        SAMPLER(sampler_DetailMap);
        float4 _DetailMap_TexelSize;

        // The map of the wing (tools/bodies/drosophila.py). Red tells how far inside a vein a place lies, up to twelve dots
        // either way, so that the edge of a vein is sharp from as near as one looks; from afar, where a vein is thinner than a
        // pixel, blue tells how much of the place is vein. Outside the wing blue is the hairs of its edge. There is nothing
        // where there is neither.
        float4 SWWing(float2 uv, out float vein)
        {
            float4 map = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uv);
            float2 dots = fwidth(uv * _DetailMap_TexelSize.zw);
            float size = max(dots.x, dots.y);
            float sharp = saturate((map.r - 0.5) * 24.0 / max(size, 0.3) + 0.5);
            vein = max(lerp(sharp, map.b, saturate(size * 1.6 - 0.8)), map.b * (1.0 - map.a));
            clip(max(map.a, map.b) - 0.08);
            return map;
        }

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
            // The grain of the tissue is worked out from the place on the body, so it goes with the bend.
            float3 positionOS = input.positionOS.xyz;
            float3 normalOS = input.normalOS;
            SWBendTail(positionOS, normalOS);
            o.positionWS = TransformObjectToWorld(positionOS);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(normalOS);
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

        // What the line of sight meets inside the worm, front to back: colour scattered toward the eye and how much of the
        // view it covers. Seen by reflected light the animal is glass-clear muscle and skin round a gut packed with
        // granules, which scatter light and look pale and grainy; the pharynx is clear muscle with a dark lining, eggs
        // are clear shells round grainy cells.
        float4 Nematode(Passage p, float thickness)
        {
            float3 seen = 0.0;
            float clear = 1.0;
            float middle = p.along + p.drift * thickness * 0.5;
            float s = saturate(middle);
            float male = step(0.5, _Male);
            float round = atan2(p.from.y, p.from.x);

            // The gut runs from the pharynx to the rectum, pushed to the back by the gonad and uterus at mid-body.
            float side = lerp(0.2, -0.2, smoothstep(0.42, 0.58, s));
            float gutSpan = smoothstep(0.138, 0.158, s) * (1.0 - smoothstep(0.86, 0.9, s));
            float2 gutAt = float2(0.2 * smoothstep(0.2, 0.3, s) * (1.0 - smoothstep(0.72, 0.84, s)), side * 0.6);
            float gutSize = lerp(0.62, 0.46, smoothstep(0.2, 0.34, s) * (1.0 - smoothstep(0.7, 0.84, s))) * gutSpan * (1.0 - 0.25 * smoothstep(0.78, 0.9, s));
            // The pharynx: a slender tube with two bulbs, the grinder in the second.
            float pharynxSize = (0.26 + 0.26 * Bump(s, 0.076, 0.014) - 0.08 * Bump(s, 0.103, 0.016) + 0.38 * Bump(s, 0.128, 0.013)) * smoothstep(0.004, 0.02, s) * (1.0 - smoothstep(0.14, 0.148, s));

            float gutChord, gutMeets, pharynxChord, pharynxMeets;
            bool gut = gutSize > 0.02 && ThroughTube(p, gutAt, gutSize, gutChord, gutMeets);
            bool pharynx = pharynxSize > 0.02 && ThroughTube(p, 0.0, pharynxSize, pharynxChord, pharynxMeets);

            // The gonad: in her two arms folded back on themselves, before and behind the vulva; in him one arm that ends
            // in the seminal vesicle, dense with sperm.
            float2 gonadAt = float2(-0.34, -side * 0.9);
            float gonadSpan = lerp(smoothstep(0.26, 0.32, s) * (1.0 - smoothstep(0.7, 0.76, s)), smoothstep(0.3, 0.38, s) * (1.0 - smoothstep(0.86, 0.92, s)), male);
            float gonadSize = 0.4 * gonadSpan;
            float gonadChord, gonadMeets;
            bool gonad = gonadSize > 0.02 && ThroughTube(p, gonadAt, gonadSize, gonadChord, gonadMeets);

            // Eggs wait in the uterus on either side of the vulva, in a loose double file.
            float eggMeets = 1e5;
            float eggRim = 0.0;
            float eggGrain = 0.0;
            if (male < 0.5 && s > 0.3 && s < 0.7)
            {
                int eggs = (int)clamp(_Eggs, 0.0, 14.0);
                [loop] for (int e = 0; e < eggs; e++)
                {
                    float rank = floor(e * 0.5);
                    float fore = (e & 1) == 0 ? -1.0 : 1.0;
                    float at = 0.5 + fore * (0.022 + rank * 0.031) + 0.004 * sin(e * 5.1);
                    float2 centre = float2(-0.3 + 0.08 * sin(e * 3.7), (fmod(rank, 2.0) < 0.5 ? -0.3 : 0.3) * fore);
                    float meets, rim;
                    if (ThroughEgg(p, centre, at, 0.32, 0.028, meets, rim) && meets < eggMeets)
                    {
                        eggMeets = meets;
                        eggRim = rim;
                        eggGrain = e;
                    }
                }
            }

            // Gut granules: fine grains, some bright where they catch the light, in cells with clearer borders, round a
            // lumen that shows as a paler thread.
            float grains = SWFbm(float3(s * 170.0, round * 6.8, 1.0), 2);
            float clumps = SWFbm(float3(s * 44.0, round * 1.8, 4.0), 2);
            float glint = smoothstep(0.66, 0.78, SWValueNoise(float3(s * 420.0, round * 16.8, 7.0)));
            float cells = 0.5 + 0.5 * cos(s * 6.2831853 * 21.0 + round);
            float core = gut ? saturate(1.0 - gutChord / max(2.0 * gutSize, 1e-3)) : 0.0;
            float lumen = gut ? Bump(core, 0.0, 0.16) * 0.35 : 0.0;
            float3 gutColour = _SecondColor.rgb * lerp(0.8, 1.35, clumps) * (0.8 + 0.4 * grains);
            gutColour = lerp(gutColour, float3(0.84, 0.78, 0.6), glint * 0.1 + lumen * 0.7);
            gutColour *= 1.0 - 0.14 * smoothstep(0.8, 1.0, cells);
            float gutDensity = gut ? saturate(1.0 - exp(-gutChord * (1.9 + grains * 0.9))) * (1.0 - 0.2 * lumen) : 0.0;

            // The muscle of the pharynx is hardly denser than what lies round it: it shows by a faint outline and by the
            // thin dark cuticle that lines its channel and makes the teeth of the grinder.
            float pharynxEdge = pharynx ? pow(saturate(1.0 - pharynxChord / max(2.0 * pharynxSize, 1e-3)), 2.0) : 0.0;
            float axis = length(p.from + p.way * max(0.0, dot(-p.from, p.way)));
            float lining = saturate(Bump(axis, 0.0, 0.035) * 0.45 + Bump(s, 0.129, 0.003) * Bump(axis, 0.0, 0.12) * 1.1);
            float3 pharynxColour = lerp(lerp(float3(0.80, 0.79, 0.71), float3(0.92, 0.91, 0.83), pharynxEdge), float3(0.2, 0.16, 0.11), lining * (pharynx ? 1.0 : 0.0));
            float pharynxDensity = pharynx ? saturate(0.07 + 0.2 * pharynxEdge + lining * 0.5) : 0.0;

            float divisions = 0.5 + 0.5 * cos(s * 6.2831853 * lerp(46.0, 120.0, male));
            float proximal = lerp(smoothstep(0.31, 0.36, s) * (1.0 - smoothstep(0.64, 0.69, s)), smoothstep(0.62, 0.7, s), male);
            float3 gonadColour = lerp(float3(0.84, 0.84, 0.76), float3(0.97, 0.95, 0.86), male * proximal) * (1.0 - 0.2 * proximal * smoothstep(0.75, 1.0, divisions) * (1.0 - male));
            gonadColour *= 0.9 + 0.2 * SWValueNoise(float3(s * 300.0, round * 6.0, 2.0)) * male;
            float gonadDensity = gonad ? saturate(1.0 - exp(-gonadChord * lerp(0.3, lerp(0.35, 1.1, proximal), male))) : 0.0;

            // An egg: grainy cells in a thin shell that shows as a fine paler line at its outline.
            float eggCells = SWCells(float3(s * 110.0, round * 4.4, eggGrain * 3.1));
            float3 eggColour = lerp(float3(0.66, 0.62, 0.50) * (0.85 + 0.3 * eggCells), float3(0.88, 0.86, 0.77), smoothstep(0.78, 0.99, eggRim));
            float eggDensity = eggMeets < 1e4 ? lerp(0.4, 0.5, smoothstep(0.78, 0.99, eggRim)) : 0.0;

            // Muscle, skin and the fluid round the organs are milky, not glass: a part of them lies before the organs and
            // veils them, the rest behind. The head, which is all pharynx, and the tail are clearer than the trunk.
            float flesh = lerp(0.5, 1.0, smoothstep(0.09, 0.2, s)) * (1.0 - 0.45 * smoothstep(0.86, 0.98, s)) * _Opacity;
            Cover(seen, clear, _BaseColor.rgb, saturate(1.0 - exp(-thickness * 0.2 * flesh)));
            // Front to back. Gut and gonad lie side by side, so whichever the line meets first covers the other.
            if (pharynxDensity > 0.0) Cover(seen, clear, pharynxColour, pharynxDensity);
            float nearest = min(eggMeets, gonad ? gonadMeets : 1e5);
            if (gutDensity > 0.0 && gutMeets <= nearest) Cover(seen, clear, gutColour, gutDensity);
            if (eggDensity > 0.0) Cover(seen, clear, eggColour, eggDensity);
            if (gonadDensity > 0.0) Cover(seen, clear, gonadColour, gonadDensity);
            if (gutDensity > 0.0 && gutMeets > nearest) Cover(seen, clear, gutColour, gutDensity);
            Cover(seen, clear, _BaseColor.rgb, saturate(1.0 - exp(-thickness * 0.9 * flesh)));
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
                SWNearFade(i.positionWS, i.positionCS, SW_IS_ANIMAL);
                float3 n = SWNormalizeOr(i.normalWS, float3(0.0, 1.0, 0.0)) * (isFrontFace ? 1.0 : -1.0);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float ndv = saturate(dot(n, v));
                float fresnel = pow(1.0 - ndv, 3.0);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                light.color += SWBeam(i.positionWS, light.direction);
                float wrap = saturate((dot(n, light.direction) + 0.6) / 1.6);
                float3 ambient = SampleSH(n);
                float3 lit = light.color * wrap * lerp(0.4, 1.0, light.shadowAttenuation) + ambient;
                // Tissue scatters light inside itself instead of throwing it all back: it never burns out to white.
                lit = lit / (1.0 + dot(lit, float3(0.3, 0.45, 0.25)));
                int pattern = (int)_Pattern;
                float3 col;
                float alpha;
                // The grain of the skin of a larva, or of a film of bacteria.
                bool bacteria = pattern == 5;
                float cells = 0.0;
                float grain = 0.0;
                [branch] if (bacteria || pattern == 1)
                {
                    cells = SWCells(bacteria ? i.positionWS * 3.4 : i.positionOS * 210.0);
                    grain = SWFbm(bacteria ? i.positionWS * 1.1 : i.positionOS * 160.0, bacteria ? 4 : 3);
                }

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
                    // The belly lies to one flank or the other, as the animal happens to have come to lie.
                    Passage p;
                    p.from = float2(ca * _Mirror, sa);
                    p.way = float2((across.x * ca - across.y * sa) * _Mirror, across.x * sa + across.y * ca);
                    p.along = i.uv.y;
                    // The radius is in millimetres and the animal about one long; toward the head the count goes down.
                    p.drift = -dot(into, t) / span * i.tangentWS.w;
                    float thickness = min(-2.0 * across.x, 2.0);
                    float4 inside = Nematode(p, thickness);

                    // The cuticle is wet and ringed: the rings and the ridge along each flank break up the mirror image
                    // of the lamp where the lens is close enough to tell them apart.
                    float rings = i.uv.y * 560.0;
                    float fine = saturate(1.0 - fwidth(rings) * 0.9);
                    float ridge = Bump(abs(sa), 1.0, 0.05) * sign(ca);
                    float3 wet = SWNormalizeOr(n + t * (sin(rings * 6.2831853) * 0.1 * fine) + round * (ridge * 0.25 * fine), n);
                    // The cuticle is moist, not a mirror: a thin streak of the lamp along the body and little of the room.
                    float mirror = 0.02 + 0.45 * pow(1.0 - ndv, 5.0);
                    float3 halfway = SWNormalizeOr(light.direction + v, n);
                    float highlight = saturate(dot(wet, halfway));
                    float facing = saturate(dot(n, light.direction) * 3.0 + 0.3) * light.shadowAttenuation;
                    float3 gloss = light.color * facing * (pow(highlight, 700.0) * 2.2 + pow(highlight, 60.0) * 0.1);
                    float3 sky = max(SampleSH(reflect(-v, wet)), 0.0) * mirror;
                    // Light that has gone through the animal comes out again on the far side of the lamp.
                    float through = pow(saturate(dot(-v, light.direction) * 0.5 + 0.5), 3.0) * light.shadowAttenuation;
                    float3 tissue = lit * 1.15 + light.color * through * 0.2;
                    // The body wall seen along itself, at the outline, is denser than seen through.
                    float wall = fresnel * 0.55 * (1.0 - inside.a);
                    float3 shine = gloss + sky;
                    col = (inside.rgb + _BaseColor.rgb * 0.9 * wall) * tissue * (1.0 - mirror) + shine;
                    alpha = saturate((inside.a + wall) * (1.0 - mirror) + mirror * 0.85 + dot(gloss, float3(0.3, 0.45, 0.25)));
                    // The colour above is already weighted by how much of it there is.
                    col /= max(alpha, 1e-3);
                }
                else if (pattern == 1)
                {
                    // Clear skin over the organs: thin where it is looked through, denser toward the outline, where the line of
                    // sight runs along it. Green marks the belts of ciliated cells, blue what lies close under the skin.
                    float band = saturate(i.color.g);
                    float close = saturate(i.color.b);
                    float speckle = grain;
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
                    float heaps = grain;
                    float colonies = 1.0 - smoothstep(0.05, 0.5, cells);
                    float gloss = pow(saturate(dot(reflect(-light.direction, n), v)), 40.0) * light.shadowAttenuation;
                    col = _BaseColor.rgb * lit * (0.9 + 0.35 * heaps) + gloss * 0.12;
                    float rim = 1.0 - smoothstep(0.72, 1.0, i.uv.x + (heaps - 0.5) * 0.3);
                    alpha = saturate(_Opacity * (0.45 + heaps * 0.9 + colonies * 0.2) * rim);
                }
                else
                {
                    // A clear membrane with brown veins, set with hairs finer than a hundredth of a millimetre. Only where it
                    // mirrors the light does the thin film show its colours, which shift with the thickness of the membrane
                    // and the angle of view.
                    float vein;
                    float4 map = SWWing(i.uv, vein);
                    float2 h = i.uv * _DetailMap_TexelSize.zw * 0.26;
                    h.x += 0.5 * fmod(floor(h.y), 2.0);
                    float hair = (1.0 - smoothstep(0.12, 0.3, length(frac(h) - 0.5))) * saturate(1.4 - 2.4 * fwidth(h.y));
                    float phase = (0.7 + map.g * 1.1) * (1.15 + ndv * 0.85) * 6.2831;
                    float3 film = 0.5 + 0.5 * cos(phase + float3(0.0, 2.1, 4.2));
                    float spec = pow(saturate(dot(reflect(-light.direction, n), v)), 26.0);
                    float mirror = saturate(fresnel * 0.42 + spec * 0.8) * (1.0 - vein);
                    col = lerp(_BaseColor.rgb, _SecondColor.rgb, max(vein, hair * 0.6)) * lit;
                    col = lerp(col, lerp(float3(1.0, 1.0, 1.0), film * 1.5, 0.32) * (light.color * 0.5 + ambient * 0.5), mirror);
                    alpha = lerp(map.a * saturate(_Opacity + hair * 0.16 + mirror * 0.5), 0.92, vein);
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
            half4 Fragment(Varyings i) : SV_Target
            {
                SWNearFade(i.positionWS, i.positionCS, SW_IS_ANIMAL);
                float vein;
                if (_Pattern > 1.5 && _Pattern < 2.5) SWWing(i.uv, vein);
                return i.positionCS.z;
            }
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
            half4 Fragment(Varyings i, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                SWNearFade(i.positionWS, i.positionCS, SW_IS_ANIMAL);
                float vein;
                if (_Pattern > 1.5 && _Pattern < 2.5) SWWing(i.uv, vein);
                return half4(SWNormalizeOr(i.normalWS, float3(0.0, 1.0, 0.0)) * (isFrontFace ? 1.0 : -1.0), 0);
            }
            ENDHLSL
        }
    }
}
