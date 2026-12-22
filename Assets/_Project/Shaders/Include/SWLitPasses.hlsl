#ifndef SW_LIT_PASSES_INCLUDED
#define SW_LIT_PASSES_INCLUDED

// Shared vertex and fragment programs for the project's lit shaders. A shader defines, before including this file:
//   the UnityPerMaterial CBUFFER, an instancing buffer SWInstance with _InstanceColor and _InstanceParams (and includes
//   SWInstances.hlsl after it),
//   void SWDeform(inout float3 positionOS, inout float3 normalOS, float4 color, float4 instanceParams) and
//   void SWSurface(Varyings input, inout SWSurfaceOutput o).

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
#include "SWCommon.hlsl"

// A shader whose material can be the ground an animal walks on defines this as a test of its own properties.
#ifndef SW_IS_GROUND
    #define SW_IS_GROUND false
#endif

// Where the picture is left open for the animal being watched, and at the lens.
void SWClear(float3 positionWS, float3 normalWS, float4 positionCS)
{
    #if defined(SW_ORGANISM)
        // What an animal has laid goes with the grain it lies on.
        if (SW_IS_ANIMAL) SWNearFade(positionWS, positionCS, true);
        else SWCutaway(positionWS, normalWS, positionCS, false);
    #else
        SWCutaway(positionWS, normalWS, positionCS, SW_IS_GROUND);
    #endif
}

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
    float4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
    float2 uv : TEXCOORD2;
    float4 color : TEXCOORD3;
    float3 positionOS : TEXCOORD4;
    float4 instanceColor : TEXCOORD5;
    float4 instanceParams : TEXCOORD6;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct SWSurfaceOutput
{
    half3 albedo;
    half alpha;
    half smoothness;
    half metallic;
    half occlusion;
    half3 emission;
    float3 normalWS;
    half translucency;
};

void SWSurface(Varyings input, inout SWSurfaceOutput o);

Varyings SWBuildVaryings(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    float4 instanceColor = UNITY_ACCESS_INSTANCED_PROP(SWInstance, _InstanceColor);
    float4 instanceParams = UNITY_ACCESS_INSTANCED_PROP(SWInstance, _InstanceParams);
    float3 positionOS = input.positionOS.xyz;
    float3 normalOS = input.normalOS;
    SWDeform(positionOS, normalOS, input.color, instanceParams);

    output.positionWS = SWObjectToWorld(positionOS);
    output.normalWS = SWObjectToWorldNormal(normalOS);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    output.uv = input.uv;
    output.color = input.color;
    // At rest: what is drawn on a body goes with it when it bends.
    output.positionOS = input.positionOS.xyz;
    output.instanceColor = instanceColor;
    output.instanceParams = instanceParams;
    return output;
}

Varyings SWForwardVertex(Attributes input)
{
    return SWBuildVaryings(input);
}

// All the light there is: the room's, the lamp's with the experimenter's beam beside it, and what of these comes
// through a leaf or thin skin from behind.
half3 SWShade(InputData inputData, SurfaceData surface, half translucency)
{
    BRDFData brdf = InitializeBRDFData(surface, false, false);
    AmbientOcclusionFactor occlusion = CreateAmbientOcclusionFactor(inputData, surface, false);
    Light light = GetMainLight(inputData, inputData.shadowMask, occlusion, true, false);
    light.color += SWBeam(inputData.positionWS, light.direction) * occlusion.directAmbientOcclusion;

    half3 color = GlobalIllumination(brdf, CreateEmptyBRDFData(), 0.0, inputData.bakedGI, occlusion.indirectAmbientOcclusion, inputData.positionWS,
        inputData.normalWS, inputData.viewDirectionWS, inputData.normalizedScreenSpaceUV, false, true);
    color += LightingPhysicallyBased(brdf, light, inputData.normalWS, inputData.viewDirectionWS, true, false);
    color += surface.albedo * translucency * saturate(-dot(inputData.normalWS, light.direction)) * light.color * light.shadowAttenuation;
    return color + surface.emission;
}

half4 SWForwardFragment(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    SWClear(input.positionWS, input.normalWS, input.positionCS);
    float3 normalWS = SWNormalizeOr(input.normalWS, float3(0.0, 1.0, 0.0)) * (isFrontFace ? 1.0 : -1.0);

    SWSurfaceOutput o;
    o.albedo = half3(0.5, 0.5, 0.5);
    o.alpha = 1.0;
    o.smoothness = 0.3;
    o.metallic = 0.0;
    o.occlusion = 1.0;
    o.emission = half3(0, 0, 0);
    o.normalWS = normalWS;
    o.translucency = 0.0;
    SWSurface(input, o);

    InputData inputData = (InputData)0;
    inputData.positionWS = input.positionWS;
    inputData.positionCS = input.positionCS;
    inputData.normalWS = o.normalWS;
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    inputData.bakedGI = SampleSH(o.normalWS);
    inputData.shadowMask = half4(1, 1, 1, 1);

    SurfaceData surface = (SurfaceData)0;
    surface.albedo = o.albedo;
    surface.alpha = o.alpha;
    surface.metallic = o.metallic;
    surface.smoothness = o.smoothness;
    surface.occlusion = o.occlusion;
    surface.emission = o.emission;
    surface.normalTS = half3(0, 0, 1);

    half3 color = SWShade(inputData, surface, o.translucency);

    #if defined(SW_ORGANISM)
        // In the nervous-system view an animal is a ghost: a dim, half-dissolved body with a bright rim, so the cells
        // and fibres inside it read against it.
        float rim = pow(1.0 - saturate(dot(o.normalWS, inputData.viewDirectionWS)), 3.0);
        clip(SWDither(input.positionCS) - 0.5 * _SW_XRay);
        color = lerp(color, color * 0.18 + float3(0.16, 0.2, 0.26) * rim, _SW_XRay);
    #else
        color = lerp(color, color * 0.08, _SW_XRay);
    #endif
    return half4(SWFinite(color), o.alpha);
}

float3 _LightDirection;
float3 _LightPosition;

Varyings SWShadowVertex(Attributes input)
{
    Varyings output = SWBuildVaryings(input);
    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
        float3 lightDirectionWS = normalize(_LightPosition - output.positionWS);
    #else
        float3 lightDirectionWS = _LightDirection;
    #endif
    float4 positionCS = TransformWorldToHClip(ApplyShadowBias(output.positionWS, output.normalWS, lightDirectionWS));
    #if UNITY_REVERSED_Z
        positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
    #else
        positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
    #endif
    output.positionCS = positionCS;
    return output;
}

half4 SWShadowFragment(Varyings input) : SV_Target
{
    return 0;
}

half SWDepthFragment(Varyings input) : SV_Target
{
    SWClear(input.positionWS, input.normalWS, input.positionCS);
    return input.positionCS.z;
}

half4 SWDepthNormalsFragment(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
{
    SWClear(input.positionWS, input.normalWS, input.positionCS);
    float3 normalWS = SWNormalizeOr(input.normalWS, float3(0.0, 1.0, 0.0)) * (isFrontFace ? 1.0 : -1.0);
    return half4(PackNormalWSToTexture(normalWS), 0.0);
}

#endif
