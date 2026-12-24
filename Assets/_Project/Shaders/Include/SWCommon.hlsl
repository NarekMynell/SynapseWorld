#ifndef SW_COMMON_INCLUDED
#define SW_COMMON_INCLUDED

// Globals written once per frame by the habitat (world units are millimetres).
float4 _SW_Wind;          // xyz direction, w strength 0..1
float _SW_Moisture;       // substrate wetness 0..1
float _SW_WaterLevel;     // world Y of the pool surface
float4 _SW_PoolBounds;    // xMin, zMin, xMax, zMax of the pool
float _SW_Caustics;       // caustic intensity under water
float _SW_XRay;           // 0..1: world fades while the nervous-system view is on
#define SW_BODY_POINTS 13
float4 _SW_Subject;       // xyz the pinned animal, w the radius round it within which all of it lies (0: off)
float4 _SW_Body[SW_BODY_POINTS]; // xyz its body from one end to the other
float4 _SW_BodySize;      // x radius of the body itself, y how far the animal reaches from there with its legs or tail
float4 _SW_NearFade;      // x, y: distances from the lens between which a surface dissolves as it comes closer
float4 _SW_Beam;          // xyz a point the experimenter's light beam goes through, w one over its radius squared
float4 _SW_BeamColour;    // in the units of the lamp's colour; black while there is no beam

// Light of the experimenter's beam at a place. It runs parallel to the lamp's, so what shades a place from the lamp
// shades it from the beam as well.
float3 SWBeam(float3 positionWS, float3 toLamp)
{
    float3 aside = cross(positionWS - _SW_Beam.xyz, toLamp);
    return _SW_BeamColour.rgb * smoothstep(0.0, 0.5, 1.0 - dot(aside, aside) * _SW_Beam.w);
}

float SWDither(float4 positionCS)
{
    return frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715))));
}

// What comes right up to the lens is gone before it can fill the picture or be cut open by it. An animal goes with the
// grain it stands on instead of staying behind in the air, but never the one that is watched.
void SWNearFade(float3 positionWS, float4 positionCS, bool animal)
{
    float3 toSubject = positionWS - _SW_Subject.xyz;
    if (animal && dot(toSubject, toSubject) < _SW_Subject.w * _SW_Subject.w) return;
    float range = distance(positionWS, _WorldSpaceCameraPos);
    clip(smoothstep(_SW_NearFade.x, max(_SW_NearFade.y, _SW_NearFade.x + 1e-4), range) - SWDither(positionCS) * 0.99 - 0.005);
}

// Whatever stands between the camera and the pinned animal dissolves where it hides the animal, so a leaf, a frond
// or a bank never covers the animal being watched. The hole follows the body as it lies: it opens only where the line
// of sight goes on into the animal, and only a thin rim of it is dithered, since a wide band of partial dither reads as
// a screen-door pattern. A dither rather than a fade, so it costs no blending.
void SWCutaway(float3 positionWS, float3 normalWS, float4 positionCS, bool ground)
{
    SWNearFade(positionWS, positionCS, false);
    if (_SW_Subject.w <= 0.0) return;
    // The soil an animal stands on is never cut, or the hole would open onto the void beneath it: only where it rises
    // well above the animal, as a bank does. Anything else that could bear it opens no wider than the body itself.
    bool bears = normalWS.y > 0.5 && positionWS.y < _SW_Subject.y;
    if (ground && positionWS.y < _SW_Subject.y + _SW_Subject.w * 0.5) return;
    float3 toFragment = positionWS - _WorldSpaceCameraPos;
    float reach = max(length(toFragment), 1e-5);
    float3 look = toFragment / reach;
    // Most of the picture is nowhere near the animal, or lies behind it.
    float3 toSubject = _SW_Subject.xyz - _WorldSpaceCameraPos;
    float abreast = dot(toSubject, look);
    float3 past = toSubject - look * abreast;
    if (reach > abreast + _SW_Subject.w || dot(past, past) > _SW_Subject.w * _SW_Subject.w) return;

    float hides = 0.0;
    [loop] for (int i = 1; i < SW_BODY_POINTS; i++)
    {
        // The point of this stretch of the body that the line of sight passes closest to.
        float3 from = _SW_Body[i - 1].xyz - _WorldSpaceCameraPos;
        float3 stretch = _SW_Body[i].xyz - _SW_Body[i - 1].xyz;
        float turn = dot(look, stretch);
        float t = saturate((turn * dot(look, from) - dot(stretch, from)) / max(dot(stretch, stretch) - turn * turn, 1e-8));
        float3 nearest = from + stretch * t;
        float depth = dot(nearest, look);
        // A little wider than the animal, by some pixels at any distance, so that its edge is seen.
        float edge = bears ? _SW_BodySize.x * 0.9 : _SW_BodySize.y * 1.15 + depth * 0.004;
        float inside = 1.0 - smoothstep(edge * 0.8, edge, length(nearest - look * depth));
        // Up to its own body: a blade it stands among is looked through as well.
        hides = max(hides, inside * saturate((depth - reach) / (_SW_BodySize.x * 0.5) - 1.0));
    }

    clip(SWDither(positionCS) - hides * 0.999);
}

