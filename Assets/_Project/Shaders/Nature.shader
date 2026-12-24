// Procedural natural surfaces (soil, sand, stone, leaves, wood, fruit, mushrooms, biofilm). Detail is computed per pixel
// in millimetres, so it stays sharp at macro magnification: the ground in those of the world, a thing that can be moved in
// its own. Instanced draws carry a tint, a seed and their size per instance.
Shader "SynapseWorld/Nature"
{
    Properties
    {
        [Enum(Mineral,0,Leaf,1,Wood,2,Fruit,3,Biofilm,4,Stone,5,Cap,6)] _Pattern ("Pattern", Float) = 0
        _BaseColor ("Base", Color) = (0.36, 0.27, 0.19, 1)
        _SecondColor ("Second", Color) = (0.22, 0.16, 0.11, 1)
        _ThirdColor ("Accent", Color) = (0.55, 0.47, 0.38, 1)
        _NoiseScale ("Noise scale (1/mm)", Float) = 0.35
        _GrainScale ("Grain scale (1/mm)", Float) = 3.0
        _Contrast ("Contrast", Float) = 1.6
        _Smoothness ("Smoothness", Range(0, 1)) = 0.15
        _BumpStrength ("Bump", Float) = 1.0
        _MoistureResponse ("Moisture response", Range(0, 1)) = 1
        _Translucency ("Translucency", Range(0, 2)) = 0
        _WindAmplitude ("Wind amplitude (mm)", Float) = 0
        _WindFrequency ("Wind frequency (Hz)", Float) = 0.8
        _Decay ("Decay", Range(0, 1)) = 0
        _Shore ("Blends into the shore colours by vertex green", Range(0, 1)) = 0
        _ShoreBase ("Shore base", Color) = (0.72, 0.64, 0.51, 1)
        _ShoreSecond ("Shore second", Color) = (0.60, 0.52, 0.40, 1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Pattern;
            float4 _BaseColor;
            float4 _SecondColor;
            float4 _ThirdColor;
            float _NoiseScale;
            float _GrainScale;
            float _Contrast;
            float _Smoothness;
            float _BumpStrength;
            float _MoistureResponse;
            float _Translucency;
            float _WindAmplitude;
            float _WindFrequency;
            float _Decay;
            float _Shore;
            float4 _ShoreBase;
            float4 _ShoreSecond;
            float _Cull;
        CBUFFER_END
        // The soil is the only material with a shore.
        #define SW_IS_GROUND (_Shore > 0.5)

        UNITY_INSTANCING_BUFFER_START(SWInstance)
            UNITY_DEFINE_INSTANCED_PROP(float4, _InstanceColor)
            UNITY_DEFINE_INSTANCED_PROP(float4, _InstanceParams)
        UNITY_INSTANCING_BUFFER_END(SWInstance)

        #include "Include/SWCommon.hlsl"
        #include "Include/SWInstances.hlsl"

        // Vertex colour red is the bending weight: 0 at the anchored base, 1 at the free tip.
        void SWDeform(inout float3 positionOS, inout float3 normalOS, float4 color, float4 instanceParams)
        {
            if (_WindAmplitude <= 0.0) return;
            float3 anchorWS = SWObjectToWorld(float3(0, 0, 0));
            float phase = dot(anchorWS.xz, float2(0.071, 0.053)) + instanceParams.x * 6.2831;
            float t = _Time.y * _WindFrequency * 6.2831;
            float gust = 0.55 + 0.45 * sin(t * 0.23 + anchorWS.x * 0.01);
            float sway = (sin(t + phase) * 0.65 + sin(t * 2.31 + phase * 1.7) * 0.35) * (0.25 + _SW_Wind.w * gust);
            float3 windOS = SWWorldToObjectDirection(normalize(_SW_Wind.xyz + float3(0.0001, 0, 0)));
            float weight = color.r * color.r;
            positionOS += windOS * sway * _WindAmplitude * weight;
            positionOS.y -= abs(sway) * _WindAmplitude * weight * 0.25;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SWForwardVertex
            #pragma fragment SWForwardFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:SWSetupScatter

            // The lamp always has the softest shadows, and where no occlusion is drawn URP gives it no weight. As keywords
            // the two would have the browser make this shader twice over, half a second each time.
            #define _SHADOWS_SOFT_HIGH 1
            #define _SCREEN_SPACE_OCCLUSION 1
            #include "Include/SWLitPasses.hlsl"

            void SWSurface(Varyings input, inout SWSurfaceOutput o)
            {
                float3 p = input.positionWS;
                float seed = input.instanceParams.x;
                float3 tint = input.instanceColor.a > 0.0 ? input.instanceColor.rgb : float3(1, 1, 1);
                float wet = saturate(_SW_Moisture * _MoistureResponse);
                int pattern = (int)_Pattern;
                // Fade sub-pixel detail so distant surfaces stay calm instead of shimmering.
                float footprint = length(fwidth(p)) * _GrainScale;
                float microDetail = saturate(1.5 - footprint * 42.0);
                // A cut fruit: uv is the cut face, centre to rim. _Contrast is the number of seed chambers: five in an
                // apple, three in a banana.
                float2 cut = input.uv * 2.0 - 1.0;
                float r = length(cut);
                float angle = atan2(cut.y, cut.x);
                float lobes = max(_Contrast, 1.0);
                float apple = step(4.0, lobes);

                // Each pattern is made of a coarse noise, a second one and, some, a fine third. What differs is where they
                // are read, so the noise itself is here once: a browser takes its time over every copy of it.
                float3 coarseAt = p * _NoiseScale + seed;
                float3 secondAt = p;
                float3 fineAt = p * _NoiseScale * 0.5 + 9.1;
                int octaves = 4;
                float bend = 0.0;
                // Wood and the caps of mushrooms are drawn round their own axis: uv.x is the way round it.
                float turn = input.uv.x * 6.2831853;
                float2 spoke = float2(cos(turn), sin(turn));
                // A loose thing carries its pattern with it, in its own millimetres whatever size it was scattered at.
                float3 own = input.positionOS * (input.instanceParams.y > 0.0 ? input.instanceParams.y : 1.0);
                if (pattern == 0)
                {
                    coarseAt = p * _NoiseScale + seed * 13.1;
                    secondAt = p * _GrainScale * 0.41 + 3.3;
                    fineAt = p * _GrainScale * 9.0 + 5.0;
                }
                else if (pattern == 1)
                {
                    // Mottling in millimetres of leaf, so it has the same grain on a long blade as on a round leaflet.
                    coarseAt = input.positionOS * 0.32 + seed * 17.0;
                    secondAt = float3(input.positionOS.y * 0.2, seed * 31.0, 0.5);
                    octaves = 3;
                }
                else if (pattern == 2)
                {
                    // uv.y is the millimetres along the wood and vertex green its radius there, so the fibres are long
                    // along it and fine across, whichever way the piece lies.
                    float3 trunk = float3(spoke * input.color.g, input.uv.y);
                    // The fibres do not run dead straight: they sway, as round knots that are long gone.
                    float sway = SWValueNoise(trunk * float3(0.5, 0.5, 0.16) + seed * 3.0 + 11.0) - 0.5;
                    coarseAt = trunk * float3(_GrainScale, _GrainScale, _GrainScale * 0.2) + float3(spoke * sway * 1.6, seed * 7.0);
                    secondAt = trunk * float3(0.7, 0.7, 0.35) + 11.0;
                    // Lenticels lie across the wood: wide round it, short along it.
                    fineAt = trunk * float3(0.9, 0.9, 3.4) + seed * 2.0;
                }
                else if (pattern == 3)
                {
                    coarseAt = own * _NoiseScale + seed;
                    secondAt = float3(angle * lerp(16.0, 9.0, apple), r * 3.0, seed);
                    fineAt = own * _NoiseScale * 0.5 + 9.1;
                }
                else if (pattern == 5)
                {
                    coarseAt = own * _NoiseScale + seed * 13.1;
                    secondAt = own * _NoiseScale * 0.6 + seed * 5.3 + 3.3;
                    fineAt = own * _GrainScale * 2.0 + 5.0;
                    // A vein wanders with the clouds of the stone it runs through.
                    bend = 0.5;
                }
                else if (pattern == 6)
                {
                    // uv.y is the way from the middle of the cap to its margin.
                    coarseAt = float3(spoke * input.uv.y * 2.4, input.color.b * 3.0 + 1.7);
                    secondAt = float3(spoke * 9.0, input.uv.y * 1.3);
                    octaves = 3;
                }
                else
                {
                    coarseAt = own * _NoiseScale + seed;
                    octaves = 3;
                }

                float coarseReach = length(fwidth(coarseAt));
                float coarse = SWFbmFiltered(coarseAt, octaves, coarseReach);
                float second = SWValueNoise(secondAt + (coarse - 0.5) * bend);
                float micro = 0.5;
                // Taken here, where every pixel comes by: a slope across pixels cannot be asked for inside a branch that only
                // some of them take.
                float fineReach = length(fwidth(fineAt));
                [branch] if (pattern == 2 || pattern == 3 || pattern == 5 || (pattern == 0 && microDetail > 0.0)) micro = SWFbmFiltered(fineAt, 3, fineReach);
                // Height of the surface, mm: its slope turns the normal.
                float relief;

                if (pattern == 0)
                {
                    float detail = saturate(1.6 - footprint * 2.2);
                    float n = coarse;
                    // Crumbs of uneven size and outline: the cell lattice is bent by noise, and each crumb is rough.
                    // Each grain size is worked out only where the lens is close enough to tell it: elsewhere it counts
                    // for nothing in the sum below.
                    float crumb = 0.5;
                    [branch] if (detail > 0.0)
                    {
                        // The fine grain bends the lattice too: a crumb has a ragged outline, not the straight sides of a cell.
                        float3 bent = p * _GrainScale + (SWFbm(p * _GrainScale * 0.6 + 3.7, 3) - 0.5) * 1.4 + (micro - 0.5) * 0.45 * microDetail;
                        crumb = 1.0 - smoothstep(0.1, 0.85, SWCells(bent + seed * 7.3));
                    }

                    float fineDetail = saturate(1.6 - footprint * 8.0);
                    float fine = 0.5;
                    [branch] if (fineDetail > 0.0) fine = 1.0 - smoothstep(0.1, 0.8, SWCells(p * _GrainScale * 3.1 + 11.0 + (micro - 0.5) * 0.6 * microDetail));
                    float grains = lerp(0.5, crumb, detail) * 0.46 + lerp(0.5, fine, fineDetail) * 0.26 + lerp(0.5, micro, microDetail) * 0.28;
                    float height = n * 0.45 + grains * 0.55;
                    float blend = saturate((n - 0.5) * _Contrast + 0.5);
                    float3 col = lerp(_BaseColor.rgb, _SecondColor.rgb, blend);
                    if (_Shore > 0.0)
                    {
                        // Soil runs out into sand at the water's edge, in tongues as uneven as the ground is.
                        float shore = saturate((input.color.g * 1.5 - 0.25 + (n - 0.5) * 1.1 + (SWValueNoise(p * 0.45) - 0.5) * 0.5) * 1.6);
                        col = lerp(col, lerp(_ShoreBase.rgb, _ShoreSecond.rgb, blend), shore * _Shore);
                        wet *= 1.0 - 0.45 * shore;
                    }
                    col = lerp(col, _ThirdColor.rgb, smoothstep(0.8, 0.97, second) * 0.55 * detail);
                    // It is dark between the crumbs, and no two grains are of one shade: of what is rough, not of a table top.
                    float rough = saturate(_BumpStrength * 2.0);
                    col *= lerp(1.0, 0.6 + 0.4 * smoothstep(0.0, 0.4, crumb), detail * rough) * lerp(1.0, 0.78 + 0.44 * micro, microDetail * rough);
                    col *= tint * lerp(1.0, 0.55, wet);
                    o.albedo = col;
                    // Wet soil glistens in its hollows, where water sits, not on the crumb tops.
                    o.smoothness = lerp(_Smoothness, 0.6, wet * 0.85 * (1.0 - 0.55 * saturate(grains * 1.4 - 0.2)));
                    relief = height * 0.35;
                    o.occlusion = lerp(0.55, 1.0, saturate(grains * 1.3));
                }
                else if (pattern == 1)
                {
                    float2 uv = input.uv;
                    float across = abs(uv.x - 0.5) * 2.0;
                    // Veins are never drawn thinner than a pixel; where they would be, they fade out instead of breaking up.
                    float2 pixel = fwidth(uv);
                    float veinFade = saturate(1.4 - length(pixel) * 22.0);
                    float mottle = coarse;
                    float veins;
                    float3 col;
                    if (_Contrast < 0.5)
                    {
                        // Grasses: fine parallel veins that wander a little along the blade, and a midrib.
                        float wander = (second - 0.5) * 0.45;
                        float ridge = abs(frac(uv.x * 7.0 + wander) - 0.5) * 2.0;
                        // The veins are hairlines, barely darker than the blade: seen as texture, not as stripes.
                        float fine = (1.0 - smoothstep(0.0, 0.2 + pixel.x * 20.0, ridge)) * saturate(1.3 - pixel.x * 26.0);
                        float midrib = 1.0 - smoothstep(0.0, 0.1 + pixel.x * 3.0, across);
                        veins = midrib * 0.25 * saturate(1.5 - pixel.x * 8.0);
                        col = lerp(_BaseColor.rgb, _SecondColor.rgb, smoothstep(0.0, 1.0, saturate(uv.y + (mottle - 0.5) * 0.4)));
                        col *= 1.0 - fine * 0.045;
                        col = lerp(col, _ThirdColor.rgb, midrib * 0.22);
                        col *= 1.0 + smoothstep(0.6, 1.0, across) * 0.15;
                    }
                    else
                    {
                        // Broad leaves: a midrib with side veins branching toward the margin.
                        float midrib = 1.0 - smoothstep(0.015, 0.06 + pixel.x * 3.0, across);
                        // Side veins curve toward the tip as they near the margin.
                        float bow = uv.y * 8.0 - across * 1.1 - across * across * 0.35;
                        float soft = pixel.y * 9.0 + pixel.x * 4.0;
                        float lateral = 1.0 - smoothstep(0.02, 0.1 + soft, abs(frac(bow) - 0.5) * 2.0);
                        veins = saturate(midrib + lateral * 0.5 * (1.0 - across * across)) * veinFade;
                        col = lerp(_BaseColor.rgb, _SecondColor.rgb, saturate(uv.y * 0.9 + (mottle - 0.5) * 0.5));
                        col = lerp(col, _ThirdColor.rgb, veins * 0.45);
                    }

                    col = lerp(col, col * float3(0.75, 0.62, 0.35), _Decay * smoothstep(0.35, 0.65, mottle));
                    o.albedo = col * tint;
                    o.smoothness = _Smoothness;
                    relief = veins * 0.16 + mottle * 0.12;
                    o.translucency = _Translucency;
                }
                else if (pattern == 2)
                {
                    // Vertex blue is 0 on the bark, 1 at the rim of a broken end and 2 at its pith.
                    float broken = saturate(input.color.b);
                    float pith = saturate(input.color.b - 1.0);
                    // Ridges, and between them furrows that part and meet again as they run along the wood.
                    // A furrow is never drawn thinner than a couple of pixels: where it would be, it is wider and shallower,
                    // and the slope of the bark does not break up into a comb.
                    float ridge = abs(coarse - 0.5) * 2.0;
                    float width = max(0.16, coarseReach * 6.0);
                    float furrow = (1.0 - smoothstep(0.0, width, ridge)) * (0.16 / width);
                    // The dark line is the crack itself; the bark sinks toward it from further off, a slope gentle enough
                    // to be lit without breaking up.
                    float dip = 1.0 - smoothstep(0.0, width * 3.5, ridge);
                    float3 bark = lerp(_BaseColor.rgb, _SecondColor.rgb, smoothstep(0.25, 0.75, coarse) * 0.55);
                    bark = lerp(bark, _ThirdColor.rgb, furrow * lerp(0.3, 0.85, _Decay));
                    // Old bark in the damp: pale lenticels across it, crusts of lichen on its ridges, a green film where it
                    // stays wet. A mushroom's stem has the fibres alone.
                    float lenticel = smoothstep(0.64, 0.7, micro) * (1.0 - furrow) * _Decay;
                    bark = lerp(bark, _BaseColor.rgb * 1.45, lenticel * 0.5);
                    float crust = smoothstep(0.74, 0.83, second + (coarse - 0.5) * 0.3) * (1.0 - furrow) * _Decay;
                    bark = lerp(bark, float3(0.50, 0.55, 0.45) * (0.8 + 0.4 * coarse), crust * 0.34);
                    bark = lerp(bark, bark * float3(0.72, 0.98, 0.6), smoothstep(0.42, 0.2, second) * 0.5 * wet * _Decay);
                    // A broken end: rings of pale wood round the pith, splintered, with the bark a dark rim.
                    float rings = 0.5 + 0.5 * sin(input.color.g * 14.0 + (coarse - 0.5) * 5.0);
                    float3 wood = lerp(float3(0.74, 0.60, 0.40), float3(0.55, 0.40, 0.25), rings * 0.22 + pith * 0.35 + (coarse - 0.5) * 0.5);
                    wood = lerp(wood, _ThirdColor.rgb, saturate(smoothstep(0.14, 0.0, pith) * 0.85 + furrow * 0.3));
                    o.albedo = lerp(bark, wood, broken) * tint * lerp(1.0, 0.7, wet);
                    o.smoothness = lerp(_Smoothness, 0.4, wet * (1.0 - broken));
                    relief = lerp(coarse * 0.12 - dip * 0.07 + (lenticel + crust) * 0.02, rings * 0.03 + coarse * 0.2, broken);
                    o.occlusion = 1.0 - 0.4 * furrow * (1.0 - broken);
                }
                else if (pattern == 3)
                {
                    float sector = (frac(angle / 6.2831853 * lobes) - 0.5) * 6.2831853 / lobes;
                    float pulp = coarse;
                    // Fibres run from the core to the skin.
                    float fibre = second * smoothstep(0.1, 0.5, r);
                    float2 chamber = float2(cos(sector), sin(sector)) * r;
                    float2 seedAt = (chamber - float2(lerp(0.2, 0.2, apple), 0.0)) / float2(lerp(0.05, 0.1, apple), lerp(0.022, 0.045, apple));
                    float pip = 1.0 - smoothstep(0.75, 1.0, length(seedAt));
                    float core = (1.0 - smoothstep(0.0, 0.05, abs(r - (0.2 + 0.12 * cos(sector * 2.0 * apple + 0.0))) - 0.015)) * apple;
                    float strands = (1.0 - smoothstep(0.015, 0.05, length(chamber - float2(0.55, 0.0)))) * apple;
                    // A cut face browns from the rim and from the bruises inward, more the longer it has lain.
                    float brown = saturate(smoothstep(0.72, 1.0, r) * 0.5 + smoothstep(0.52, 0.72, micro)) * _Decay;
                    float3 col = lerp(_BaseColor.rgb, _SecondColor.rgb, pulp * 0.5 + fibre * 0.5);
                    col = lerp(col, col * float3(0.86, 0.80, 0.55), core * 0.6 + strands * 0.5);
                    col = lerp(col, _ThirdColor.rgb, brown);
                    col = lerp(col, float3(0.11, 0.055, 0.025), pip * lerp(0.75, 1.0, apple));
                    o.albedo = col * tint;
                    o.smoothness = lerp(_Smoothness, 0.3, brown);
                    relief = pulp * 0.12 + fibre * 0.08 + pip * 0.25 - core * 0.1;
                    o.translucency = _Translucency * (1.0 - brown);
                }
                else if (pattern == 5)
                {
                    // Stone worn smooth by water, the skin of a fruit, a crystal: clouded and flecked, with hardly any relief.
                    float detail = saturate(1.6 - length(fwidth(own)) * _GrainScale * 2.2);
                    float3 col = lerp(_BaseColor.rgb, _SecondColor.rgb, saturate((coarse - 0.5) * _Contrast + 0.5));
                    // Flecks: grains of another mineral, the pores of a skin.
                    float fleck = 0.0;
                    [branch] if (detail > 0.0) fleck = (1.0 - smoothstep(0.1, 0.26, SWCells(own * _GrainScale + seed * 7.3))) * detail;
                    col = lerp(col, coarse > 0.5 ? _ThirdColor.rgb : col * 0.6, fleck * 0.32);
                    // A vein of quartz through a stone here and there, never thinner than a pixel.
                    float veined = input.instanceParams.y > 0.0 ? step(0.7, frac(seed * 7.13)) : 1.0;
                    float vein = (1.0 - smoothstep(0.0, 0.02 + length(fwidth(secondAt)) * 1.5, abs(second - 0.5))) * _Decay * veined;
                    col = lerp(col, _ThirdColor.rgb, vein * 0.6);
                    col *= 0.88 + 0.24 * micro;
                    o.albedo = col * tint * lerp(1.0, 0.72, wet);
                    o.smoothness = lerp(_Smoothness, 0.5, wet);
                    relief = (micro - 0.5) * 0.03 + (coarse - 0.5) * 0.1 + vein * 0.02;
                    o.translucency = _Translucency;
                }
                else if (pattern == 6)
                {
                    // The cap of a mushroom: vertex blue marks its underside, where the gills hang.
                    float below = saturate(input.color.b);
                    float outward = input.uv.y;
                    // Above: darkest at the boss, paler and finely streaked toward the margin.
                    float streak = (second - 0.5) * smoothstep(0.35, 0.95, outward);
                    float3 top = lerp(_SecondColor.rgb, _BaseColor.rgb, smoothstep(0.02, 0.55, outward + (coarse - 0.5) * 0.5));
                    top = lerp(top, _ThirdColor.rgb, smoothstep(0.72, 1.0, outward) * 0.45);
                    top *= 1.0 + streak * 0.5;
                    // Below: the gills, thin blades side by side from the stem to the margin. Too far off to be told apart
                    // they are one even shade.
                    float across = input.uv.x * 44.0;
                    float gill = abs(frac(across + (coarse - 0.5) * 0.25) - 0.5) * 2.0;
                    float blade = lerp(0.55, smoothstep(0.1, 0.8, gill), saturate(1.5 - fwidth(across) * 1.2));
                    float3 gills = _ThirdColor.rgb * lerp(0.42, 0.95, blade);
                    o.albedo = lerp(top, gills, below) * tint * lerp(1.0, 0.8, wet * (1.0 - below));
                    o.smoothness = lerp(lerp(_Smoothness, 0.6, wet), 0.12, below);
                    relief = lerp(coarse * 0.06 + streak * 0.05, blade * 0.22, below);
                    o.translucency = _Translucency;
                }
                else
                {
                    float blobs = coarse;
                    float3 col = lerp(_BaseColor.rgb, _SecondColor.rgb, blobs);
                    o.albedo = col * tint;
                    o.smoothness = _Smoothness;
                    relief = blobs;
                    o.translucency = _Translucency;
                }

                o.normalWS = SWBumpNormal(p, o.normalWS, relief, _BumpStrength);

                float under = SWUnderwater(p);
                if (under > 0.0)
                {
                    float depth = saturate((_SW_WaterLevel - p.y) / 25.0);
                    o.albedo = lerp(o.albedo, o.albedo * float3(0.55, 0.85, 0.82), depth);
                    o.emission += o.albedo * SWCaustics(p) * _SW_Caustics * (1.0 - depth * 0.6);
                    o.smoothness = max(o.smoothness, 0.55);
                }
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
            #pragma target 4.5
            #pragma vertex SWShadowVertex
            #pragma fragment SWShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:SWSetupScatter
            #include "Include/SWLitPasses.hlsl"
            void SWSurface(Varyings input, inout SWSurfaceOutput o) {}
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
            #pragma target 4.5
            #pragma vertex SWForwardVertex
            #pragma fragment SWDepthFragment
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:SWSetupScatter
            #include "Include/SWLitPasses.hlsl"
            void SWSurface(Varyings input, inout SWSurfaceOutput o) {}
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SWForwardVertex
            #pragma fragment SWDepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma instancing_options procedural:SWSetupScatter
            #include "Include/SWLitPasses.hlsl"
            void SWSurface(Varyings input, inout SWSurfaceOutput o) {}
            ENDHLSL
        }
    }
}
