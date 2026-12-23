Shader "SlimeRancher/Meadow Sunbeam"
{
    Properties
    {
        [HDR] _Tint ("Sunlight", Color) = (1, 0.77, 0.43, 1)
        _Reveal ("Reveal", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+5" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Back
            ZWrite Off
            Blend One One
            ColorMask RGB

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Reveal;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half facing = abs(dot(normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS)));
                // The beam is strongest through its center and dissolves before its end caps.
                half feather = smoothstep(0.12, 0.91, facing);
                half ends = smoothstep(0.02, 0.22, input.uv.y) * (1.0 - smoothstep(0.58, 1.0, input.uv.y));
                half rays = 0.90 + 0.10 * sin(input.uv.x * 75.398 + sin(_Time.y * 0.45) * 0.55);
                half energy = 0.30 * _Reveal * feather * ends * rays;
                return half4(_Tint.rgb * energy, 0);
            }
            ENDHLSL
        }
    }
}
