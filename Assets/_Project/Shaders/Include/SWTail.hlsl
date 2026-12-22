#ifndef SW_TAIL_INCLUDED
#define SW_TAIL_INCLUDED

// The tail of the ascidian larva runs from the root along -Z and bends from side to side in a wave that grows toward its
// tip. _Tail holds the amplitude of the beat, its phase and the steady lean to one side, in radians, and the length of
// the tail in mm; a length of zero is a body without one.
#define SW_TAIL_WAVE 4.71238898

// The direction of the tail at a share of its length: the curvature (lean + beat * sin(phase - wave * s)) * (0.35 + 1.3 s)
// added up from the root.
float SWTailTurn(float s)
{
    float at = _Tail.y - SW_TAIL_WAVE * s;
    float beat = (0.35 * (cos(at) - cos(_Tail.y)) + 1.3 * (s * cos(at) + (sin(at) - sin(_Tail.y)) / SW_TAIL_WAVE)) / SW_TAIL_WAVE;
    return _Tail.z * s * (0.35 + 0.65 * s) + _Tail.x * beat;
}

void SWBendTail(inout float3 position, inout float3 normal)
{
    if (_Tail.w <= 0.0 || position.z >= 0.0) return;
    float along = -position.z / _Tail.w;
    float s = min(along, 1.0);
    // Where the middle line has got to by then: its direction added up in four places (Gauss-Legendre).
    float4 turns = float4(SWTailTurn(0.0694318442 * s), SWTailTurn(0.3300094782 * s), SWTailTurn(0.6699905218 * s), SWTailTurn(0.9305681558 * s));
    float4 weights = float4(0.1739274226, 0.3260725774, 0.3260725774, 0.1739274226);
    float sine, cosine;
    sincos(SWTailTurn(s), sine, cosine);
    float2 middle = (s * float2(dot(sin(turns), weights), -dot(cos(turns), weights)) + (along - s) * float2(sine, -cosine)) * _Tail.w;
    position = float3(middle.x + cosine * position.x, position.y, middle.y + sine * position.x);
    normal = float3(cosine * normal.x - sine * normal.z, normal.y, sine * normal.x + cosine * normal.z);
}

#endif
