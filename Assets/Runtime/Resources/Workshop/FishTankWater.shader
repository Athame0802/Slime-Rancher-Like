Shader "Workshop/Fish Tank Water"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz;
                float ripple = sin(p.x * 13 + 2 * sin(p.y * 6) - _Time.y * 1.9);
                float crest = pow(saturate(ripple), 12) * (.5 + .5 * sin(p.y * 10 + p.x * 3));
                float fresnel = pow(1 - saturate(dot(normalize(input.normalWS),
                    GetWorldSpaceNormalizeViewDir(input.positionWS))), 3);
                return half4(lerp(half3(.11,.62,.63), half3(.73,.98,.94), crest + fresnel * .35),
                    .21 + crest * .19 + fresnel * .23);
            }
            ENDHLSL
        }
    }
}
