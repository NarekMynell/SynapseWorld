#ifndef SW_COMMON_INCLUDED
#define SW_COMMON_INCLUDED

// Globals written once per frame by the habitat (world units are millimetres).
float4 _SW_Wind;          // xyz direction, w strength 0..1
float _SW_Moisture;       // substrate wetness 0..1
float _SW_WaterLevel;     // world Y of the pool surface
float4 _SW_PoolBounds;    // xMin, zMin, xMax, zMax of the pool
float _SW_Caustics;       // caustic intensity under water
float _SW_XRay;           // 0..1: world fades while the nervous-system view is on
float4 _SW_Subject;       // xyz the pinned animal, w the radius kept clear of foliage in front of it (0: off)

// Whatever stands between the camera and the pinned animal dissolves in a narrow sight line round it, so a leaf, a
// frond or a bank never hides the animal being watched. A dither rather than a fade, so it costs no blending.
void SWCutaway(float3 positionWS, float3 normalWS, float4 positionCS)
{
    if (_SW_Subject.w <= 0.0) return;
    // The ground an animal walks on is never cut: only what rises above the animal, or stands to the side of it.
    if (normalWS.y > 0.5 && positionWS.y < _SW_Subject.y + _SW_Subject.w * 0.5) return;
    float3 toSubject = _SW_Subject.xyz - _WorldSpaceCameraPos;
    float range = length(toSubject);
    float3 dir = toSubject / max(range, 1e-4);
    float3 toFragment = positionWS - _WorldSpaceCameraPos;
    float along = dot(toFragment, dir);
    float r = _SW_Subject.w;
    float inFront = saturate((range - r * 1.5 - along) / (r * 0.5)) * step(0.0, along);
    float across = length(toFragment - dir * along);
    float inside = 1.0 - smoothstep(r * 0.7, r * 1.6, across);
    float dither = frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715))));
    clip(dither - inFront * inside * 0.97);
}

float SWHash13(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}

float SWValueNoise(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    float3 u = f * f * (3.0 - 2.0 * f);
    float n000 = SWHash13(i);
    float n100 = SWHash13(i + float3(1, 0, 0));
    float n010 = SWHash13(i + float3(0, 1, 0));
    float n110 = SWHash13(i + float3(1, 1, 0));
    float n001 = SWHash13(i + float3(0, 0, 1));
    float n101 = SWHash13(i + float3(1, 0, 1));
    float n011 = SWHash13(i + float3(0, 1, 1));
    float n111 = SWHash13(i + float3(1, 1, 1));
    return lerp(lerp(lerp(n000, n100, u.x), lerp(n010, n110, u.x), u.y),
                lerp(lerp(n001, n101, u.x), lerp(n011, n111, u.x), u.y), u.z);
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

// Cellular distance (F1) for grains and facets.
float SWCells(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    float best = 8.0;
    [unroll] for (int z = -1; z <= 1; z++)
    [unroll] for (int y = -1; y <= 1; y++)
    [unroll] for (int x = -1; x <= 1; x++)
    {
        float3 g = float3(x, y, z);
        float3 o = float3(SWHash13(i + g), SWHash13(i + g + 7.1), SWHash13(i + g + 13.7));
        float3 d = g + o - f;
        best = min(best, dot(d, d));
    }
    return sqrt(best);
}

// Bump from a scalar height field using screen-space derivatives (surface gradient, Mikkelsen 2010).
float3 SWBumpNormal(float3 positionWS, float3 normalWS, float height, float strength)
{
    float3 dpdx = ddx(positionWS);
    float3 dpdy = ddy(positionWS);
    float dhdx = ddx(height);
    float dhdy = ddy(height);
    float3 r1 = cross(dpdy, normalWS);
    float3 r2 = cross(normalWS, dpdx);
    float det = dot(dpdx, r1);
    float3 gradient = sign(det) * (dhdx * r1 + dhdy * r2);
    return normalize(abs(det) * normalWS - gradient * strength);
}

// Moving light caustics on submerged surfaces.
float SWCaustics(float3 positionWS)
{
    float2 p = positionWS.xz * 0.35;
    float t = _Time.y * 0.6;
    float a = SWCells(float3(p, t));
    float b = SWCells(float3(p * 1.37 + 3.1, t * 1.2 + 5.0));
    return pow(saturate(1.0 - min(a, b) * 1.6), 3.0);
}

float SWUnderwater(float3 positionWS)
{
    float inPool = step(_SW_PoolBounds.x, positionWS.x) * step(positionWS.x, _SW_PoolBounds.z)
                 * step(_SW_PoolBounds.y, positionWS.z) * step(positionWS.z, _SW_PoolBounds.w);
    return inPool * step(positionWS.y, _SW_WaterLevel) * step(0.0, positionWS.y);
}

#endif
