#ifndef SW_PARTS_INCLUDED
#define SW_PARTS_INCLUDED

// A body of many stiff parts, such as the six legs of the fly, drawn as one mesh. Each vertex lies in the frame of its
// part, whose number is the blue of the vertex colour in 255ths, and _Parts holds where every part is in the frame of
// the whole, as the three rows of a matrix. A mesh that is not made this way has _InParts at zero.
#define SW_MOST_PARTS 24

float4 _Parts[SW_MOST_PARTS * 3];

void SWPlacePart(inout float3 position, inout float3 normal, float4 color)
{
    if (_InParts <= 0.0) return;
    uint row = (uint)(color.b * 255.0 + 0.5) * 3u;
    float3x4 place = float3x4(_Parts[row], _Parts[row + 1u], _Parts[row + 2u]);
    position = mul(place, float4(position, 1.0));
    normal = mul((float3x3)place, normal);
}

#endif
