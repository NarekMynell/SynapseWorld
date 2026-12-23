#ifndef SW_PARTS_INCLUDED
#define SW_PARTS_INCLUDED

// A body of many parts, such as the fly with its legs, drawn as one skin. The number of a vertex's part is the blue of its
// colour in 255ths, and _Parts holds how every part has moved from the posture the skin was modelled in, as the three rows
// of a matrix. Alpha is the vertex's share in its part; the rest belongs to the part before, so that soft skin stretches
// between the two. A mesh that is not made this way has _InParts at zero.
#define SW_MOST_PARTS 48

float4 _Parts[SW_MOST_PARTS * 3];

void SWPlacePart(inout float3 position, inout float3 normal, float4 color)
{
    if (_InParts <= 0.0) return;
    uint row = (uint)(color.b * 255.0 + 0.5) * 3u;
    float4 x = _Parts[row];
    float4 y = _Parts[row + 1u];
    float4 z = _Parts[row + 2u];
    if (color.a < 0.998 && row > 0u)
    {
        x = lerp(_Parts[row - 3u], x, color.a);
        y = lerp(_Parts[row - 2u], y, color.a);
        z = lerp(_Parts[row - 1u], z, color.a);
    }

    float4 p = float4(position, 1.0);
    position = float3(dot(x, p), dot(y, p), dot(z, p));
    normal = float3(dot(x.xyz, normal), dot(y.xyz, normal), dot(z.xyz, normal));
}

#endif
