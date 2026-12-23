Shader "Workshop/Wind Ribbon"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Name "Wind"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fog : TEXCOORD1;
                half4 tint : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                output.tint = input.tint;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float along = input.uv.x;
                float across = input.uv.y * 2.0 - 1.0;
                float feather = 1.0 - smoothstep(0.12, 1.0, abs(across));
                float ends = smoothstep(0.0, 0.42, along) * (1.0 - smoothstep(0.77, 1.0, along));
                float drift = sin(along * 13.0 - _Time.y * 5.5) * 0.15;
                float thread = 1.0 - smoothstep(0.0, 0.30, abs(across - drift));
                float pulse = 0.5 + 0.5 * sin(along * 10.0 - _Time.y * 8.0);
                half alpha = input.tint.a * feather * ends * lerp(0.58, 1.0, thread * pulse);
                half3 color = lerp(input.tint.rgb, half3(1.0, 1.0, 1.0), thread * 0.45);
                return half4(MixFog(color, input.fog), alpha);
            }
            ENDHLSL
        }
    }
}
