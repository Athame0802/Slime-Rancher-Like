Shader "Hidden/Ranch/Sunbeams"
{
    Properties { [NoScaleOffset] _CloudMap ("Cloud banks", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        float DepthKey(float deviceDepth)
        {
            float eye = unity_OrthoParams.w > 0.5 ? LinearDepthToEyeDepth(deviceDepth) : LinearEyeDepth(deviceDepth, _ZBufferParams);
            return rcp(1.0 + eye * 0.16);
        }
        ENDHLSL

        Pass
        {
            Name "Trace sunlight"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Trace
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            // In-scattered light needs the light's shadow atlas at the sample, even in screen-space shadow mode.
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"
            #include "RanchClouds.hlsl"

            float4 _BeamParams; // Intensity, maximum travel in metres, sample count.

            half4 Trace(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float rawDepth = SampleSceneDepth(uv);
                float3 sun = GetMainLight().direction;
                half glare = RanchGlareVisibility(sun);
                if (glare <= 0.0h) return half4(0, DepthKey(rawDepth), 0, 1);
                #if UNITY_REVERSED_Z
                    float deviceDepth = max(rawDepth, 0.000001);
                #else
                    float deviceDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, min(rawDepth, 0.999999));
                #endif
                float3 surface = ComputeWorldSpacePosition(uv, deviceDepth, UNITY_MATRIX_I_VP);
                float3 origin = GetCameraPositionWS();
                if (unity_OrthoParams.w > 0.5)
                    origin = ComputeWorldSpacePosition(uv, UNITY_NEAR_CLIP_VALUE, UNITY_MATRIX_I_VP);
                float3 ray = surface - origin;
                float rayLength = max(length(ray), 0.0001);
                ray /= rayLength;
                float stepLength = min(rayLength, _BeamParams.y) / _BeamParams.z;
                float first = 0.30 + 0.40 * InterleavedGradientNoise(input.positionCS.xy, 0);
                float3 stepWS = ray * stepLength;
                float3 pos = origin + stepWS * first;
                float2 cloudUV = RanchCloudUV(RanchCloudIntersection(pos, sun));
                float3 lastPos = pos + stepWS * _BeamParams.z;
                float2 cloudStep = (RanchCloudUV(RanchCloudIntersection(lastPos, sun)) - cloudUV) / _BeamParams.z;
                float integral = 0;
                [loop] for (int i = 0; i < (int)_BeamParams.z; i++)
                {
                    half gap = RanchSunTransmission(cloudUV);
                    half shadow = 1.0h;
                    #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                        float4 shadowCoord = TransformWorldToShadowCoord(pos);
                        shadowCoord.w = 1.0; // The directional atlas uses an orthographic projection.
                        shadow = lerp(MainLightRealtimeShadow(shadowCoord), 1.0h, GetMainLightShadowFade(pos));
                    #endif
                    float mist = exp2(-max(pos.y - 1.5, 0.0) * 0.074 - (i + first) * stepLength * 0.019);
                    integral += gap * gap * shadow * mist;
                    pos += stepWS;
                    cloudUV += cloudStep;
                }
                float alignment = saturate(dot(ray, sun));
                float phase = 0.10 + 0.90 * pow(alignment, 4.0);
                half fan = RanchSunFan(ray, sun, RanchCloudUV(RanchCloudIntersection(origin, sun)));
                float aperture = lerp(1.0, 0.24 + 1.58 * fan, smoothstep(0.68, 0.98, alignment));
                aperture *= smoothstep(0.0h, 0.16h, RanchCloudCover());
                float light = integral * stepLength * 0.038 * phase * aperture * _BeamParams.x * smoothstep(0.015, 0.14, sun.y);
                return half4(light * glare, DepthKey(rawDepth), 0, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Depth-aware composite"
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Composite

            half4 Composite(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float depth = DepthKey(SampleSceneDepth(uv));
                float2 pixel = uv * _BlitTexture_TexelSize.zw - 0.5;
                float2 baseUV = (floor(pixel) + 0.5) * _BlitTexture_TexelSize.xy;
                float2 fraction = frac(pixel);
                float sum = 0, totalWeight = 0;
                UNITY_UNROLL for (int i = 0; i < 4; i++)
                {
                    float2 offset = float2(i & 1, i >> 1);
                    half2 tap = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, baseUV + offset * _BlitTexture_TexelSize.xy, 0).rg;
                    float2 w = lerp(1.0 - fraction, fraction, offset);
                    float weight = w.x * w.y * exp2(-120.0 * abs(depth - tap.y));
                    sum += tap.x * weight;
                    totalWeight += weight;
                }
                half light = sum / max(0.02, totalWeight);
                half3 roseLight = _MainLightColor.rgb * half3(0.78, 0.46, 0.58);
                return half4(light * roseLight, 0);
            }
            ENDHLSL
        }
    }
}
