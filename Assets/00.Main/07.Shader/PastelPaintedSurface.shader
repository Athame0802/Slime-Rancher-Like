Shader "SlimeRancher/Pastel Painted Surface"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (0.48,0.76,0.43,1)
        _Metallic("Metallic", Range(0,1)) = 0
        _Smoothness("Smoothness", Range(0,1)) = 0.40
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull Mode", Float) = 0

        [Header(Paint)]
        [NoScaleOffset] _BrushMap("Brush Texture (R)", 2D) = "gray" {}
        _BrushScale("Brush Tiling", Float) = 3
        _BrushStrength("Brush Strength", Range(0,1)) = 0.32
        _SkyTint("Sky Tint", Color) = (0.44,0.77,1,1)
        _BlushTint("Blush Tint", Color) = (1,0.65,0.82,1)
        _PaletteStrength("Pastel Blend", Range(0,1)) = 0.18

        [Header(Subsurface Scattering)]
        [NoScaleOffset] _ThicknessMap("Thickness Map (R)", 2D) = "white" {}
        _TransmissionTint("Scatter Tint", Color) = (0.79,1,0.43,1)
        _ScatterStrength("Subsurface Strength", Range(0,2)) = 1.10
        _OpticalDepth("Optical Density", Range(0,4)) = 0.55
        _TransmissionShadowOffset("Light Entry Offset (World Units)", Range(0,4)) = 0.045
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "PastelLighting.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BrushMap);
        SAMPLER(sampler_BrushMap);
        TEXTURE2D(_ThicknessMap);
        SAMPLER(sampler_ThicknessMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _SkyTint, _BlushTint, _TransmissionTint;
            half _Metallic, _Smoothness, _BrushStrength, _PaletteStrength, _ScatterStrength, _OpticalDepth;
            float _BrushScale, _TransmissionShadowOffset, _Cull;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 positionOS : TEXCOORD1;
            half3 normalWS : TEXCOORD2;
            half3 normalOS : TEXCOORD3;
            float2 uv : TEXCOORD4;
            float4 shadowCoord : TEXCOORD5;
            half4 fogAndVertexLight : TEXCOORD6;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings Vert(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
            output.positionCS = positions.positionCS;
            output.positionWS = positions.positionWS;
            output.positionOS = input.positionOS.xyz;
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.normalOS = input.normalOS;
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            output.shadowCoord = GetShadowCoord(positions);
            output.fogAndVertexLight.x = ComputeFogFactor(positions.positionCS.z);
            #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                output.fogAndVertexLight.yzw = VertexLighting(positions.positionWS, output.normalWS);
            #endif
            return output;
        }

        half4 Frag(Varyings input, FRONT_FACE_TYPE isFrontFace : FRONT_FACE_SEMANTIC) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            half3 normal = NormalizeNormalPerPixel(input.normalWS) * IS_FRONT_VFACE(isFrontFace, 1, -1);
            InputData lighting = PastelInput(input.positionWS, input.positionCS, input.shadowCoord, normal,
                input.fogAndVertexLight.yzw);
            half brush = PastelBrush(TEXTURE2D_ARGS(_BrushMap, sampler_BrushMap), input.positionOS * _BrushScale,
                NormalizeNormalPerPixel(input.normalOS));
            half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
            half3 pigment = PastelPigment(albedo, _SkyTint.rgb, _BlushTint.rgb,
                smoothstep(0.18h, 0.83h, brush), _PaletteStrength);
            pigment *= 1 + (brush - 0.5h) * _BrushStrength;
            half smoothness = saturate(_Smoothness + (brush - 0.5h) * _BrushStrength * 0.35h);

            PastelScattering scatter;
            scatter.tint = _TransmissionTint.rgb;
            scatter.strength = _ScatterStrength;
            scatter.opticalDepth = _OpticalDepth * SAMPLE_TEXTURE2D(_ThicknessMap, sampler_ThicknessMap, input.uv).r;
            scatter.shadowTravel = _TransmissionShadowOffset;
            half3 color = PastelPBR(lighting, pigment, _Metallic, smoothness, scatter, true);
            return half4(MixFog(color, input.fogAndVertexLight.x), 1);
        }

        float3 _LightDirection, _LightPosition;
        Varyings ShadowVert(Attributes input)
        {
            Varyings output = Vert(input);
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 direction = normalize(_LightPosition - output.positionWS);
            #else
                float3 direction = _LightDirection;
            #endif
            output.positionCS = ApplyShadowClamping(TransformWorldToHClip(
                ApplyShadowBias(output.positionWS, output.normalWS, direction)));
            return output;
        }

        half4 DepthFrag() : SV_Target { return 0; }

        half4 NormalsFrag(Varyings input, FRONT_FACE_TYPE isFrontFace : FRONT_FACE_SEMANTIC) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            half3 normal = NormalizeNormalPerPixel(input.normalWS) * IS_FRONT_VFACE(isFrontFace, 1, -1);
            #if defined(_GBUFFER_NORMALS_OCT)
                return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(normal) * 0.5 + 0.5)), 0);
            #else
                return half4(normal, 0);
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
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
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
            #pragma multi_compile_instancing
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
            #pragma multi_compile_instancing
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
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            ENDHLSL
        }
    }
}
