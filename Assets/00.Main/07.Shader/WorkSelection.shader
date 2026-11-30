Shader "Hidden/Workshop/WorkSelection"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

        struct MaskAttributes { float4 positionOS : POSITION; };
        struct MaskVaryings { float4 positionCS : SV_POSITION; };
        MaskVaryings MaskVert(MaskAttributes input)
        {
            MaskVaryings output;
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
            return output;
        }
        float DepthMargin(float4 position)
        {
            float sceneDepth = SampleSceneDepth(GetNormalizedScreenSpaceUV(position));
            #if UNITY_REVERSED_Z
                return position.z - sceneDepth + 0.000025;
            #else
                return sceneDepth - position.z + 0.000025;
            #endif
        }
        half4 SlimeMask(MaskVaryings input) : SV_Target
        {
            clip(DepthMargin(input.positionCS));
            return half4(1,0,0,1);
        }
        half4 BuildingMask(MaskVaryings input) : SV_Target
        {
            // Green seeds visible edges. Blue covers the full silhouette, even behind a worker.
            return half4(0, step(0, DepthMargin(input.positionCS)), 1, 1);
        }
        ENDHLSL

        Pass
        {
            Name "Slime Mask"
            ZTest Always ZWrite Off Cull Back
            ColorMask R
            HLSLPROGRAM
            #pragma vertex MaskVert
            #pragma fragment SlimeMask
            ENDHLSL
        }
        Pass
        {
            Name "Building Mask"
            ZTest Always ZWrite Off Cull Back
            Blend One One
            BlendOp Max
            ColorMask GB
            HLSLPROGRAM
            #pragma vertex MaskVert
            #pragma fragment BuildingMask
            ENDHLSL
        }
        Pass
        {
            Name "Composite"
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half2 center = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rb;
                half2 inner = 0;
                half2 glow = 0;
                float2 pixel = 1.0 / _ScaledScreenParams.xy;
                const float2 offset[8] = {
                    float2(1,0),float2(-1,0),float2(0,1),float2(0,-1),
                    float2(0.707,0.707),float2(-0.707,0.707),float2(0.707,-0.707),float2(-0.707,-0.707)
                };
                UNITY_UNROLL for (int i = 0; i < 8; i++)
                {
                    inner = max(inner, SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv + pixel * offset[i] * 3.1).rg);
                    glow = max(glow, SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv + pixel * offset[i] * 5.4).rg);
                }
                inner *= 1 - center;
                glow *= 1 - max(center, inner);
                half2 outline = inner * 0.97 + glow * 0.24;
                half3 color = lerp(half3(1.0,0.68,0.39), half3(0.43,1.0,0.89), step(0.09, outline.x));
                return half4(color, max(outline.x, outline.y));
            }
            ENDHLSL
        }
    }
}