// A pixel that is not a number is one pixel until bloom and the lens blur spread it over the whole picture. The test
// reads the bits, because a compiler may assume that a comparison never meets such a value. Highlights are capped as
// well: past this they are white on any screen and only feed the bloom.
float3 SWFinite(float3 colour)
{
    bool broken = any((asuint(colour) & 0x7F800000u) == 0x7F800000u);
    return broken ? float3(0.0, 0.0, 0.0) : clamp(colour, 0.0, 24.0);
}

// Unit vector, or the given one when the vector has no length (a surface seen exactly edge-on has no slope on screen).
float3 SWNormalizeOr(float3 v, float3 fallback)
{
    float lengthSquared = dot(v, v);
    bool usable = lengthSquared > 1e-30 && (asuint(lengthSquared) & 0x7F800000u) != 0x7F800000u;
    return usable ? v * rsqrt(lengthSquared) : fallback;
}

// A value between 0 and 1 for each of several points, from their coordinates folded by SW_FOLD (Hoskins, "Hash without
// Sine"). Points of a lattice share most of their coordinates, so those are folded once.
// The factor is a whole number of 4096ths, so the product is exact as far as a surface reaches. A compiler is free to work
// out (n + 1) * k as n * k + k, and any rounding would give one point two values, one from either side: a crack in the relief.
#define SW_FOLD(v) frac((v) * (421.0 / 4096.0))

float4 SWHash(float4 x, float4 y, float z)
{
    float4 mixed = x * (z * 2.0 + 31.32) + y * (y + 31.32) + z * 31.32;
    return frac((x + y + mixed * 2.0) * (z + mixed));
}

float3 SWHash(float3 x, float y, float z)
{
    float3 mixed = x * (z * 2.0 + 31.32) + (y * (y + 31.32) + z * 31.32);
    return frac((x + y + mixed * 2.0) * (z + mixed));
}

float SWValueNoise(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    float3 u = f * f * (3.0 - 2.0 * f);
    float4 x = SW_FOLD(i.x + float4(0, 1, 0, 1));
    float4 y = SW_FOLD(i.y + float4(0, 0, 1, 1));
    float2 z = SW_FOLD(i.z + float2(0, 1));
    float4 corners = lerp(SWHash(x, y, z.x), SWHash(x, y, z.y), u.z);
    float2 edge = lerp(corners.xy, corners.zw, u.y);
    return lerp(edge.x, edge.y, u.x);
}

float SWFbm(float3 p, int octaves)
{
    float sum = 0.0;
    float amplitude = 0.5;
    [loop] for (int o = 0; o < octaves; o++)
    {
        sum += amplitude * SWValueNoise(p);
        p = p * 2.03 + 17.17;
        amplitude *= 0.5;
    }
    return sum;
}

