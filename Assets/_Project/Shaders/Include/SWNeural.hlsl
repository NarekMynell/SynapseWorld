#ifndef SW_NEURAL_INCLUDED
#define SW_NEURAL_INCLUDED

// Nervous-system view. Cells are discs that face the camera and fibres are thin ribbons, both made in the vertex shader
// from the atlas of their connectome, which every animal of the kind shares. Activity is coloured like a genetically
// encoded calcium indicator, and of all that lies along a line of sight the brightest shows, as in the maximum intensity
// projection of a microscope's stack: a dense nerve cord keeps its colours, where added up it would be a white patch.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float _PointSize;
float _LineWidth;
float _Swelling;
float _RestLight;
float _Light;
float4x4 _BodyToWorld;
StructuredBuffer<float4> _Cells;       // xyz in the frame of the reconstruction, w class
StructuredBuffer<float4> _Segments;    // pairs of points: xyz, w owning cell
StructuredBuffer<float4> _Activity;    // per cell, z = activity
StructuredBuffer<float4> _Axis;        // a soft body from head to tail: xyz in the world, w radius
float4 _AxisFrame;                     // z of the head and length in the frame of the reconstruction, body radii per unit across, last node (0 in a rigid body)
float _ActivityScale;
int _ActivityOffset;
int _Every;                            // from afar only every so-many-th is drawn

// Half the width, in pixels, under which nothing is drawn, so that thin things neither break up nor flicker.
#define LEAST 0.6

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
    float3 rest = ClassColour(cls) * _RestLight * (1.0 - 0.8 * off);
    float3 lit = lerp(float3(0.10, 0.70, 0.25), float3(0.45, 1.60, 0.60), on);
    return lerp(rest, lit, on) * _Light;
}

// A soft animal lies on its side along its axis: what is across the body in the reconstruction is scaled to the radius
// it has there, so that no cell or fibre leaves the cuticle.
float3 InWorld(float3 p)
{
    if (_AxisFrame.w < 0.5) return mul(_BodyToWorld, float4(p, 1)).xyz;
    float along = saturate((p.z - _AxisFrame.x) / _AxisFrame.y) * _AxisFrame.w;
    uint node = min((uint)along, (uint)_AxisFrame.w - 1);
    float part = along - node;
    float4 here = _Axis[node];
    float4 next = _Axis[node + 1];
    float3 right = cross(float3(0, 1, 0), normalize(here.xyz - next.xyz));
    float lying = dot(right, right);
    right = lying > 1e-6 ? right / sqrt(lying) : float3(1, 0, 0);
    float2 across = p.yx * lerp(here.w, next.w, part) * _AxisFrame.z;
    return lerp(here.xyz, next.xyz, part) + right * across.x + float3(0, across.y, 0);
}

// Size of a pixel at a place, mm: one of those drawn, of which the screen can have more.
float PixelAt(float3 world)
{
    return abs(TransformWorldToView(world).z) * 2.0 / (abs(UNITY_MATRIX_P._m11) * _ScaledScreenParams.y);
}

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 local : TEXCOORD0;
    float3 colour : TEXCOORD1;
};

#endif
