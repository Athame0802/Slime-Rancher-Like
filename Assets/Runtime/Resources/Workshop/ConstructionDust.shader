Shader "Workshop/Soft Construction Dust"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 positionOS : POSITION; half4 tint : COLOR; float2 uv : TEXCOORD0; };
            struct Output { float4 positionCS : SV_POSITION; half4 tint : COLOR; float2 uv : TEXCOORD0; };
            Output Vert(Input input)
            {
                Output output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.tint = input.tint;
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Output input) : SV_Target
            {
                float2 p = input.uv * 2 - 1;
                half opacity = smoothstep(0.98, 0.18, length(p) + sin(p.x * 13 + p.y * 4) * 0.067);
                return half4(input.tint.rgb, input.tint.a * opacity);
            }
            ENDHLSL
        }
    }
}
