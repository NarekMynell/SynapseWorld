// Seawater surface: refraction of the opaque scene, depth-dependent absorption, Fresnel reflection of the room.
Shader "SynapseWorld/Water"
{
    Properties
    {
        _ShallowColor ("Shallow", Color) = (0.62, 0.80, 0.76, 1)
        _DeepColor ("Deep", Color) = (0.08, 0.26, 0.27, 1)
        _Clarity ("Visibility (mm)", Float) = 60
        _RippleScale ("Ripple scale (1/mm)", Float) = 0.12
        _RippleStrength ("Ripple strength", Float) = 0.35
        _Refraction ("Bending of the line of sight at the surface", Float) = 0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }

        Pass
        {
            Name "WaterSurface"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Include/SWCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float _Clarity;
                float _RippleScale;
                float _RippleStrength;
                float _Refraction;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float4 screen : TEXCOORD1; };

            Varyings Vertex(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.screen = ComputeScreenPos(o.positionCS);
                return o;
            }

            float Height(float2 p)
            {
                float t = _Time.y;
                return SWFbm(float3(p * _RippleScale + float2(t * 0.05, t * 0.03), t * 0.15), 3)
                     + 0.5 * SWFbm(float3(p * _RippleScale * 2.7 - float2(t * 0.07, -t * 0.04), t * 0.21), 2);
            }

            half4 Fragment(Varyings i, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                float2 p = i.positionWS.xz;
                float e = 0.4;
                float h = Height(p);
                float3 n = normalize(float3(-(Height(p + float2(e, 0)) - h) / e * _RippleStrength * 4.0, 1.0, -(Height(p + float2(0, e)) - h) / e * _RippleStrength * 4.0));
                if (!isFrontFace) n = -n;
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);

                // A ripple shifts what lies under it by its slope times the depth of water, so something just under the
                // surface is hardly moved at all, at any magnification.
                float2 uv = i.screen.xy / i.screen.w;
                float surfaceDepth = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
                float beneath = max(0.0, LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) - surfaceDepth);
                float2 slope = mul((float3x3)UNITY_MATRIX_V, float3(n.x, 0.0, n.z)).xy;
                float2 offset = clamp(slope * _Refraction * beneath / (surfaceDepth + beneath) * UNITY_MATRIX_P._m11 * 0.5, -0.04, 0.04);
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(uv + offset), _ZBufferParams);
                if (sceneDepth < surfaceDepth) offset = 0;
                sceneDepth = LinearEyeDepth(SampleSceneDepth(uv + offset), _ZBufferParams);
                float thickness = max(0.0, sceneDepth - surfaceDepth);
                float3 behind = SampleSceneColor(uv + offset);
                float absorb = 1.0 - exp(-thickness / max(1.0, _Clarity));
                float3 water = lerp(behind * _ShallowColor.rgb, _DeepColor.rgb, absorb);

                float fresnel = 0.02 + 0.98 * pow(1.0 - saturate(dot(n, v)), 5.0);
                float3 reflected = GlossyEnvironmentReflection(reflect(-v, n), 0.05, 1.0);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                light.color += SWBeam(i.positionWS, light.direction);
                // Glints are for the far view. Close up, one ripple fills the picture and its glint would be a white disc.
                float range = distance(GetCameraPositionWS(), i.positionWS);
                float glint = smoothstep(25.0, 140.0, range);
                float spec = pow(saturate(dot(reflect(-light.direction, n), v)), 400.0) * light.shadowAttenuation * glint;
                // Looking down at an animal in the water, the surface over it is clear.
                float window = 0.0;
                if (_SW_Subject.w > 0.0 && _SW_Subject.y < _SW_WaterLevel)
                {
                    float3 toSubject = _SW_Subject.xyz - GetCameraPositionWS();
                    float3 toPoint = i.positionWS - GetCameraPositionWS();
                    float along = dot(toPoint, normalize(toSubject));
                    float aside = length(toPoint - normalize(toSubject) * along);
                    window = 1.0 - smoothstep(_SW_Subject.w * 1.5, _SW_Subject.w * 4.0, aside);
                }

                float3 col = lerp(lerp(water, behind, window * 0.85), reflected, fresnel * (1.0 - window)) + spec * light.color * 1.2;
                col = lerp(col, col * 0.1, _SW_XRay);
                return half4(SWFinite(col), 1.0);
            }
            ENDHLSL
        }
    }
}
