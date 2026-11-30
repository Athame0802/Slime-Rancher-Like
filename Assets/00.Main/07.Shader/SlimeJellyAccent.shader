Shader "SlimePrototype/Jelly Accent"
{
    Properties
    {
        [MainColor] _JellyAccentTint("Candy color", Color) = (1,0.65,0.3,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _JellyAccentTint;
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
                half fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                Light light = GetMainLight();
                half3 key = SafeNormalize(light.direction * 0.66 + half3(0,0.68,0));
                half elevation = saturate(normal.y*0.5 + 0.5);
                half diffuse = saturate(0.50 + dot(normal,key)*0.50);
                half3 color = _JellyAccentTint.rgb * lerp(0.62,1.04,diffuse);
                color = lerp(color,half3(1,0.94,0.83),elevation*0.13);

                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 reflection = SafeNormalize(key + view);
                half gloss = pow(saturate(dot(normal,reflection)),24) * 0.38;
                half rim = pow(1-saturate(dot(normal,view)),4) * elevation * 0.12;
                color = lerp(color,half3(1,0.97,0.91),saturate(gloss+rim));
                return half4(MixFog(color,input.fog),1);
            }
            ENDHLSL
        }
    }
}
