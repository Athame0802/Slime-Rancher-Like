Shader "Workshop/Textured Ground"
{
    Properties
    {
        _MainTex ("Tile", 2D) = "white" {}
        _TileSize ("World units per tile", Float) = 3
        [NoScaleOffset] _CloudMap ("Cloud banks", 2D) = "gray" {}
        _CoolWash ("Sky reflected by the surface", Range(0,1)) = 0.5
        _DewStrength ("Dew glints", Range(0,2)) = 0.7
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Ground"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/00.Main/07.Shader/RanchClouds.hlsl"
            #include "Assets/00.Main/07.Shader/RanchDewGlints.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _TileSize;
                half _CoolWash, _DewStrength;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float fog : TEXCOORD2; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                float2 uv = input.positionWS.xz / _TileSize;
                half3 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS), input.positionWS, half4(1,1,1,1));
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float2 cloudUV = RanchCloudUV(RanchCloudIntersection(input.positionWS, sun.direction));
                half opening = RanchSunTransmission(cloudUV);
                half facing = saturate(dot(normal, sun.direction));
                half direct = sun.shadowAttenuation * sun.distanceAttenuation * lerp(0.22h, 1.13h, opening);
                half sunlight = direct * smoothstep(0.025h, 0.32h, facing) * saturate(Luminance(sun.color));
                half luma = Luminance(tex);
                half3 shadePigment = lerp(tex, luma * half3(0.25, 1.20, 0.91), _CoolWash * 0.75h);
                half3 litPigment = lerp(tex, luma * half3(0.87, 1.11, 0.85), _CoolWash * 0.34h);
                half3 ambient = max(half3(0.23, 0.34, 0.40), SampleSH(normal)) * 0.88h;
                half3 color = shadePigment * ambient + litPigment * sun.color * (direct * facing);

                half grazing = 1.0h - saturate(dot(normal, view));
                half reflection = saturate(dot(reflect(-sun.direction, normal), view));
                half shell = saturate(0.50h + 0.36h * sin(input.positionWS.x * 0.32 + input.positionWS.z * 0.21)
                    + 0.14h * sin(input.positionWS.z * 0.67) + 0.24h * (reflection - 0.5h));
                half3 nacre = lerp(half3(0.23, 0.70, 0.90), half3(1.0, 0.48, 0.66), shell);
                color += nacre * grazing * grazing * (0.05h + 0.21h * pow(reflection, 8)) * sunlight * _DewStrength;
                color += DewGlints(input.positionWS, view, sunlight * saturate(normal.y), _DewStrength);
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
