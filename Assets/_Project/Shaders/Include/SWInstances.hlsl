#ifndef SW_INSTANCES_INCLUDED
#define SW_INSTANCES_INCLUDED

// Where an instance stands. Scattered things (grains, moss, pebbles) are drawn from a buffer that stays on the graphics
// card, and each carries its own matrices, tint and seed there; everything else has the matrices of its renderer.
// Included after the instancing buffer SWInstance.
#if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)

struct SWScatterInstance
{
    float4x4 toWorld;
    float4x4 toObject;
    float4 colour;
    float4 parameters;
};

StructuredBuffer<SWScatterInstance> _SWScatter;
static float4x4 sw_ToWorld;
static float4x4 sw_ToObject;

void SWSetupScatter()
{
    SWScatterInstance instance = _SWScatter[unity_InstanceID];
    sw_ToWorld = instance.toWorld;
    sw_ToObject = instance.toObject;
    _InstanceColor = instance.colour;
    _InstanceParams = instance.parameters;
}

float3 SWObjectToWorld(float3 positionOS)
{
    return mul(sw_ToWorld, float4(positionOS, 1.0)).xyz;
}

float3 SWObjectToWorldNormal(float3 normalOS)
{
    return SafeNormalize(mul(normalOS, (float3x3)sw_ToObject));
}

float3 SWWorldToObjectDirection(float3 directionWS)
{
    return mul((float3x3)sw_ToObject, directionWS);
}

#else

float3 SWObjectToWorld(float3 positionOS)
{
    return TransformObjectToWorld(positionOS);
}

float3 SWObjectToWorldNormal(float3 normalOS)
{
    return TransformObjectToWorldNormal(normalOS);
}

float3 SWWorldToObjectDirection(float3 directionWS)
{
    return mul((float3x3)GetWorldToObjectMatrix(), directionWS);
}

#endif

#endif
