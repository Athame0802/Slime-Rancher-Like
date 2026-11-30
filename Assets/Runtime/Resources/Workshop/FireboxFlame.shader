Shader "Workshop/Firebox Flames"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+50" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float y = input.uv.y;
                float x = input.uv.x * 2 - 1;
                x += sin(y * 7.5 + _Time.y * 8.1) * (0.04 + y * 0.22);
                float width = pow(saturate(sin(3.14159265 * y)), 0.7) * (1.0 - 0.60 * y);
                float distance = abs(x) / max(0.04, width);
                half body = 1.0 - smoothstep(0.62, 1.0, distance);
                half core = (1.0 - smoothstep(0.0, 0.56, distance)) * (1.0 - smoothstep(0.15, 0.77, y));
                half3 color = lerp(input.color.rgb * half3(1.1, 0.56, 0.47),
                    half3(1.0, 0.89, 0.46), core);
                return half4(color, body * input.color.a);
            }
            ENDHLSL
        }
    }
}
