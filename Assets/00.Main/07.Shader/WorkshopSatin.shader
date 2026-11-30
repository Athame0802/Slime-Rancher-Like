Shader "SlimeRancher/Workshop Satin"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (0.55,0.78,0.75,1)
        _Satin("Glaze", Range(0,1)) = 0.3
        _Glow("Glow", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Satin, _Glow;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            float4 shadowCoord : TEXCOORD2;
            half fog : TEXCOORD3;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
            output.positionCS = position.positionCS;
            output.positionWS = position.positionWS;
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.shadowCoord = GetShadowCoord(position);
            output.fog = ComputeFogFactor(position.positionCS.z);
            return output;
        }

        half3 FinishLight(Light light, half3 normal, half3 view, half3 pigment)
        {
            half facing = saturate((dot(normal,light.direction) + 0.2) / 1.2);
            half sheen = pow(saturate(dot(normal,SafeNormalize(light.direction + view))), lerp(14,46,_Satin));
            half3 energy = light.color * light.distanceAttenuation * light.shadowAttenuation;
            return energy * facing * (pigment * 0.54 + sheen * (0.05 + 0.42 * _Satin));
        }

        half4 Frag(Varyings input) : SV_Target
        {
            half3 normal = normalize(input.normalWS);
            half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
            half up = normal.y * 0.5 + 0.5;
            half3 pigment = _BaseColor.rgb * lerp(half3(0.67,0.75,0.84),half3(1.08,1.04,0.97),up);
            float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
            half ambient = 1;
            #if defined(_SCREEN_SPACE_OCCLUSION)
                ambient = GetScreenSpaceAmbientOcclusion(screenUV).indirectAmbientOcclusion;
            #endif
            half3 color = pigment * (0.50 + 0.34 * max(0,SampleSH(normal))) * ambient;
            float4 shadowCoord = 0;
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                shadowCoord = input.shadowCoord;
            #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                // Large paving meshes can span multiple cascades within a triangle.
                shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            #endif
            color += FinishLight(GetMainLight(shadowCoord),normal,view,pigment);
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = screenUV;
                half4 shadowMask = half4(1,1,1,1);
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                    color += FinishLight(GetAdditionalLight(lightIndex,input.positionWS,shadowMask),normal,view,pigment);
                }
                #endif
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    color += FinishLight(GetAdditionalLight(lightIndex,input.positionWS,shadowMask),normal,view,pigment);
                LIGHT_LOOP_END
            #endif
            half rim = 1 - saturate(dot(normal,view));
            color += lerp(pigment,half3(0.81,0.91,1),up * 0.45) * rim * rim * (0.05 + 0.18 * _Satin);
            color += _BaseColor.rgb * _Glow * 0.65;
            return half4(MixFog(color,input.fog),1);
        }

        float3 _LightDirection, _LightPosition;
        float4 ShadowVert(Attributes input) : SV_POSITION
        {
            float3 position = TransformObjectToWorld(input.positionOS.xyz);
            float3 normal = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 direction = normalize(_LightPosition-position);
            #else
                float3 direction = _LightDirection;
            #endif
            return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(position,normal,direction)));
        }

        half4 DepthFrag() : SV_Target { return 0; }

        half4 NormalsFrag(Varyings input) : SV_Target
        {
            float3 normal = NormalizeNormalPerPixel(input.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(normal) * 0.5 + 0.5)),0);
            #else
                return half4(normal,0);
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment DepthFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment DepthFrag
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment NormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            ENDHLSL
        }
    }
}