// The same, with each octave left out as it comes to change within a pixel: what cannot be drawn is not summed, and a
// surface seen from afar or along itself stays calm instead of glittering. The reach is how far the place moves from
// one pixel to the next.
float SWFbmFiltered(float3 p, int octaves, float reach)
{
    float sum = 0.0;
    float amplitude = 0.5;
    [loop] for (int o = 0; o < octaves; o++)
    {
        float keep = saturate(1.6 - reach * 4.0);
        sum += amplitude * lerp(0.5, SWValueNoise(p), keep);
        p = p * 2.03 + 17.17;
        amplitude *= 0.5;
        reach *= 2.03;
    }
    return sum;
}

// Cellular distance (F1) for grains and facets: how far the nearest point is when each cell of a lattice holds one.
// Three cells in a row are worked out together, and the nine rows around are a loop: written out they were most of the
// code of every surface, and a browser took a second over each pipeline made of it.
float SWCells(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    const float3 apart = float3(0.0, 57.0, 113.0);
    const float3 row = float3(-1.0, 0.0, 1.0);
    float3 forX = SW_FOLD(i.x + row + apart.x);
    float3 forY = SW_FOLD(i.x + row + apart.y);
    float3 forZ = SW_FOLD(i.x + row + apart.z);
    float best = 8.0;
    float2 g = -1.0;
    [loop] for (int n = 0; n < 9; n++)
    {
        float3 y = SW_FOLD(i.y + g.x + apart);
        float3 z = SW_FOLD(i.z + g.y + apart);
        float3 dx = row - f.x + SWHash(forX, y.x, z.x);
        float3 dy = g.x - f.y + SWHash(forY, y.y, z.y);
        float3 dz = g.y - f.z + SWHash(forZ, y.z, z.z);
        float3 d = dx * dx + dy * dy + dz * dz;
        best = min(best, min(d.x, min(d.y, d.z)));
        g = g.x > 0.5 ? float2(-1.0, g.y + 1.0) : float2(g.x + 1.0, g.y);
    }
    return sqrt(best);
}

// Bump from a scalar height field using screen-space derivatives (surface gradient, Mikkelsen 2010).
float3 SWBumpNormal(float3 positionWS, float3 normalWS, float height, float strength)
{
    // Fine derivatives: the coarse ones are the same for four pixels at a time and break thin relief into dashes.
    float3 dpdx = ddx_fine(positionWS);
    float3 dpdy = ddy_fine(positionWS);
    float dhdx = ddx_fine(height);
    float dhdy = ddy_fine(height);
    float3 r1 = cross(dpdy, normalWS);
    float3 r2 = cross(normalWS, dpdx);
    float det = dot(dpdx, r1);
    float3 gradient = sign(det) * (dhdx * r1 + dhdy * r2);
    return SWNormalizeOr(abs(det) * normalWS - gradient * strength, normalWS);
}

// Moving light caustics on submerged surfaces.
float SWCaustics(float3 positionWS)
{
    float3 at = float3(positionWS.xz * 0.35, _Time.y * 0.6);
    float nearest = 8.0;
    [loop] for (int layer = 0; layer < 2; layer++)
    {
        nearest = min(nearest, SWCells(at));
        at = float3(at.xy * 1.37 + 3.1, at.z * 1.2 + 5.0);
    }
    return pow(saturate(1.0 - nearest * 1.6), 3.0);
}

float SWUnderwater(float3 positionWS)
{
    float inPool = step(_SW_PoolBounds.x, positionWS.x) * step(positionWS.x, _SW_PoolBounds.z)
                 * step(_SW_PoolBounds.y, positionWS.z) * step(positionWS.z, _SW_PoolBounds.w);
    return inPool * step(positionWS.y, _SW_WaterLevel) * step(0.0, positionWS.y);
}

#endif
